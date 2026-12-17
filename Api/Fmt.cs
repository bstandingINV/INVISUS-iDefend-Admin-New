using System.Text.Json;

namespace Invisus.Admin.Web.Api;

public static class Fmt
{
    /// <summary>Plain text for any JSON value, used until each screen has its own typed model.</summary>
    public static string Show(JsonElement? e)
    {
        if (e is not { } v) return "—";
        switch (v.ValueKind)
        {
            case JsonValueKind.Null:
            case JsonValueKind.Undefined:
                return "—";
            case JsonValueKind.String:
                var s = v.GetString();
                return string.IsNullOrEmpty(s) ? "—" : s;
            case JsonValueKind.Array:
                return v.GetArrayLength() + " item(s)";
            case JsonValueKind.Object:
                return string.Join(", ", v.EnumerateObject().Select(p => $"{p.Name}: {Show(p.Value)}"));
            default:
                return v.ToString();
        }
    }
}
