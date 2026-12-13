using System.Net;
using System.Net.Sockets;
using Rezepte.Web.Security;

namespace Rezepte.Web.Services.Http;

/// <summary>
/// Configuration of the named <see cref="HttpClient"/> used for user controlled outgoing requests.
/// The primary handler validates the address that is actually connected to, so DNS rebinding
/// cannot bypass <see cref="RemoteUrlGuard"/>, and never follows redirects on its own.
/// </summary>
public static class RemoteContentHttpClient
{
    /// <summary>
    /// Name of the HTTP client registration.
    /// </summary>
    public const string Name = "RemoteContent";

    /// <summary>
    /// Creates the primary handler for the remote content client.
    /// </summary>
    /// <returns>The configured handler.</returns>
    public static SocketsHttpHandler CreateHandler() => CreateHandler(ResolveAsync);

    /// <summary>
    /// Creates the primary handler for the remote content client with a custom DNS resolver.
    /// </summary>
    /// <param name="resolver">Resolves a host name to its addresses.</param>
    /// <returns>The configured handler.</returns>
    internal static SocketsHttpHandler CreateHandler(Func<string, CancellationToken, Task<IPAddress[]>> resolver)
    {
        ArgumentNullException.ThrowIfNull(resolver);
        return new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseProxy = false,
            UseCookies = false,
            AutomaticDecompression = DecompressionMethods.None,
            PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            ConnectCallback = (context, ct) => ConnectToPublicAddressAsync(context.DnsEndPoint, resolver, ct)
        };
    }

    /// <summary>
    /// Resolves the host, rejects internal addresses and opens a TCP connection to one of the
    /// validated addresses.
    /// </summary>
    /// <param name="endPoint">Host and port requested by the HTTP stack.</param>
    /// <param name="resolver">Resolves a host name to its addresses.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The connected network stream.</returns>
    /// <exception cref="BlockedRemoteAddressException">The host resolves to an internal address.</exception>
    internal static async ValueTask<Stream> ConnectToPublicAddressAsync(
        DnsEndPoint endPoint,
        Func<string, CancellationToken, Task<IPAddress[]>> resolver,
        CancellationToken ct)
    {
        var host = endPoint.Host.Trim('[', ']');
        var addresses = IPAddress.TryParse(host, out var literal)
            ? [literal]
            : await resolver(host, ct).ConfigureAwait(false);

        if (addresses.Length == 0)
        {
            throw new SocketException((int)SocketError.HostNotFound);
        }

        if (addresses.Any(RemoteUrlGuard.IsInternalAddress))
        {
            throw new BlockedRemoteAddressException(host);
        }

        SocketException? lastError = null;
        foreach (var address in addresses)
        {
            var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                await socket.ConnectAsync(new IPEndPoint(address, endPoint.Port), ct).ConfigureAwait(false);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch (SocketException ex)
            {
                socket.Dispose();
                lastError = ex;
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }

        throw lastError!;
    }

    private static Task<IPAddress[]> ResolveAsync(string host, CancellationToken ct) =>
        Dns.GetHostAddressesAsync(host, ct);
}
