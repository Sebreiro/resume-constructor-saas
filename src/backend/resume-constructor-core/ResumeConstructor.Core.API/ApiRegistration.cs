using System.Collections.Generic;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Problems;
using ResumeConstructor.Core.API.Account;
using ResumeConstructor.Core.API.Health;
using ResumeConstructor.Core.API.Json;
using ResumeConstructor.Core.API.Library;
using ResumeConstructor.Core.API.OpenApi;
using ResumeConstructor.Core.API.Problems;
using ResumeConstructor.Core.API.Protection;
using ResumeConstructor.Core.API.Resumes;
using ResumeConstructor.Core.API.ServiceStatus;
using ResumeConstructor.Core.API.Session;
using SessionOptions = ResumeConstructor.Core.API.Session.SessionOptions;

namespace ResumeConstructor.Core.API;

/// <summary>Registers the HTTP layer's services and maps its endpoints.</summary>
public static class ApiRegistration
{
    /// <summary>
    /// Adds the services the HTTP layer needs: health checks, RFC 9457 ProblemDetails for errors, the shared
    /// JSON contract settings, request logging that writes one line per request with the method, path,
    /// status code and duration, and no headers or bodies, the generator of the published OpenAPI document,
    /// the limits with their settings, the session, and the cookies of a sign-in with
    /// Google. A problem body that has no
    /// <c>code</c> yet gets one by its status: <see cref="ProblemCode.NotSignedIn"/> for 401 and
    /// <see cref="ProblemCode.RateLimited"/> for 429, and no other status gets a code. A request body that
    /// cannot be bound answers 400 in every environment: the route handlers do not throw for it, so the
    /// Development environment answers as every other one does. The limits are nine named policies, for
    /// sign-up, sign-in, send-again, forgot-password, the two routes that use a link, and the start, the callback
    /// and the sign-up of the Google sign-in, with the numbers of seven entries of the section
    /// <c>RateLimits</c>: the policy of a route that uses a link takes the numbers of the route that sends that
    /// link and counts on its own. A route takes one by its name, and a request over a limit answers 429 with a
    /// <c>Retry-After</c> header,
    /// which its policy writes through <see cref="RateLimitRejection"/>. The eighth entry of the section,
    /// <c>ContentChange</c>, is a limit per account and no policy: the routes that change what the user wrote or chose
    /// take it as the endpoint filter <see cref="ContentChangeLimit"/>, whose count,
    /// <see cref="ContentChangeCount"/>, is one instance for the host, so all those routes share it. The numbers
    /// are checked when the host starts: a host with a number that is not positive, or with a sign-in window that
    /// does not outlast the lockout of an account, does not start.
    /// The session is plain cookie authentication with one scheme, <see cref="SessionAuthentication.Scheme"/>,
    /// which is the default scheme and the scheme of challenges. <see cref="SessionCookieSetup"/> sets its cookie
    /// from the section <c>Session</c>, whose two times are checked when the host starts, as is the rule that the
    /// cookie is always Secure outside the Development environment. <see cref="SessionCookieEvents"/> answers a
    /// request without a session with 401 and never with a redirect, and compares the security stamp of a session
    /// with the stored one once in <c>Session:StampCheckInterval</c>.
    /// The principal of a session holds the id and the security stamp of the account; this layer names no type
    /// of the library that stores the accounts.
    /// The cookies of a sign-in with Google are written and read by <see cref="GoogleCookies"/>, one instance
    /// for the host, with the settings <see cref="GoogleFlowOptions"/>: the two lifetimes of the section
    /// <c>Google</c> and the public address of the section <c>App</c>. The two lifetimes are checked when the
    /// host starts: a host with a lifetime that is not positive does not start.
    /// </summary>
    /// <param name="services">The service collection to add the HTTP layer's services to.</param>
    /// <returns>The same service collection, so that calls can be chained.</returns>
    public static IServiceCollection AddApi(this IServiceCollection services)
    {
        services.AddHealthChecks();
        services.AddProblemDetails(configure: ConfigureProblemDetails);
        services.Configure<RouteHandlerOptions>(configureOptions: AnswerABodyThatCannotBeBoundWith400);
        services.ConfigureHttpJsonOptions(configureOptions: ApplyJsonContract);
        services.AddHttpLogging(configureOptions: ConfigureRequestLogging);
        services.AddOpenApi(documentName: OpenApiContract.DocumentName, configureOptions: OpenApiContract.Configure);
        AddRequestLimits(services: services);
        AddSession(services: services);
        AddGoogleFlow(services: services);
        return services;
    }

