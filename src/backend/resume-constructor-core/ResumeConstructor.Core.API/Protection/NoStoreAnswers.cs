using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace ResumeConstructor.Core.API.Protection;

/// <summary>
/// The endpoint filter of the routes whose answers hold what the user wrote or chose: it keeps every answer out of
/// every cache. It runs before the other filters of its group and sets the header before the endpoint runs, so a
/// refusal carries it too.
/// </summary>
internal sealed class NoStoreAnswers : IEndpointFilter
{
    /// <inheritdoc />
    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        context.HttpContext.Response.Headers.CacheControl = NoStore;
        return next(context);
    }

    private const string NoStore = "no-store";
}
