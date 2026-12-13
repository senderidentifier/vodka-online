using VodkaSessionLauncher.Core.Models;

namespace VodkaSessionLauncher.Core.Services;

public sealed class ConnectionTracker
{
    private readonly Dictionary<string, SessionPlayer> _players = new(StringComparer.Ordinal);

    public IReadOnlyList<SessionPlayer> Players =>
        _players.Values.OrderBy(player => player.Id, StringComparer.Ordinal).ToArray();

    public void MarkConnected(string id, string name)
    {
        _players[id] = new SessionPlayer(id, name, "connected");
    }

    public void MarkDisconnected(string id)
    {
        if (_players.TryGetValue(id, out var player))
        {
            _players[id] = player with { State = "disconnected" };
        }
    }

    public void Remove(string id)
    {
        _players.Remove(id);
    }

    public void Clear()
    {
        _players.Clear();
    }
}
