namespace ResumeConstructor.Core.API.Abstractions;

/// <summary>The route templates of the HTTP endpoints the service exposes.</summary>
public static class ApiRoutes
{
    /// <summary>
    /// The route of the health endpoint, which reports whether the service and its dependencies are up.
    /// </summary>
    public const string Health = "/health";

    /// <summary>
    /// The route of the service status endpoint, which tells the web app whether the service can read its
    /// database: the database opens and every migration is applied.
    /// </summary>
    public const string ServiceStatus = "/api/service-status";
}
