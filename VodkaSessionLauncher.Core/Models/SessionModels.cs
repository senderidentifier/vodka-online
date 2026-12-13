namespace VodkaSessionLauncher.Core.Models;

public sealed record SessionPlayer(string Id, string Name, string State);

public sealed record SessionEvent(
    SessionEventKind Kind,
    string? Message = null,
    IReadOnlyList<SessionPlayer>? Players = null,
    int? LatencyMilliseconds = null);

public enum SessionEventKind
{
    Connecting,
    Connected,
    Ready,
    Disconnected,
    Players,
    Latency,
    Error
}
