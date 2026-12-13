using System.Net.WebSockets;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using VodkaSessionLauncher.Core.Models;

namespace VodkaSessionLauncher.Core.Services;

public sealed class RelaySession
{
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private readonly HttpClient _httpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(8)
    };
    private CancellationTokenSource _stopSource = new();
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private ClientWebSocket? _socket;
    private string? _role;
    private string? _code;
    private string? _playerName;
    private string? _relayUrl;
    private Task? _receiveTask;
    private Task? _pingTask;
    private OpenVpnConfiguration? _networkConfiguration;

    public event EventHandler<SessionEvent>? EventReceived;

    public async Task HostAsync(
        string code,
        string playerName,
        string relayUrl,
        CancellationToken cancellationToken = default)
    {
        await StartAsync("host", code, playerName, relayUrl, cancellationToken);
    }

    public async Task JoinAsync(
        string code,
        string playerName,
        string relayUrl,
        CancellationToken cancellationToken = default)
    {
        await StartAsync("join", code, playerName, relayUrl, cancellationToken);
    }

    public async Task TestAsync(
        string relayUrl,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(relayUrl))
        {
            throw new InvalidOperationException(
                "Aucune URL de relais n’est configurée.");
        }

        using var socket = new ClientWebSocket();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(8));
        await socket.ConnectAsync(new Uri(relayUrl), timeout.Token);
        if (socket.State != WebSocketState.Open)
        {
            throw new InvalidOperationException("Le relais n’a pas accepté la connexion.");
        }
    }

    public async Task<OpenVpnConfiguration> RequestNetworkConfigurationAsync(
        string code,
        string playerName,
        string relayUrl,
        CancellationToken cancellationToken = default)
    {
        if (!SessionCode.IsValid(code))
        {
            throw new InvalidOperationException("Code de session invalide.");
        }

        var uri = new Uri(relayUrl);
        var builder = new UriBuilder(uri)
        {
            Scheme = uri.Scheme.Equals("wss", StringComparison.OrdinalIgnoreCase)
                ? "https"
                : "http",
            Path = "/network/config",
            Query = string.Empty,
            Fragment = string.Empty
        };
        var response = await _httpClient.PostAsJsonAsync(
            builder.Uri,
            new NetworkConfigRequest(
                SessionCode.Normalize(code),
                playerName.Trim()),
            cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Configuration réseau refusée ({(int)response.StatusCode}).");
        }

        var configuration = await response.Content
            .ReadFromJsonAsync<OpenVpnConfiguration>(cancellationToken);
        if (configuration is null)
        {
            throw new InvalidOperationException(
                "Le relais n’a pas fourni de configuration réseau.");
        }

        _networkConfiguration = configuration;
        return configuration;
    }

    public async Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        if (_networkConfiguration is not null)
        {
            try
            {
                await RevokeNetworkConfigurationAsync(
                    _networkConfiguration.ClientName,
                    _relayUrl!,
                    cancellationToken);
            }
            catch (Exception exception)
            {
                Raise(new SessionEvent(
                    SessionEventKind.Error,
                    $"Révocation du certificat impossible : {exception.Message}"));
            }
        }

        _stopSource.Cancel();
        if (_socket is not null)
        {
            try
            {
                await _socket.CloseAsync(
                    WebSocketCloseStatus.NormalClosure,
                    "session fermée",
                    cancellationToken);
            }
            catch (WebSocketException)
            {
            }
        }

        _socket?.Dispose();
        _socket = null;
        _role = null;
        _code = null;
        _playerName = null;
        _relayUrl = null;
        _networkConfiguration = null;
        _stopSource.Dispose();
        _stopSource = new CancellationTokenSource();
        Raise(new SessionEvent(SessionEventKind.Disconnected, "Session fermée."));
    }

    private async Task StartAsync(
        string role,
        string code,
        string playerName,
        string relayUrl,
        CancellationToken cancellationToken)
    {
        if (!SessionCode.IsValid(code))
        {
            throw new InvalidOperationException("Code de session invalide.");
        }

        if (string.IsNullOrWhiteSpace(playerName))
        {
            throw new InvalidOperationException("Renseignez votre nom dans les paramètres.");
        }

        if (string.IsNullOrWhiteSpace(relayUrl))
        {
            throw new InvalidOperationException(
                "Configurez l’URL du relais dans les paramètres.");
        }

        _stopSource.Dispose();
        _stopSource = new CancellationTokenSource();
        _role = role;
        _code = SessionCode.Normalize(code);
        _playerName = playerName.Trim();
        _relayUrl = relayUrl.Trim();
        Raise(new SessionEvent(SessionEventKind.Connecting, "Connexion au relais…"));
        await ConnectAndRegisterAsync(cancellationToken);
    }

    private async Task ConnectAndRegisterAsync(CancellationToken cancellationToken)
    {
        var socket = new ClientWebSocket();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(8));
        await socket.ConnectAsync(new Uri(_relayUrl!), timeout.Token);
        _socket = socket;
        Raise(new SessionEvent(SessionEventKind.Connected, "Relais connecté."));

        await SendAsync(
            new RelayRequest(
                _role!,
                _code!,
                _playerName!,
                null,
                null),
            cancellationToken);

        _receiveTask = ReceiveLoopAsync(_stopSource.Token);
        _pingTask = PingLoopAsync(_stopSource.Token);
    }

    private async Task ReceiveLoopAsync(CancellationToken cancellationToken)
    {
        var buffer = new byte[4096];
        try
        {
            while (_socket is { State: WebSocketState.Open })
            {
                var result = await _socket.ReceiveAsync(
                    new ArraySegment<byte>(buffer),
                    cancellationToken);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    break;
                }

                var json = Encoding.UTF8.GetString(buffer, 0, result.Count);
                var response = JsonSerializer.Deserialize<RelayResponse>(json, _jsonOptions);
                if (response is null)
                {
                    continue;
                }

                if (response.Type == "roster")
                {
                    Raise(new SessionEvent(
                        SessionEventKind.Players,
                        Players: response.Players ?? Array.Empty<SessionPlayer>()));
                }
                else if (response.Type == "pong" && response.Timestamp is long timestamp)
                {
                    Raise(new SessionEvent(
                        SessionEventKind.Latency,
                        LatencyMilliseconds: (int)Math.Min(
                            int.MaxValue,
                            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - timestamp)));
                }
                else if (response.Type == "error")
                {
                    Raise(new SessionEvent(
                        SessionEventKind.Error,
                        response.Message ?? "Erreur du relais."));
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (WebSocketException ex)
        {
            Raise(new SessionEvent(SessionEventKind.Error, ex.Message));
        }
        finally
        {
            if (!_stopSource.IsCancellationRequested)
            {
                Raise(new SessionEvent(
                    SessionEventKind.Disconnected,
                    "Connexion au relais perdue."));
                await ReconnectAsync(cancellationToken);
            }
        }
    }

    private async Task PingLoopAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
                await SendAsync(
                    new RelayRequest(
                        "ping",
                        _code!,
                        null,
                        null,
                        DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()),
                    cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (WebSocketException)
        {
        }
    }

    private async Task ReconnectAsync(CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                Raise(new SessionEvent(
                    SessionEventKind.Connecting,
                    $"Reconnexion au relais ({attempt}/3)…"));
                await Task.Delay(
                    TimeSpan.FromSeconds(attempt),
                    cancellationToken);
                await ConnectAndRegisterAsync(cancellationToken);
                return;
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                if (attempt == 3)
                {
                    Raise(new SessionEvent(
                        SessionEventKind.Error,
                        $"Reconnexion impossible : {exception.Message}"));
                }
            }
        }
    }

    private async Task RevokeNetworkConfigurationAsync(
        string clientName,
        string relayUrl,
        CancellationToken cancellationToken)
    {
        var uri = new Uri(relayUrl);
        var builder = new UriBuilder(uri)
        {
            Scheme = uri.Scheme.Equals("wss", StringComparison.OrdinalIgnoreCase)
                ? "https"
                : "http",
            Path = "/network/revoke",
            Query = string.Empty,
            Fragment = string.Empty
        };
        var response = await _httpClient.PostAsJsonAsync(
            builder.Uri,
            new NetworkRevokeRequest(_code!, clientName),
            cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private async Task SendAsync(
        RelayRequest request,
        CancellationToken cancellationToken)
    {
        if (_socket is null)
        {
            throw new InvalidOperationException("Le relais n’est pas connecté.");
        }

        var json = JsonSerializer.Serialize(request);
        var bytes = Encoding.UTF8.GetBytes(json);
        await _sendLock.WaitAsync(cancellationToken);
        try
        {
            await _socket.SendAsync(
                new ArraySegment<byte>(bytes),
                WebSocketMessageType.Text,
                true,
                cancellationToken);
        }
        finally
        {
            _sendLock.Release();
        }
    }

    private void Raise(SessionEvent sessionEvent)
    {
        EventReceived?.Invoke(this, sessionEvent);
    }

    private sealed record RelayRequest(
        string Type,
        string Code,
        string? PlayerName,
        IReadOnlyList<SessionPlayer>? Players,
        long? Timestamp);

    private sealed record RelayResponse(
        string? Type,
        string? Message,
        IReadOnlyList<SessionPlayer>? Players,
        long? Timestamp);

    private sealed record NetworkConfigRequest(
        string Code,
        string PlayerName);

    private sealed record NetworkRevokeRequest(
        string Code,
        string ClientName);
}
