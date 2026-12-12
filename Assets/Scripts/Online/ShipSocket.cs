using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ImHuman.Online
{
    // The queue is the only handoff to Unity. Each connection owns its own queue.
    internal sealed class ShipSocket : IDisposable
    {
        internal enum Kind { Connected, Text, Voice, Disconnected }
        internal readonly ConcurrentQueue<(Kind kind, string text, byte[] voice)> Events = new();
        private readonly SemaphoreSlim sendGate = new(1, 1);
        private readonly ClientWebSocket socket = new();
        private readonly CancellationTokenSource lifetime = new();

        internal ShipSocket(Uri address) { _ = Receive(address); }

        private async Task Receive(Uri address)
        {
            try
            {
                using var deadline = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
                deadline.CancelAfter(TimeSpan.FromSeconds(8));
                await socket.ConnectAsync(address, deadline.Token).ConfigureAwait(false);
                Events.Enqueue((Kind.Connected, null, null));
                var buffer = new byte[8192];
                using var message = new MemoryStream();
                while (!lifetime.IsCancellationRequested)
                {
                    var part = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), lifetime.Token).ConfigureAwait(false);
                    if (part.MessageType == WebSocketMessageType.Close) break;
                    bool binary = part.MessageType == WebSocketMessageType.Binary;
                    if (message.Length + part.Count > (binary ? 1024 : 128 * 1024))
                        throw new InvalidDataException();
                    message.Write(buffer, 0, part.Count);
                    if (!part.EndOfMessage) continue;
                    if (binary)
                    {
                        if (message.Length == VoiceWire.IncomingSize && Events.Count < 96)
                            Events.Enqueue((Kind.Voice, null, message.ToArray()));
                    }
                    else Events.Enqueue((Kind.Text, Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length), null));
                    message.SetLength(0);
                }
            }
            catch (Exception e) when (e is WebSocketException || e is OperationCanceledException ||
                                      e is InvalidDataException || e is ObjectDisposedException) { }
            finally { Events.Enqueue((Kind.Disconnected, null, null)); }
        }

        internal Task Send(string json) => SendFrame(Encoding.UTF8.GetBytes(json), false);
        internal Task SendVoice(byte[] frame) => SendFrame(frame, true);

        private async Task SendFrame(byte[] data, bool voice)
        {
            bool locked = false;
            try
            {
                if (voice)
                {
                    if (!sendGate.Wait(0)) return; // Drop audio rather than queue it behind a stalled send.
                }
                else await sendGate.WaitAsync(lifetime.Token).ConfigureAwait(false);
                locked = true;
                await socket.SendAsync(new ArraySegment<byte>(data),
                    voice ? WebSocketMessageType.Binary : WebSocketMessageType.Text, true, lifetime.Token).ConfigureAwait(false);
            }
            catch (Exception e) when (e is WebSocketException || e is OperationCanceledException ||
                                      e is ObjectDisposedException || e is InvalidOperationException)
            { Events.Enqueue((Kind.Disconnected, null, null)); }
            finally { if (locked) sendGate.Release(); }
        }

        public void Dispose()
        {
            lifetime.Cancel();
            socket.Dispose();
            lifetime.Dispose();
        }
    }
}
