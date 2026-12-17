using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Invisus.Admin.Web.Api;

public sealed record LoginResult(bool Ok, string Error, string Sid, string Name, bool SuperAdmin)
{
    public static LoginResult Fail(string error) => new(false, error, "", "", false);
}

/// <summary>
/// Calls the iDefend API as the signed-in agent. Adds the bearer token, refreshes it when it
/// is about to expire (or on a 401), and turns API errors into ApiException.
/// </summary>
public sealed class ApiClient
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    readonly HttpClient _http;
    readonly TokenStore _tokens;
    readonly IHttpContextAccessor _ctx;
    readonly ApiOptions _opt;

    public ApiClient(HttpClient http, TokenStore tokens, IHttpContextAccessor ctx, IOptions<ApiOptions> opt)
    {
        _http = http;
        _tokens = tokens;
        _ctx = ctx;
        _opt = opt.Value;
    }

    string? Sid => _ctx.HttpContext?.User.FindFirst("sid")?.Value;

    // ---------- sign in / out ----------

    public async Task<LoginResult> LoginAsync(string username, string password, CancellationToken ct = default)
    {
        var form = new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["username"] = username,
            ["password"] = password,
            ["client_id"] = _opt.ClientId
        };
        using var res = await _http.PostAsync("token", new FormUrlEncodedContent(form), ct);
        var body = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode) return LoginResult.Fail(ReadError(body, res.StatusCode));

        var root = JsonSerializer.Deserialize<JsonElement>(body);
        if (!string.Equals(Prop(root, "user_type"), "admin", StringComparison.OrdinalIgnoreCase))
            return LoginResult.Fail("This account is not an admin account.");

        int.TryParse(Prop(root, "expires_in"), out var seconds);
        var set = new TokenSet
        {
            AccessToken = Prop(root, "access_token") ?? "",
            RefreshToken = Prop(root, "refresh_token") ?? "",
            ExpiresAt = DateTimeOffset.UtcNow.AddSeconds(Math.Max(seconds - 30, 30))
        };
        if (set.AccessToken == "") return LoginResult.Fail("Sign-in did not return a token.");

        // Who is this? (name and super_admin flag)
        var name = username;
        var superAdmin = false;
        using (var me = await SendAsync(set, HttpMethod.Get, "v1/admin/me", null, ct))
        {
            if (me.IsSuccessStatusCode)
            {
                var m = await me.Content.ReadFromJsonAsync<JsonElement>(Json, ct);
                name = Prop(m, "name") is { Length: > 0 } n ? n : username;
                superAdmin = (Prop(m, "superAdmin") ?? "").ToLowerInvariant() is "true" or "1" or "y" or "yes";
            }
        }

        return new LoginResult(true, "", _tokens.Add(set), name, superAdmin);
    }

    public void Logout() => _tokens.Remove(Sid);

    // ---------- calls ----------

    /// <summary>GET and deserialize. Returns default when the API answers 404.</summary>
    public async Task<T?> GetAsync<T>(string path, CancellationToken ct = default)
    {
        using var res = await CallAsync(HttpMethod.Get, path, null, ct);
        if (res.StatusCode == HttpStatusCode.NotFound) return default;
        await EnsureOkAsync(res, ct);
        return await res.Content.ReadFromJsonAsync<T>(Json, ct);
    }

    /// <summary>POST a JSON body. Throws ApiException when the API refuses it.</summary>
    public async Task PostAsync(string path, object body, CancellationToken ct = default)
    {
        using var res = await CallAsync(HttpMethod.Post, path, body, ct);
        await EnsureOkAsync(res, ct);
    }

    /// <summary>POST a JSON body and read the JSON answer.</summary>
    public async Task<T?> PostAsync<T>(string path, object body, CancellationToken ct = default)
    {
        using var res = await CallAsync(HttpMethod.Post, path, body, ct);
        await EnsureOkAsync(res, ct);
        return await res.Content.ReadFromJsonAsync<T>(Json, ct);
    }

    /// <summary>PUT a JSON body. Throws ApiException when the API refuses it (message names the field).</summary>
    public async Task PutAsync(string path, object body, CancellationToken ct = default)
    {
        using var res = await CallAsync(HttpMethod.Put, path, body, ct);
        await EnsureOkAsync(res, ct);
    }

    // ---------- plumbing ----------

    async Task<HttpResponseMessage> CallAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        var set = _tokens.Get(Sid) ?? throw new ApiAuthException("Not signed in.");

        var stale = set.AccessToken;
        if (DateTimeOffset.UtcNow >= set.ExpiresAt) await RefreshAsync(set, stale, ct);

        var used = set.AccessToken;
        var res = await SendAsync(set, method, path, body, ct);
        if (res.StatusCode != HttpStatusCode.Unauthorized) return res;

        res.Dispose();
        await RefreshAsync(set, used, ct);
        res = await SendAsync(set, method, path, body, ct);
        if (res.StatusCode == HttpStatusCode.Unauthorized)
        {
            res.Dispose();
            throw new ApiAuthException("Your session has ended.");
        }
        return res;
    }

    async Task<HttpResponseMessage> SendAsync(TokenSet set, HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(method, path);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", set.AccessToken);
        if (body != null)
            req.Content = new StringContent(JsonSerializer.Serialize(body, Json), Encoding.UTF8, "application/json");
        return await _http.SendAsync(req, ct);
    }

    /// <summary>Exchange the one-time refresh token. Skips the call if another request already did it.</summary>
    async Task RefreshAsync(TokenSet set, string staleAccessToken, CancellationToken ct)
    {
        await set.Gate.WaitAsync(ct);
        try
        {
            if (set.AccessToken != staleAccessToken) return;

            var form = new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = set.RefreshToken,
                ["client_id"] = _opt.ClientId
            };
            using var res = await _http.PostAsync("token", new FormUrlEncodedContent(form), ct);
            if (!res.IsSuccessStatusCode) throw new ApiAuthException("Your session has ended.");

            var root = await res.Content.ReadFromJsonAsync<JsonElement>(Json, ct);
            var access = Prop(root, "access_token");
            var refresh = Prop(root, "refresh_token");
            if (string.IsNullOrEmpty(access) || string.IsNullOrEmpty(refresh))
                throw new ApiAuthException("Your session has ended.");

            int.TryParse(Prop(root, "expires_in"), out var seconds);
            set.AccessToken = access;
            set.RefreshToken = refresh;
            set.ExpiresAt = DateTimeOffset.UtcNow.AddSeconds(Math.Max(seconds - 30, 30));
        }
        finally
        {
            set.Gate.Release();
        }
    }

    static async Task EnsureOkAsync(HttpResponseMessage res, CancellationToken ct)
    {
        if (res.IsSuccessStatusCode) return;
        var body = await res.Content.ReadAsStringAsync(ct);
        throw new ApiException(res.StatusCode, ReadError(body, res.StatusCode));
    }

    static string ReadError(string body, HttpStatusCode status)
    {
        try
        {
            var r = JsonSerializer.Deserialize<JsonElement>(body);
            foreach (var key in new[] { "detail", "error_description", "title", "message", "error" })
                if (Prop(r, key) is { Length: > 0 } text) return text;
        }
        catch (JsonException) { }

        return status == HttpStatusCode.TooManyRequests
            ? "Too many attempts. Wait a few minutes and try again."
            : $"The API returned {(int)status}.";
    }

    /// <summary>Case-insensitive property lookup that returns the value as text, or null.</summary>
    static string? Prop(JsonElement e, string name)
    {
        if (e.ValueKind != JsonValueKind.Object) return null;
        foreach (var p in e.EnumerateObject())
            if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
                return p.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined ? null : p.Value.ToString();
        return null;
    }
}
