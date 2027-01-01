namespace ResumeConstructor.Core.API.Abstractions.Account;

/// <summary>
/// The body of the answer <c>200</c> of <c>POST /api/account/google/start</c>: the address of the identity
/// provider the app moves the browser to. The body holds no other value of the sign-in.
/// </summary>
public sealed class GoogleStartResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="GoogleStartResponseDto"/> class.</summary>
    /// <param name="address">The absolute address of the identity provider the browser goes to.</param>
    public GoogleStartResponseDto(string address)
    {
        Address = address;
    }

    /// <summary>Gets the absolute address of the identity provider the browser goes to.</summary>
    public string Address { get; private set; }
}
