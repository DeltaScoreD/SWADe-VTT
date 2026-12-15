using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Concurrent;
using System.Text;

namespace Swade
{
    // Сокеты работают вне главного потока. Обработчики Unity вызываются только при Pump.
    public sealed class Transport : IDisposable
    {
        public sealed class Peer : IDisposable
        {
            public volatile Player player;
            readonly TcpClient client;
            readonly ConcurrentQueue<byte[]> queue = new();
            readonly SemaphoreSlim ready = new(0);
            int closed, pending;
            public Peer(TcpClient client)
            {
                this.client = client;
                client.NoDelay = true;
            }
            public void Send(string json) => Send(Encoding.UTF8.GetBytes(json));
            public void Send(byte[] bytes)
            {
                if (closed != 0)
                    return;
                if (Interlocked.Add(ref pending, bytes.Length) > 48000000)
                {
                    Dispose();
                    return;
                }
                queue.Enqueue(bytes);
                ready.Release();
            }
            async Task Write(NetworkStream stream)
            {
                try
                {
                    while (closed == 0)
                    {
                        await ready.WaitAsync().ConfigureAwait(false);
                        if (!queue.TryDequeue(out var bytes))
                            continue;
                        await stream.WriteAsync(BitConverter.GetBytes(bytes.Length), 0, 4).ConfigureAwait(false);
                        await stream.WriteAsync(bytes, 0, bytes.Length).ConfigureAwait(false);
                        Interlocked.Add(ref pending, -bytes.Length);
                    }
                }
                catch (Exception) { Dispose(); }
            }
            static async Task Read(NetworkStream stream, byte[] buf)
            {
                for (int i = 0; i < buf.Length;)
                {
                    int n = await stream.ReadAsync(buf, i, buf.Length - i).ConfigureAwait(false);
                    if (n == 0)
                        throw new EndOfStreamException();
                    i += n;
                }
            }
            public async Task Run(Transport channel, bool host)
            {
                try
                {
                    var stream = client.GetStream();
                    using var handshake = new Timer(_ => { if (host && player == null) Dispose(); }, null, 15000, Timeout.Infinite);
                    _ = Write(stream);
                    var header = new byte[4];
                    while (closed == 0)
                    {
                        await Read(stream, header).ConfigureAwait(false);
                        int n = BitConverter.ToInt32(header, 0);
                        if (n < 1 || n > (host ? 16384 : 24000000))
                            break;
                        var packet = new byte[n];
                        await Read(stream, packet).ConfigureAwait(false);
                        if (Interlocked.Add(ref channel.buffered, n) > 48000000)
                        {
                            Interlocked.Add(ref channel.buffered, -n);
                            break;
                        }
                        if (channel.events.Count > 1024)
                        {
                            Interlocked.Add(ref channel.buffered, -n);
                            break;
                        }
                        channel.events.Enqueue((this, packet));
                    }
                }
                catch (Exception) { }
                finally
                {
                    Dispose();
                    channel.peers.TryRemove(this, out _);
                    channel.events.Enqueue((this, null));
                }
            }
            public void Dispose()
            {
                if (Interlocked.Exchange(ref closed, 1) == 0)
                {
                    client.Close();
                    ready.Release();
                }
            }
        }
        readonly ConcurrentQueue<(Peer peer, byte[] bytes)> events = new();
        readonly ConcurrentDictionary<Peer, bool> peers = new();
        int buffered;
        TcpListener listener;
        volatile bool stopped;
        public volatile string error;
        public void Listen(int port)
        {
            listener = new TcpListener(IPAddress.Any, port);
            listener.Start(16);
            _ = Task.Run(async () =>
            {
                try
                {
                    while (!stopped)
                    {
                        var client = await listener.AcceptTcpClientAsync();
                        if (stopped || peers.Count >= 16)
                        {
                            client.Close();
                            continue;
                        }
                        var p = new Peer(client);
                        peers.TryAdd(p, true);
                        _ = p.Run(this, true);
                    }
                }
                catch (Exception e) { if (!stopped) error = e.Message; }
            });
        }
        public void Join(string address, int port, string hello)
        {
            _ = Task.Run(async () =>
            {
                using var client = new TcpClient();
                try
                {
                    var connect = client.ConnectAsync(address, port);
                    if (await Task.WhenAny(connect, Task.Delay(7000)) != connect)
                        throw new TimeoutException("Время подключения истекло");
                    await connect;
                    if (stopped)
                        return;
                    var p = new Peer(client);
                    peers.TryAdd(p, true);
                    events.Enqueue((p, Array.Empty<byte>()));
                    p.Send(hello);
                    await p.Run(this, false);
                }
                catch (Exception e) { error = e.Message; }
            });
        }
        public void Pump(Action<Peer, byte[]> receive)
        {
            for (int i = 0; i < 32 && events.TryDequeue(out var e); i++)
            {
                Interlocked.Add(ref buffered, -(e.bytes?.Length ?? 0));
                receive(e.peer, e.bytes);
            }
        }
        public void Dispose()
        {
            stopped = true;
            listener?.Stop();
            foreach (var p in peers.Keys)
                p.Dispose();
        }
    }
}
