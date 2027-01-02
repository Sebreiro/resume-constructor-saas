using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// Stops the limiter that the rate limiter middleware of a test host made for itself. The middleware never disposes
/// it, and the limiter has a timer that runs until then, every 100 ms, and keeps the whole host in memory. The product
/// has one host for the life of its process, so it does not matter there, but a test run makes many. The container of
/// the host makes this filter and disposes it with the host. The framework shows the limiter to nobody, so it is looked
/// for in the fields of the middleware; <c>HostCostTests</c> fail when it is not found any more.
/// </summary>
internal sealed class PipelineLimiters : IStartupFilter, IDisposable
{
    /// <inheritdoc />
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        return builder =>
        {
            builder.Use(middleware: Keep);
            next(builder);
        };
    }

    /// <summary>Disposes every limiter of requests that a middleware of the pipeline holds.</summary>
    public void Dispose()
    {
        var seen = new HashSet<object>(comparer: ReferenceEqualityComparer.Instance);
        var parts = new Queue<object?>(collection: [_pipeline?.Target]);
        while (parts.TryDequeue(result: out object? part))
        {
            if (part is null || !seen.Add(item: part))
            {
                continue;
            }

            foreach (FieldInfo field in part.GetType().GetFields(bindingAttr: AnyField))
            {
                switch (field.GetValue(obj: part))
                {
                    case RequestDelegate next:
                        parts.Enqueue(item: next.Target);
                        break;
                    case PartitionedRateLimiter<HttpContext> limiter:
                        limiter.Dispose();
                        break;
                    default:
                        break;
                }
            }
        }
    }

    private const BindingFlags AnyField = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private RequestDelegate? _pipeline;

    private RequestDelegate Keep(RequestDelegate pipeline)
    {
        _pipeline = pipeline;
        return pipeline;
    }
}
