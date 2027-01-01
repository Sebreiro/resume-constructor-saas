using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.RateLimiting;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;

namespace ResumeConstructor.Core.API.Protection;

/// <summary>
/// The base of a limit that counts the requests of one client address. The client address is the remote address
/// of the connection; when a request has none, as in a test host, every such request counts as one client. An
/// IPv4 address counts whole, also in its IPv6-mapped form. An IPv6 address counts by its network, the first 64
/// bits: one subscriber holds a whole such network, so a client that changes the rest of its address stays one
/// client. A host behind a reverse proxy sees the address of the proxy. The limiter is a fixed window with the
/// numbers of the entry and no queue: a request over the limit is refused at once. A derived policy names its
/// entry and may choose another limiter. A refused request is answered by <see cref="RateLimitRejection"/>,
/// which gets the window of the limit from the policy, because not every limiter names the time to wait. A
/// derived policy may answer a refused request in another way, when the caller of its route is not the app. The
/// policy writes no log entry, so no client address reaches a log.
/// </summary>
internal abstract class ClientAddressLimitPolicy : IRateLimiterPolicy<string>
{
    /// <inheritdoc />
    public Func<OnRejectedContext, CancellationToken, ValueTask>? OnRejected => Reject;

    /// <inheritdoc />
    public RateLimitPartition<string> GetPartition(HttpContext httpContext)
    {
        return CreatePartition(clientAddress: ClientAddressOf(address: httpContext.Connection.RemoteIpAddress));
    }

    /// <summary>Initializes a new instance of the <see cref="ClientAddressLimitPolicy"/> class.</summary>
    /// <param name="entry">The numbers of the limit.</param>
    protected ClientAddressLimitPolicy(RateLimitEntryOptions entry)
    {
        Entry = entry;
    }

    /// <summary>Gets the numbers of the limit.</summary>
    protected RateLimitEntryOptions Entry { get; }

    /// <summary>
    /// Makes the partition of one client address with its limiter: a fixed window with the numbers of the entry
    /// and no queue.
    /// </summary>
    /// <param name="clientAddress">The client address, the key of the partition.</param>
    /// <returns>The partition of the client address.</returns>
    protected virtual RateLimitPartition<string> CreatePartition(string clientAddress)
    {
        return RateLimitPartition.GetFixedWindowLimiter(partitionKey: clientAddress, factory: FixedWindow);
    }

    /// <summary>
    /// Answers a request over the limit: the status 429 with the problem body and <c>Retry-After</c>, written
    /// by <see cref="RateLimitRejection"/>. A derived policy overrides it when the caller of its route cannot
    /// read such an answer.
    /// </summary>
    /// <param name="context">The refused request and the lease that refused it.</param>
    /// <param name="cancellationToken">The token of the request.</param>
    /// <returns>A task that completes when the answer is written.</returns>
    protected virtual ValueTask Reject(OnRejectedContext context, CancellationToken cancellationToken)
    {
        return RateLimitRejection.WriteAsync(context: context, window: Entry.Window);
    }

    private const string NoAddress = "no-address";

    /// <summary>
    /// The number of bytes of an IPv6 address that name its network: the first 64 bits. One subscriber holds a
    /// whole such network, so the rest of the address is the choice of the client.
    /// </summary>
    private const int Ipv6NetworkBytes = 8;

    private static string ClientAddressOf(IPAddress? address)
    {
        if (address is null)
        {
            return NoAddress;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            return address.MapToIPv4().ToString();
        }

        return address.AddressFamily == AddressFamily.InterNetworkV6
                ? Ipv6NetworkOf(address: address)
                : address.ToString();
    }

    private static string Ipv6NetworkOf(IPAddress address)
    {
        byte[] bytes = address.GetAddressBytes();
        Array.Clear(array: bytes, index: Ipv6NetworkBytes, length: bytes.Length - Ipv6NetworkBytes);
        return $"{new IPAddress(address: bytes)}/64";
    }

    private FixedWindowRateLimiterOptions FixedWindow(string clientAddress)
    {
        return new FixedWindowRateLimiterOptions
        {
            PermitLimit = Entry.PermitLimit,
            Window = Entry.Window,
            QueueLimit = 0,
        };
    }
}
