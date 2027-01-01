using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ResumeConstructor.Core.API.Library;

/// <summary>Maps the routes of the library, which sit under <c>/api/library</c>.</summary>
internal static class LibraryEndpoints
{
    /// <summary>
    /// The tag of every library operation in the published contract. A client generator names its files after it, so
    /// the library routes share one tag.
    /// </summary>
    internal const string Tag = "library";

    /// <summary>
    /// Maps the routes of the library in one group, which gives each of them the tag, the need of a session, the
    /// header that keeps an answer out of every cache, and a ProblemDetails answer for 401 and 500.
    /// </summary>
    /// <param name="app">The route builder to map the routes on.</param>
    /// <returns>The same route builder, so that calls can be chained.</returns>
    internal static IEndpointRouteBuilder MapLibrary(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder library = app.MapGroup(prefix: string.Empty);
        library.WithTags(Tag)
                .RequireAuthorization()
                .AddEndpointFilter(routeHandlerFilter: ForbidStoring)
                .ProducesProblem(statusCode: StatusCodes.Status401Unauthorized)
                .ProducesProblem(statusCode: StatusCodes.Status500InternalServerError);
        GetLibraryEndpoint.Map(app: library);
        SaveProfileEndpoint.Map(app: library);
        return app;
    }

    private const string NoStore = "no-store";

    private static ValueTask<object?> ForbidStoring(
            EndpointFilterInvocationContext context,
            EndpointFilterDelegate next)
    {
        context.HttpContext.Response.Headers.CacheControl = NoStore;
        return next(context);
    }
}
