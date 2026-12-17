using System.Net;

namespace Invisus.Admin.Web.Api;

/// <summary>The API answered with an error. Message is safe to show to the agent.</summary>
public class ApiException(HttpStatusCode status, string message) : Exception(message)
{
    public HttpStatusCode Status { get; } = status;
}

/// <summary>The agent's API session is gone or can no longer be refreshed. Send them to sign in.</summary>
public sealed class ApiAuthException(string message) : Exception(message);
