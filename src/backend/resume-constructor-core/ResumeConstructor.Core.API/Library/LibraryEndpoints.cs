using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using ResumeConstructor.Core.API.Protection;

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
    /// header that keeps an answer out of every cache, and a ProblemDetails answer for 401 and 500. The routes that
    /// change something stand in a group of their own inside it, which has the limit of content changes.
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
        MapChanges(library: library);
        return app;
    }

    private const string NoStore = "no-store";

    /// <summary>
    /// Maps every route that changes the library. The group has the limit, so a route cannot be added here without it,
    /// and no endpoint names it.
    /// </summary>
    private static void MapChanges(RouteGroupBuilder library)
    {
        RouteGroupBuilder changes = library.MapGroup(prefix: string.Empty);
        changes.AddEndpointFilter<ContentChangeLimit>()
                .ProducesProblem(statusCode: StatusCodes.Status429TooManyRequests);
        SaveProfileEndpoint.Map(app: changes);
        ContactEndpoints.Map(app: changes);
        JobEndpoints.Map(app: changes);
        RoleEndpoints.Map(app: changes);
        BulletEndpoints.Map(app: changes);
        SummaryEndpoints.Map(app: changes);
        EducationEndpoints.Map(app: changes);
        SpokenLanguageEndpoints.Map(app: changes);
        ProjectEndpoints.Map(app: changes);
        CertificationEndpoints.Map(app: changes);
        SkillGroupEndpoints.Map(app: changes);
        SkillEndpoints.Map(app: changes);
        CustomSectionEndpoints.Map(app: changes);
        CustomItemEndpoints.Map(app: changes);
    }

    private static ValueTask<object?> ForbidStoring(
            EndpointFilterInvocationContext context,
            EndpointFilterDelegate next)
    {
        context.HttpContext.Response.Headers.CacheControl = NoStore;
        return next(context);
    }
}
