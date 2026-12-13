using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using VodkaSessionLauncher.Core.Models;
using VodkaSessionLauncher.Core.Services;
using VodkaSessionRelay;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var rooms = new ConcurrentDictionary<string, RelayRoom>();
var jsonOptions = new JsonSerializerOptions
{
    PropertyNameCaseInsensitive = true
};
var certificateManager = new OpenVpnCertificateManager();

app.UseWebSockets();
app.MapGet("/health", () => "ok");
app.MapPost("/network/config", async (
    NetworkConfigRequest request,
    CancellationToken cancellationToken) =>
{
    var code = request.Code.Trim().ToUpperInvariant();
    if (!SessionCode.IsValid(code)
        || !rooms.TryGetValue(code, out var room)
        || room.Host is null)
    {
        return Results.BadRequest("Code de session invalide.");
    }

    try
    {
        var configuration = await certificateManager.IssueClientAsync(
            code,
            request.PlayerName,
            cancellationToken);
        return Results.Ok(configuration);
    }
    catch (Exception exception)
    {
        return Results.Problem(
            exception.Message,
            statusCode: StatusCodes.Status500InternalServerError);
    }
});
app.MapPost("/network/revoke", async (
    NetworkRevokeRequest request,
    CancellationToken cancellationToken) =>
{
    var code = request.Code.Trim().ToUpperInvariant();
    if (!SessionCode.IsValid(code)
        || !rooms.TryGetValue(code, out _))
    {
        return Results.BadRequest("Code de session invalide.");
    }

    try
    {
        await certificateManager.RevokeClientAsync(
            request.ClientName,
            cancellationToken);
        return Results.Ok();
    }
    catch (Exception exception)
    {
        return Results.Problem(
            exception.Message,
            statusCode: StatusCodes.Status400BadRequest);
    }
});
app.Map("/relay", async context =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }

    var socket = await context.WebSockets.AcceptWebSocketAsync();
    var client = new RelayClient(socket);
    await HandleClientAsync(client, rooms, jsonOptions);
});

var cleanupTask = Task.Run(async () =>
{
    using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
    while (await timer.WaitForNextTickAsync(app.Lifetime.ApplicationStopping))
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var entry in rooms)
        {
            if (entry.Value.ExpiresAt <= now)
            {
                rooms.TryRemove(entry.Key, out _);
            }
        }
    }
});

var port = int.TryParse(
    Environment.GetEnvironmentVariable("PORT"),
    out var configuredPort)
        ? configuredPort
        : 8787;
app.Run($"http://0.0.0.0:{port}");

static async Task HandleClientAsync(
    RelayClient client,
    ConcurrentDictionary<string, RelayRoom> rooms,
    JsonSerializerOptions jsonOptions)
{
    var buffer = new byte[4096];
    string? code = null;
    try
    {
        while (client.Socket.State == WebSocketState.Open)
        {
            var result = await client.Socket.ReceiveAsync(
                new ArraySegment<byte>(buffer),
                CancellationToken.None);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                break;
            }

            var json = Encoding.UTF8.GetString(buffer, 0, result.Count);
            var request = JsonSerializer.Deserialize<RelayRequest>(json, jsonOptions);
            if (request is null)
            {
                await client.SendAsync(
                    new RelayResponse("error", "Requête invalide.", null, null));
                continue;
            }

            var normalizedCode = request.Code?.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(normalizedCode)
                || !SessionCode.IsValid(normalizedCode))
            {
                await client.SendAsync(
                    new RelayResponse("error", "Code de session invalide.", null, null));
                continue;
            }
            code = normalizedCode;

            if (request.Type == "host")
            {
                var room = rooms.GetOrAdd(normalizedCode, _ => new RelayRoom());
                room.Touch();
                if (room.Host is not null)
                {
                    await client.SendAsync(
                        new RelayResponse(
                            "error",
                            "Cette session possède déjà un hôte.",
                            null,
                            null));
                    continue;
                }

                client.Name = request.PlayerName ?? "Hôte";
                client.Role = "host";
                room.Host = client;
                await room.SendRosterAsync();
            }
            else if (request.Type == "join")
            {
                if (!rooms.TryGetValue(normalizedCode, out var room)
                    || room.Host is null)
                {
                    await client.SendAsync(
                        new RelayResponse(
                            "error",
                            "Session introuvable ou hôte déconnecté.",
                            null,
                            null));
                    continue;
                }

                room.Touch();
                client.Name = request.PlayerName ?? "Joueur";
                client.Role = "joiner";
                room.Joiners.TryAdd(client.Id, client);
                await room.SendRosterAsync();
            }
            else if (request.Type == "ping")
            {
                await client.SendAsync(
                    new RelayResponse("pong", null, null, request.Timestamp));
            }
            else
            {
                await client.SendAsync(
                    new RelayResponse("error", "Type de requête invalide.", null, null));
            }
        }
    }
    catch (WebSocketException)
    {
    }
    finally
    {
        if (code is not null && rooms.TryGetValue(code, out var room))
        {
            await room.RemoveAsync(client);
        }

        if (client.Socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
        {
            await client.Socket.CloseAsync(
                WebSocketCloseStatus.NormalClosure,
                "session fermée",
                CancellationToken.None);
        }
        client.Socket.Dispose();
    }
}

