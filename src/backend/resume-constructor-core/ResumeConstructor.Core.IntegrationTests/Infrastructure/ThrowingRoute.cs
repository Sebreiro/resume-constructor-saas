using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// A test-only middleware that throws for one path. A test adds it to a host with <see cref="AddTo"/>; it runs
/// after the host's own pipeline, so the production host still has exactly one route.
/// </summary>
internal sealed class ThrowingRoute : IStartupFilter
{
    /// <inheritdoc />
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        return builder =>
        {
            next(builder);
            builder.Use(middleware: Throw);
        };
    }

    /// <summary>The path that throws.</summary>
    internal const string Path = "/test/throw";

    /// <summary>The message of the exception that is thrown, which no response may hold.</summary>
    internal const string ExceptionText = "SECRET-EXCEPTION-TEXT";

    /// <summary>Adds the throwing middleware to the services of a test host.</summary>
    /// <param name="services">The services of the test host.</param>
    internal static void AddTo(IServiceCollection services)
    {
        services.AddTransient<IStartupFilter, ThrowingRoute>();
    }

    private static RequestDelegate Throw(RequestDelegate next)
    {
        return context => context.Request.Path.Equals(other: Path, comparisonType: StringComparison.Ordinal)
                ? throw new InvalidOperationException(message: ExceptionText)
                : next(context);
    }
}
