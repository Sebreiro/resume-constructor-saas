using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace ResumeConstructor.Core.API.Protection;

/// <summary>
/// The greatest size of a request body: <see cref="MaxBodyBytes"/> bytes for every request. No request of the
/// product needs more, so a larger body is not read into memory and never reaches a route. A request that says
/// a greater length is refused at once, and nothing of its body is read. The body of a request that says no
/// length is read here, up to one byte over the limit, and is refused when it is larger; otherwise the next step
/// gets the bytes that were read. A refused request is answered 413 with no body of its own, so the status-code
/// pages give it a problem body without a code. A request that says a length within the limit passes
/// untouched: the server reads no more of a body than the length it says. The check writes no log entry.
/// </summary>
internal sealed class RequestBodyLimitMiddleware
{
    /// <summary>Initializes a new instance of the <see cref="RequestBodyLimitMiddleware"/> class.</summary>
    /// <param name="next">The next step of the pipeline.</param>
    public RequestBodyLimitMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    /// <summary>Lets the request pass to the next step, or refuses it with 413 when its body is too large.</summary>
    /// <param name="context">The context of the request.</param>
    /// <returns>A task that completes when the request was passed on or refused.</returns>
    public Task InvokeAsync(HttpContext context)
    {
        long? length = context.Request.ContentLength;
        if (length > MaxBodyBytes)
        {
            Refuse(context: context);
            return Task.CompletedTask;
        }

        return length is null ? PassWithoutALengthAsync(context: context) : _next(context);
    }

    /// <summary>The greatest number of bytes a request body may have.</summary>
    internal const int MaxBodyBytes = 24 * 1024;

    private readonly RequestDelegate _next;

    private static void Refuse(HttpContext context)
    {
        context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
    }

    private async Task PassWithoutALengthAsync(HttpContext context)
    {
        Stream body = context.Request.Body;
        byte[] buffer = new byte[MaxBodyBytes + 1];
        int count = await body.ReadAtLeastAsync(
                buffer: buffer,
                minimumBytes: buffer.Length,
                throwOnEndOfStream: false,
                cancellationToken: context.RequestAborted);
        if (count > MaxBodyBytes)
        {
            Refuse(context: context);
            return;
        }

        using var read = new MemoryStream(buffer: buffer, index: 0, count: count, writable: false);
        context.Request.Body = read;
        try
        {
            await _next(context);
        }
        finally
        {
            context.Request.Body = body;
        }
    }
}
