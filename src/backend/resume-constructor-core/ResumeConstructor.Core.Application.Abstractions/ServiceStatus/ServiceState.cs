namespace ResumeConstructor.Core.Application.Abstractions.ServiceStatus;

/// <summary>
/// Whether the service can do its work. The default value is <see cref="NotReady"/>, so a value that nobody
/// set never reads as ready.
/// </summary>
public enum ServiceState
{
    /// <summary>The service cannot read its database: it does not open, or a migration is not applied.</summary>
    NotReady = 0,

    /// <summary>The service can read its database, and every migration is applied in it.</summary>
    Ready = 1,
}
