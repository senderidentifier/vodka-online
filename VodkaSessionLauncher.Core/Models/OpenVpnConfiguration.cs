namespace VodkaSessionLauncher.Core.Models;

public sealed record OpenVpnConfiguration(
    string ConfigText,
    string VirtualIp,
    string RemoteEndpoint,
    string ClientName);
