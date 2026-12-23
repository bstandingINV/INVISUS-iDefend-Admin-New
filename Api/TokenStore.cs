using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace Invisus.Admin.Web.Api;

/// <summary>
/// API tokens for one signed-in agent. They live on the server only; the browser cookie
/// carries just the random session id ("sid").
/// </summary>
public sealed class TokenSet
{
    public string AccessToken { get; set; } = "";
    public string RefreshToken { get; set; } = "";

    /// <summary>The agent's last customer search as a query string ("?q=7100"), for the Back to results link. Server side only.</summary>
    public string? LastSearch { get; set; }
    public int LastSearchCount { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }

    /// <summary>Refresh tokens are one-time use, so only one refresh may run at a time.</summary>
    public SemaphoreSlim Gate { get; } = new(1, 1);
}

public sealed class TokenStore
{
    readonly ConcurrentDictionary<string, TokenSet> _sets = new();

    public string Add(TokenSet set)
    {
        var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        _sets[id] = set;
        return id;
    }

    public TokenSet? Get(string? id) => id != null && _sets.TryGetValue(id, out var set) ? set : null;

    public void Remove(string? id)
    {
        if (id != null) _sets.TryRemove(id, out _);
    }
}
