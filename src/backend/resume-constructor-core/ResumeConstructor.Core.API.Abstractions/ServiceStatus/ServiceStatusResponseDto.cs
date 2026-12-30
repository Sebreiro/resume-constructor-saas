namespace ResumeConstructor.Core.API.Abstractions.ServiceStatus;

/// <summary>
/// The body of <c>GET /api/service-status</c>: one readiness code. It holds only this field, so no engine name,
/// file path, version or migration name reaches a client.
/// </summary>
public sealed class ServiceStatusResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="ServiceStatusResponseDto"/> class.</summary>
    /// <param name="status">Whether the service can do its work.</param>
    public ServiceStatusResponseDto(ServiceReadiness status)
    {
        Status = status;
    }

    /// <summary>Gets whether the service can do its work.</summary>
    public ServiceReadiness Status { get; private set; }
}
