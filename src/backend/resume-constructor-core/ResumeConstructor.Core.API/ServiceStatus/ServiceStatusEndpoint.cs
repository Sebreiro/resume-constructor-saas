using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using ResumeConstructor.Core.API.Abstractions.ServiceStatus;
using ResumeConstructor.Core.Application.Abstractions.ServiceStatus;

namespace ResumeConstructor.Core.API.ServiceStatus;

/// <summary>
/// The handler of the service status endpoint. It maps the state the application layer gives into a
/// <see cref="ServiceStatusResponseDto"/>, so the answer holds one readiness code and nothing else.
/// </summary>
internal static class ServiceStatusEndpoint
{
    /// <summary>
    /// The name of the operation in the published contract. A client generator names the call after it.
    /// </summary>
    internal const string OperationName = "getServiceStatus";

    /// <summary>
    /// The tag of the operation in the published contract. A client generator names its files after it.
    /// </summary>
    internal const string Tag = "service-status";

    /// <summary>Answers 200 with the readiness of the service, read now.</summary>
    /// <param name="serviceStatusService">The application service that tells the state of the service.</param>
    /// <param name="cancellationToken">The token of the request, cancelled when the client goes away.</param>
    /// <returns>A task whose result is the 200 answer with the readiness code.</returns>
    internal static async Task<Ok<ServiceStatusResponseDto>> GetAsync(
            IServiceStatusService serviceStatusService,
            CancellationToken cancellationToken)
    {
        ServiceState state = await serviceStatusService.GetAsync(cancellationToken: cancellationToken);
        return TypedResults.Ok(value: new ServiceStatusResponseDto(status: MapState(state: state)));
    }

    private static ServiceReadiness MapState(ServiceState state)
    {
        return state switch
        {
            ServiceState.Ready => ServiceReadiness.Ready,
            ServiceState.NotReady => ServiceReadiness.NotReady,
            _ => throw new InvalidOperationException(message: $"The service state {state} has no contract value."),
        };
    }
}
