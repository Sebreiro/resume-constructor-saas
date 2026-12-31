namespace ResumeConstructor.Core.API.Abstractions;

/// <summary>
/// The request header that every request under <c>/api</c> carries unless its method is <c>GET</c>, <c>HEAD</c>
/// or <c>OPTIONS</c>. A page of another site cannot add a custom header to a request without the consent of the
/// service, so the header tells the app's own calls apart.
/// </summary>
public static class ApiHeaders
{
    /// <summary>The name of the header.</summary>
    public const string Request = "X-RC-Request";

    /// <summary>The value of the header.</summary>
    public const string RequestValue = "1";
}
