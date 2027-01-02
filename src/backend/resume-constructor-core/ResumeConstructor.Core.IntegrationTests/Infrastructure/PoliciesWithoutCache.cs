using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// The policies of the product, without the cache that the authorization middleware keeps of them. To set that cache up
/// the framework builds every route of the host once more, and building a route compiles the code that reads its
/// request. The middleware of a test host makes the policy of a route at each request instead, from the same route and
/// with the same code, so a test gets the same answer.
/// </summary>
internal sealed class PoliciesWithoutCache : DefaultAuthorizationPolicyProvider
{
    /// <summary>Initializes a new instance of the <see cref="PoliciesWithoutCache"/> class.</summary>
    /// <param name="options">The policies the product registered.</param>
    public PoliciesWithoutCache(IOptions<AuthorizationOptions> options)
            : base(options: options)
    {
    }

    /// <inheritdoc />
    public override bool AllowsCachingPolicies
    {
        get { return false; }
    }
}
