namespace Rezepte.Web.Security;

/// <summary>
/// Thrown when an outgoing connection for user controlled content would target a loopback,
/// link local, private or otherwise internal network address.
/// </summary>
public sealed class BlockedRemoteAddressException : IOException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BlockedRemoteAddressException"/> class.
    /// </summary>
    /// <param name="host">Host name or address literal the connection was requested for.</param>
    public BlockedRemoteAddressException(string host)
        : base($"Connections to internal network addresses are not allowed (host: {host}).")
    {
        Host = host;
    }

    /// <summary>
    /// Gets the host name or address literal the connection was requested for.
    /// </summary>
    public string Host { get; }
}