    /// <summary>
    /// Adds the HTTP layer's middleware and maps its endpoints. The order of the pipeline is: the exception
    /// handler, the status-code pages, routing, request logging, a second exception handler, the request header
    /// check, the rate limiter, the request body limit, authentication, authorization, the endpoints. An
    /// unhandled exception becomes a 500
    /// ProblemDetails, and an empty error response, such as a 404 for an unknown path, becomes a ProblemDetails
    /// body, never with exception text. The exception handler and the status-code pages come first and routing is
    /// added explicitly after them, so the handler also wraps the routing middleware. Request logging comes after
    /// routing, so it sees each endpoint's logging metadata, and a second exception handler comes after request
    /// logging, so the request log line of a failed endpoint says 500. A request that fails inside routing is
    /// answered by the first handler and writes no request log line. The request header check,
    /// <see cref="RequestHeaderMiddleware"/>, comes after request logging and inside the second exception
    /// handler, so a request it refuses writes its request log line like any other, and it comes before every
    /// endpoint, so no request that changes something reaches an endpoint without the header. The check needs no
    /// endpoint: a path under <c>/api</c> without a route is refused too. It comes before the rate limiter, so a
    /// request it refuses takes no permit: a page of another site, which cannot send the header, cannot use up
    /// the permits of a visitor. The rate limiter comes after routing, which it needs to find the limit policy
    /// of the matched route, and after request logging, so a request over a limit writes its request log line
    /// with the status 429. The request body limit, <see cref="RequestBodyLimitMiddleware"/>, comes after the
    /// header check and the rate limiter, so no body of a request they refuse is read, and before the endpoints,
    /// so no route reads a body over the limit: such a request is answered 413, and the status-code pages give
    /// it a problem body. Authentication, which reads the session cookie, and authorization come after the
    /// header check, the rate limiter and the body limit and before the endpoints: a request one of the three
    /// refuses never has its cookie read, and a request that a route refuses for a missing session writes its
    /// request log line like any other. The health endpoint at
    /// <see cref="ApiRoutes.Health"/> writes the health body and no request log line. Its writer,
    /// <see cref="HealthResponseWriter"/>, decides the overall status and the status code from the status and the
    /// tags of each check: 200 for Healthy and Degraded and 503 for Unhealthy. The options here set no status
    /// code of their own. The service status endpoint at
    /// <see cref="ApiRoutes.ServiceStatus"/> answers 200 with the readiness of the service. The account routes
    /// under <c>/api/account/</c> are mapped by <see cref="AccountEndpoints.MapAccount"/>, the library
    /// routes under <c>/api/library</c> by <see cref="LibraryEndpoints.MapLibrary"/>, and the routes of the resumes
    /// under <c>/api/resumes</c> by <see cref="ResumesEndpoints.MapResumes"/>. The OpenAPI document
    /// of the product routes is served at <c>/openapi/v1.json</c> in the Development environment only; in any
    /// other environment that address is an unknown path.
    /// </summary>
    /// <param name="app">The application to map the endpoints on.</param>
    /// <returns>The same application, so that calls can be chained.</returns>
    public static WebApplication UseApi(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseRouting();
        app.UseHttpLogging();
        app.UseExceptionHandler();
        app.UseMiddleware<RequestHeaderMiddleware>();
        app.UseRateLimiter();
        app.UseMiddleware<RequestBodyLimitMiddleware>();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapHealthChecks(pattern: ApiRoutes.Health, options: CreateHealthCheckOptions())
                .WithHttpLogging(loggingFields: HttpLoggingFields.None);
        app.MapGet(pattern: ApiRoutes.ServiceStatus, handler: ServiceStatusEndpoint.GetAsync)
                .WithName(endpointName: ServiceStatusEndpoint.OperationName)
                .WithTags(ServiceStatusEndpoint.Tag)
                .ProducesProblem(statusCode: StatusCodes.Status500InternalServerError);
        app.MapAccount();
        app.MapLibrary();
        app.MapResumes();
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        return app;
    }

    private static HealthCheckOptions CreateHealthCheckOptions()
    {
        return new HealthCheckOptions
        {
            ResponseWriter = HealthResponseWriter.WriteAsync,
            AllowCachingResponses = false,
        };
    }

    private static void ConfigureRequestLogging(HttpLoggingOptions options)
    {
        options.LoggingFields = HttpLoggingFields.RequestMethod
                | HttpLoggingFields.RequestPath
                | HttpLoggingFields.ResponseStatusCode
                | HttpLoggingFields.Duration;
        options.CombineLogs = true;
    }

