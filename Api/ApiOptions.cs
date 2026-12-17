namespace Invisus.Admin.Web.Api;

public sealed class ApiOptions
{
    /// <summary>Root of the API, for example https://api-dev.idefendhome.com</summary>
    public string BaseUrl { get; set; } = "";

    /// <summary>Client id registered in the API's api.clients.json (userType admin).</summary>
    public string ClientId { get; set; } = "admin-tools";
}
