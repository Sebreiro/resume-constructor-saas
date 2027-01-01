using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;

namespace ResumeConstructor.Core.Integration.Google;

/// <summary>
/// Reads a document of the identity provider, the discovery document or the key set, for the token library. It
/// uses the named <see cref="HttpClient"/> of the client factory of the host, so the adapter constructs no client
/// of its own and a test host can keep every call in process. When the authority of the provider is an
/// <c>https</c> address it reads no address that is not <c>https</c>, so a discovery document cannot point the
/// client at a plain address.
/// </summary>
internal sealed class FactoryDocumentRetriever : IDocumentRetriever
{
    /// <summary>Initializes a new instance of the <see cref="FactoryDocumentRetriever"/> class.</summary>
    /// <param name="clientFactory">The client factory of the host, which makes the named client.</param>
    /// <param name="options">The settings of the client, which hold the authority of the provider.</param>
    public FactoryDocumentRetriever(IHttpClientFactory clientFactory, IOptions<GoogleOptions> options)
    {
        _clientFactory = clientFactory;
        _options = options;
    }

    /// <summary>Reads the document at an address of the provider as text.</summary>
    /// <param name="address">The absolute address of the document.</param>
    /// <param name="cancel">A token that cancels the call before the document is read.</param>
    /// <returns>The text of the document.</returns>
    /// <exception cref="InvalidOperationException">
    /// The authority is an <c>https</c> address and the address of the document is not.
    /// </exception>
    /// <exception cref="HttpRequestException">The provider did not answer with a success status.</exception>
    public async Task<string> GetDocumentAsync(string address, CancellationToken cancel)
    {
        if (!_options.Value.Allows(address: address))
        {
            throw new InvalidOperationException(message: PlainAddressRefused);
        }

        using HttpClient client = _clientFactory.CreateClient(name: GoogleRegistration.HttpClientName);
        using HttpResponseMessage response = await client.GetAsync(requestUri: address, cancellationToken: cancel);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(cancellationToken: cancel);
    }

    private const string PlainAddressRefused =
            "A document of the identity provider is read over https only, because the authority is an https address.";

    private readonly IHttpClientFactory _clientFactory;
    private readonly IOptions<GoogleOptions> _options;
}
