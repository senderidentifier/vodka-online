using VodkaSessionLauncher.Core.Services;

namespace VodkaSessionLauncher.Tests;

public sealed class ConnectionTrackerTests
{
    [Fact]
    public void MarkDisconnected_ChangesState()
    {
        var tracker = new ConnectionTracker();
        tracker.MarkConnected("peer-1", "Alex");

        tracker.MarkDisconnected("peer-1");

        Assert.Equal("disconnected", tracker.Players.Single().State);
    }

    [Fact]
    public void MarkConnected_ReconnectsExistingPlayer()
    {
        var tracker = new ConnectionTracker();
        tracker.MarkConnected("peer-1", "Alex");
        tracker.MarkDisconnected("peer-1");

        tracker.MarkConnected("peer-1", "Alex");

        Assert.Equal("connected", tracker.Players.Single().State);
    }
}