    private static void ApplyJsonContract(JsonOptions options)
    {
        JsonContract.Configure(options: options.SerializerOptions);
    }

    private static void ConfigureProblemDetails(ProblemDetailsOptions options)
    {
        options.CustomizeProblemDetails = AddCodeByStatus;
    }

    private static void AddCodeByStatus(ProblemDetailsContext context)
    {
        int statusCode = context.ProblemDetails.Status ?? context.HttpContext.Response.StatusCode;
        ProblemCode? code = statusCode switch
        {
            StatusCodes.Status401Unauthorized => ProblemCode.NotSignedIn,
            StatusCodes.Status429TooManyRequests => ProblemCode.RateLimited,
            _ => null,
        };

        if (code is not null)
        {
            context.ProblemDetails.Extensions.TryAdd(key: ProblemResults.CodeMember, value: code);
        }
    }

    private static void AnswerABodyThatCannotBeBoundWith400(RouteHandlerOptions options)
    {
        options.ThrowOnBadRequest = false;
    }

    private static void AddRequestLimits(IServiceCollection services)
    {
        services.AddOptions<RateLimitOptions>()
                .BindConfiguration(
                        configSectionPath: RateLimitOptions.SectionName,
                        configureBinder: BindPrivateSetters)
                .BindConfiguration(
                        configSectionPath: RateLimitOptions.AccountSectionName,
                        configureBinder: BindPrivateSetters)
                .ValidateOnStart();
        services.AddSingleton<IValidateOptions<RateLimitOptions>, RateLimitOptionsValidator>();
        services.AddSingleton<ContentChangeCount>();
        services.AddRateLimiter(configureOptions: ConfigureRateLimiter);
    }

    private static void AddSession(IServiceCollection services)
    {
        services.AddOptions<SessionOptions>()
                .BindConfiguration(configSectionPath: SessionOptions.SectionName, configureBinder: BindPrivateSetters)
                .ValidateOnStart();
        services.AddSingleton<IValidateOptions<SessionOptions>, SessionOptionsValidator>();
        services.AddSingleton<IConfigureOptions<CookieAuthenticationOptions>, SessionCookieSetup>();
        services.AddScoped<SessionCookieEvents>();
        services.AddAuthentication(defaultScheme: SessionAuthentication.Scheme)
                .AddCookie(authenticationScheme: SessionAuthentication.Scheme);
        services.AddAuthorization();
    }

    private static void AddGoogleFlow(IServiceCollection services)
    {
        services.AddOptions<GoogleFlowOptions>()
                .BindConfiguration(
                        configSectionPath: GoogleFlowOptions.SectionName,
                        configureBinder: BindPrivateSetters)
                .BindConfiguration(
                        configSectionPath: GoogleFlowOptions.AppSectionName,
                        configureBinder: BindPrivateSetters)
                .ValidateOnStart();
        services.AddSingleton<IValidateOptions<GoogleFlowOptions>, GoogleFlowOptionsValidator>();
        services.AddSingleton<GoogleCookies>();
    }

    private static void BindPrivateSetters(BinderOptions options)
    {
        options.BindNonPublicProperties = true;
    }

    private static void ConfigureRateLimiter(RateLimiterOptions options)
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy<string, SignUpLimitPolicy>(policyName: SignUpLimitPolicy.Name);
        options.AddPolicy<string, SignInLimitPolicy>(policyName: SignInLimitPolicy.Name);
        options.AddPolicy<string, ResendVerificationLimitPolicy>(policyName: ResendVerificationLimitPolicy.Name);
        options.AddPolicy<string, ForgotPasswordLimitPolicy>(policyName: ForgotPasswordLimitPolicy.Name);
        options.AddPolicy<string, VerifyEmailLimitPolicy>(policyName: VerifyEmailLimitPolicy.Name);
        options.AddPolicy<string, ResetPasswordLimitPolicy>(policyName: ResetPasswordLimitPolicy.Name);
        options.AddPolicy<string, GoogleStartLimitPolicy>(policyName: GoogleStartLimitPolicy.Name);
        options.AddPolicy<string, GoogleCallbackLimitPolicy>(policyName: GoogleCallbackLimitPolicy.Name);
        options.AddPolicy<string, GoogleSignUpLimitPolicy>(policyName: GoogleSignUpLimitPolicy.Name);
    }
}
