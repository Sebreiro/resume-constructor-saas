namespace ResumeConstructor.Core.API.Abstractions;

/// <summary>
/// The request header that every request that is not a <c>GET</c> carries. A page of another site cannot add a
/// custom header to a request without the consent of the service, so the header tells the app's own calls apart.
/// </summary>
public static class ApiHeaders
{
    /// <summary>The name of the header that every request that is not a <c>GET</c> carries.</summary>
    public const string Request = "X-RC-Request";

    /// <summary>The value of the header that every request that is not a <c>GET</c> carries.</summary>
    public const string RequestValue = "1";
}
