using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AF.Shared.Dtos;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace AF.Client.Network
{
    public enum SignalRMessageType
    {
        Invocation = 1,
        StreamItem = 2,
        Completion = 3,
        StreamInvocation = 4,
        CancelInvocation = 5,
        Ping = 6,
        Close = 7
    }

    public class SignalRParsedFrame
    {
        public bool IsHandshake { get; set; }
        public string HandshakeError { get; set; }
        public SignalRMessageType MessageType { get; set; }
        public string Target { get; set; } = string.Empty;
        public string InvocationId { get; set; } = string.Empty;
        public JArray Arguments { get; set; }
        public string CloseError { get; set; }
        public string RawJson { get; set; } = string.Empty;
    }

    public class SignalRProtocolParser
    {
        public const char RecordSeparator = '\u001e';
        public const string HandshakePayload = "{\"protocol\":\"json\",\"version\":1}\u001e";
        public const string PingPayload = "{\"type\":6}\u001e";

        private readonly StringBuilder _buffer = new StringBuilder();
        public bool HandshakeCompleted { get; private set; }

        public void Reset()
        {
            _buffer.Clear();
            HandshakeCompleted = false;
        }

        public static string BuildInvocationFrame(string target, string invocationId, params object[] args)
        {
            var payload = new JObject
            {
                ["type"] = (int)SignalRMessageType.Invocation,
                ["target"] = target,
                ["arguments"] = JArray.FromObject(args ?? Array.Empty<object>(), JsonSerializer.Create(AFJsonSettings.Default))
            };
            if (!string.IsNullOrEmpty(invocationId))
            {
                payload["invocationId"] = invocationId;
            }
            return payload.ToString(Formatting.None) + RecordSeparator;
        }

        public List<SignalRParsedFrame> FeedBytes(byte[] buffer, int count)
        {
            if (buffer == null || count <= 0)
            {
                return new List<SignalRParsedFrame>();
            }

            var text = Encoding.UTF8.GetString(buffer, 0, count);
            return FeedText(text);
        }

        public List<SignalRParsedFrame> FeedText(string chunk)
        {
            var frames = new List<SignalRParsedFrame>();
            if (string.IsNullOrEmpty(chunk))
            {
                return frames;
            }

            _buffer.Append(chunk);

            while (true)
            {
                string current = _buffer.ToString();
                int sepIdx = current.IndexOf(RecordSeparator);
                if (sepIdx < 0)
                {
                    break;
                }

                string json = current.Substring(0, sepIdx);
                _buffer.Remove(0, sepIdx + 1);

                if (string.IsNullOrWhiteSpace(json))
                {
                    continue;
                }

                var obj = JObject.Parse(json);
                if (!HandshakeCompleted)
                {
                    string err = obj["error"]?.Value<string>();
                    HandshakeCompleted = string.IsNullOrEmpty(err);
                    frames.Add(new SignalRParsedFrame
                    {
                        IsHandshake = true,
                        HandshakeError = err,
                        RawJson = json
                    });
                    continue;
                }

                int typeVal = obj["type"]?.Value<int>() ?? 0;
                var parsed = new SignalRParsedFrame
                {
                    IsHandshake = false,
                    MessageType = (SignalRMessageType)typeVal,
                    Target = obj["target"]?.Value<string>() ?? string.Empty,
                    InvocationId = obj["invocationId"]?.Value<string>() ?? string.Empty,
                    Arguments = obj["arguments"] as JArray,
                    CloseError = obj["error"]?.Value<string>(),
                    RawJson = json
                };
                frames.Add(parsed);
            }

            return frames;
        }
    }

    public class SignalRWebSocketClient : MonoBehaviour
    {
        private ClientWebSocket _ws;
        private CancellationTokenSource _cts;
        private readonly SignalRProtocolParser _parser = new SignalRProtocolParser();
        private readonly ConcurrentQueue<Action> _mainThreadQueue = new ConcurrentQueue<Action>();
        private TaskCompletionSource<bool> _handshakeTcs;
        private int _invocationCounter;

        public bool IsConnected { get; private set; }
        public string LastError { get; private set; } = string.Empty;

        public event Action Connected;
        public event Action<string> Disconnected;
        public event Action<LobbyDto> LobbyUpdated;
        public event Action<HomesteadNotificationDto> HomesteadEvent;
        public event Action<TradeSessionDto> TradeUpdated;
        public event Action<EscrowContractDto> EscrowUpdated;

        private void Update()
        {
            DrainMainThreadQueue();
        }

        private void OnDestroy()
        {
            _ = DisconnectAsync();
        }

        public void DrainMainThreadQueue()
        {
            while (_mainThreadQueue.TryDequeue(out var action))
            {
                try
                {
                    action?.Invoke();
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
        }

        public async Task<bool> ConnectAsync(string baseHttpUrl, string jwtToken, CancellationToken ct = default)
        {
            await DisconnectAsync();

            if (string.IsNullOrWhiteSpace(baseHttpUrl) || string.IsNullOrWhiteSpace(jwtToken))
            {
                LastError = "Base URL and JWT token are required.";
                return false;
            }

            var wsUrl = BuildHubUrl(baseHttpUrl, jwtToken);
            _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            _ws = new ClientWebSocket();
            _parser.Reset();
            _handshakeTcs = new TaskCompletionSource<bool>();
            LastError = string.Empty;

            try
            {
                await _ws.ConnectAsync(new Uri(wsUrl), _cts.Token);
                await SendRawAsync(SignalRProtocolParser.HandshakePayload, _cts.Token);

                _ = Task.Run(() => ReceiveLoopAsync(_cts.Token), _cts.Token);

                using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(_cts.Token, timeoutCts.Token);
                using (linked.Token.Register(() => _handshakeTcs.TrySetResult(false)))
                {
                    bool ok = await _handshakeTcs.Task;
                    IsConnected = ok;
                    if (ok)
                    {
                        _mainThreadQueue.Enqueue(() => Connected?.Invoke());
                    }
                    return ok;
                }
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                IsConnected = false;
                return false;
            }
        }

        public static string BuildHubUrl(string baseHttpUrl, string jwtToken)
        {
            string trimmed = baseHttpUrl.TrimEnd('/');
            string wsBase;
            if (trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                wsBase = "wss://" + trimmed.Substring("https://".Length);
            }
            else if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            {
                wsBase = "ws://" + trimmed.Substring("http://".Length);
            }
            else
            {
                wsBase = trimmed;
            }

            return $"{wsBase}/hubs/game?access_token={Uri.EscapeDataString(jwtToken)}";
        }

        public async Task JoinLobbyGroupAsync(string lobbyId, CancellationToken ct = default)
        {
            if (!IsConnected || !_parser.HandshakeCompleted)
            {
                throw new InvalidOperationException("SignalR handshake must complete before invoking hub methods.");
            }

            string invId = Interlocked.Increment(ref _invocationCounter).ToString();
            string frame = SignalRProtocolParser.BuildInvocationFrame("JoinLobbyGroup", invId, lobbyId);
            await SendRawAsync(frame, ct);
        }

        public async Task LeaveLobbyGroupAsync(string lobbyId, CancellationToken ct = default)
        {
            if (!IsConnected || !_parser.HandshakeCompleted)
            {
                return;
            }

            string invId = Interlocked.Increment(ref _invocationCounter).ToString();
            string frame = SignalRProtocolParser.BuildInvocationFrame("LeaveLobbyGroup", invId, lobbyId);
            await SendRawAsync(frame, ct);
        }

        public async Task DisconnectAsync()
        {
            IsConnected = false;
            try
            {
                _cts?.Cancel();
            }
            catch { }

            if (_ws != null)
            {
                try
                {
                    if (_ws.State == WebSocketState.Open || _ws.State == WebSocketState.CloseReceived)
                    {
                        await _ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client disconnect", CancellationToken.None);
                    }
                }
                catch { }
                finally
                {
                    _ws.Dispose();
                    _ws = null;
                }
            }

            _cts?.Dispose();
            _cts = null;
        }

        private async Task SendRawAsync(string text, CancellationToken ct)
        {
            if (_ws == null || _ws.State != WebSocketState.Open)
            {
                return;
            }

            byte[] bytes = Encoding.UTF8.GetBytes(text);
            await _ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, ct);
        }

        private async Task ReceiveLoopAsync(CancellationToken ct)
        {
            var recvBuffer = new byte[8192];
            var messageBuffer = new List<byte>();

            try
            {
                while (!ct.IsCancellationRequested && _ws != null && _ws.State == WebSocketState.Open)
                {
                    var result = await _ws.ReceiveAsync(new ArraySegment<byte>(recvBuffer), ct);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        break;
                    }

                    for (int i = 0; i < result.Count; i++)
                    {
                        messageBuffer.Add(recvBuffer[i]);
                    }

                    if (!result.EndOfMessage)
                    {
                        continue;
                    }

                    byte[] packet = messageBuffer.ToArray();
                    messageBuffer.Clear();

                    var frames = _parser.FeedBytes(packet, packet.Length);
                    for (int i = 0; i < frames.Count; i++)
                    {
                        HandleParsedFrame(frames[i]);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Expected on shutdown
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
            }
            finally
            {
                IsConnected = false;
                _handshakeTcs?.TrySetResult(false);
                _mainThreadQueue.Enqueue(() => Disconnected?.Invoke(LastError));
            }
        }

        public void HandleParsedFrame(SignalRParsedFrame frame)
        {
            if (frame == null) return;

            if (frame.IsHandshake)
            {
                if (!string.IsNullOrEmpty(frame.HandshakeError))
                {
                    LastError = frame.HandshakeError;
                    _handshakeTcs?.TrySetResult(false);
                }
                else
                {
                    _handshakeTcs?.TrySetResult(true);
                }
                return;
            }

            switch (frame.MessageType)
            {
                case SignalRMessageType.Ping:
                    _ = SendRawAsync(SignalRProtocolParser.PingPayload, _cts?.Token ?? CancellationToken.None);
                    break;

                case SignalRMessageType.Close:
                    LastError = frame.CloseError ?? "Server closed SignalR connection.";
                    IsConnected = false;
                    _mainThreadQueue.Enqueue(() => Disconnected?.Invoke(LastError));
                    break;

                case SignalRMessageType.Invocation:
                    DispatchInvocation(frame);
                    break;

                case SignalRMessageType.Completion:
                    break;
            }
        }

        private void DispatchInvocation(SignalRParsedFrame frame)
        {
            if (frame.Arguments == null || frame.Arguments.Count == 0) return;
            var serializer = JsonSerializer.Create(AFJsonSettings.Default);
            var firstArg = frame.Arguments[0];

            switch (frame.Target)
            {
                case "LobbyUpdated":
                {
                    var dto = firstArg.ToObject<LobbyDto>(serializer);
                    _mainThreadQueue.Enqueue(() => LobbyUpdated?.Invoke(dto));
                    break;
                }
                case "HomesteadEvent":
                {
                    var dto = firstArg.ToObject<HomesteadNotificationDto>(serializer);
                    _mainThreadQueue.Enqueue(() => HomesteadEvent?.Invoke(dto));
                    break;
                }
                case "TradeUpdated":
                {
                    var dto = firstArg.ToObject<TradeSessionDto>(serializer);
                    _mainThreadQueue.Enqueue(() => TradeUpdated?.Invoke(dto));
                    break;
                }
                case "EscrowUpdated":
                {
                    var dto = firstArg.ToObject<EscrowContractDto>(serializer);
                    _mainThreadQueue.Enqueue(() => EscrowUpdated?.Invoke(dto));
                    break;
                }
            }
        }
    }
}
