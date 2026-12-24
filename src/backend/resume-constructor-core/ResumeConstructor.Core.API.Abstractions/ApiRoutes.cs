namespace ResumeConstructor.Core.API.Abstractions;

/// <summary>The route templates of the HTTP endpoints the service exposes.</summary>
public static class ApiRoutes
{
    /// <summary>
    /// The route of the health endpoint, which reports whether the service and its dependencies are up.
    /// </summary>
    public const string Health = "/health";
}