sealed class RelayRoom
{
    private readonly ConcurrentDictionary<Guid, RelayClient> _joiners = new();

    public RelayClient? Host { get; set; }
    public ConcurrentDictionary<Guid, RelayClient> Joiners => _joiners;
    public DateTimeOffset ExpiresAt { get; private set; } =
        DateTimeOffset.UtcNow.AddMinutes(30);

    public void Touch()
    {
        ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(30);
    }

    public async Task SendRosterAsync()
    {
        var players = new List<SessionPlayer>();
        if (Host is not null)
        {
            players.Add(new SessionPlayer("host", Host.Name, "connected"));
        }

        foreach (var joiner in Joiners.Values)
        {
            players.Add(new SessionPlayer(
                joiner.Id.ToString(),
                joiner.Name,
                "connected"));
        }

        var response = new RelayResponse(
            "roster",
            null,
            players,
            null);
        var clients = Joiners.Values.Append(Host).Where(client => client is not null);
        await Task.WhenAll(clients.Select(client => client!.SendAsync(response)));
    }

    public async Task RemoveAsync(RelayClient client)
    {
        if (ReferenceEquals(Host, client))
        {
            Host = null;
            foreach (var joiner in Joiners.Values)
            {
                await joiner.SendAsync(
                    new RelayResponse(
                        "error",
                        "L’hôte a fermé la session.",
                        null,
                        null));
            }
            Joiners.Clear();
        }
        else
        {
            Joiners.TryRemove(client.Id, out _);
        }

        await SendRosterAsync();
    }
}

sealed class RelayClient(WebSocket socket)
{
    private readonly SemaphoreSlim _sendLock = new(1, 1);

    public Guid Id { get; } = Guid.NewGuid();
    public WebSocket Socket { get; } = socket;
    public string Name { get; set; } = "Joueur";
    public string Role { get; set; } = "joiner";

    public async Task SendAsync(RelayResponse response)
    {
        var json = JsonSerializer.Serialize(response);
        var bytes = Encoding.UTF8.GetBytes(json);
        await _sendLock.WaitAsync();
        try
        {
            await Socket.SendAsync(
                new ArraySegment<byte>(bytes),
                WebSocketMessageType.Text,
                true,
                CancellationToken.None);
        }
        finally
        {
            _sendLock.Release();
        }
    }
}

sealed record RelayRequest(
    string? Type,
    string? Code,
    string? PlayerName,
    long? Timestamp);

sealed record RelayResponse(
    string Type,
    string? Message,
    IReadOnlyList<SessionPlayer>? Players,
    long? Timestamp);

sealed record NetworkConfigRequest(
    string Code,
    string PlayerName);

sealed record NetworkRevokeRequest(
    string Code,
    string ClientName);
