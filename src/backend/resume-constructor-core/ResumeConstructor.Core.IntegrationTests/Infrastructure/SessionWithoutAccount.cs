using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// Takes the id of the account out of every session of a test host, so a request is signed in and names no account.
/// The product makes no such session; a route still has to answer one.
/// </summary>
internal sealed class SessionWithoutAccount : IClaimsTransformation
{
    /// <inheritdoc />
    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        return Task.FromResult(result: new ClaimsPrincipal(
                identity: new ClaimsIdentity(authenticationType: principal.Identity?.AuthenticationType)));
    }

    /// <summary>Adds the change of the sessions to the services of a test host.</summary>
    /// <param name="services">The services.</param>
    internal static void AddTo(IServiceCollection services)
    {
        services.AddSingleton<IClaimsTransformation, SessionWithoutAccount>();
    }
}
