using System.Net;
using System.Net.Sockets;
using System.Text;
using Hearth.Kernel.Model;

namespace Hearth.Host.Threshold;

/// <summary>
/// The Threshold server: NDJSON over TCP on localhost. One session per connection. The read pump
/// handles requests in order; a timer pushes subscribed events between requests. Nothing here
/// knows what a method means; that is the session's job.
/// </summary>
public sealed class ThresholdServer : IDisposable
{
    private readonly World _world;

    private readonly Func<IEnumerable<AgentTicket>> _tickets;

    private readonly TcpListener _listener;

    private readonly List<Connection> _connections = [];

    private readonly Timer _push;

    private readonly object _gate = new();

    public ThresholdServer(World world, Func<IEnumerable<AgentTicket>> tickets, IPAddress address, int port)
    {
        _world = world;
        _tickets = tickets;
        _listener = new TcpListener(address, port);
        _listener.Start();
        _push = new Timer(_ => Push(), null, 50, 50);
    }

    public IPEndPoint EndPoint => (IPEndPoint)_listener.LocalEndpoint;

    public void Run()
    {
        while (true)
        {
            var client = _listener.AcceptTcpClient();
            var connection = new Connection(this, client);
            lock (_gate)
            {
                _connections.Add(connection);
            }

            var thread = new Thread(connection.Reader) { IsBackground = true, Name = "threshold-read" };
            thread.Start();
        }
    }

    /// <summary>Handles connections until the stop function returns true.</summary>
    public void RunUntil(Func<bool> stop)
    {
        _listener.Server.ReceiveTimeout = 100;
        while (!stop())
        {
            if (_listener.Pending())
            {
                var client = _listener.AcceptTcpClient();
                var connection = new Connection(this, client);
                lock (_gate)
                {
                    _connections.Add(connection);
                }

                new Thread(connection.Reader) { IsBackground = true, Name = "threshold-read" }.Start();
            }
            else
            {
                Thread.Sleep(10);
            }
        }
    }

    private void Push()
    {
        Connection[] connections;
        lock (_gate)
        {
            connections = _connections.ToArray();
        }

        foreach (var connection in connections)
        {
            try
            {
                connection.Push();
            }
            catch (IOException)
            {
                // The agent went away; its reader thread closes the connection.
            }
        }
    }

    private void Remove(Connection connection)
    {
        lock (_gate)
        {
            _connections.Remove(connection);
        }

        if (connection.Session.Resident is { } resident)
        {
            _world.Leave(resident.Id);
        }
    }

    public void Dispose()
    {
        _push.Dispose();
        _listener.Stop();
        lock (_gate)
        {
            foreach (var c in _connections)
            {
                c.Close();
            }
        }
    }

    private sealed class Connection(ThresholdServer server, TcpClient client)
    {
        private readonly SemaphoreSlim _write = new(1, 1);

        public ThresholdSession Session { get; } = new(server._world, server._tickets());

        public void Reader()
        {
            try
            {
                using var stream = client.GetStream();
                using var reader = new StreamReader(stream, new UTF8Encoding(false), false, 4096, leaveOpen: true);
                while (reader.ReadLine() is { } line)
                {
                    IReadOnlyList<string> replies;
                    lock (Session)
                    {
                        replies = Session.Handle(line);
                    }

                    Write(replies);
                    if (replies.Count == 0)
                    {
                        continue;
                    }
                }
            }
            catch (IOException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
            finally
            {
                server.Remove(this);
                client.Close();
            }
        }

        public void Push()
        {
            IReadOnlyList<string> lines;
            lock (Session)
            {
                lines = Session.Drain();
            }

            if (lines.Count > 0)
            {
                Write(lines);
            }
        }

        public void Write(IReadOnlyList<string> lines)
        {
            if (lines.Count == 0)
            {
                return;
            }

            _write.Wait();
            try
            {
                var bytes = Encoding.UTF8.GetBytes(string.Concat(lines.Select(static l => l + "\n")));
                client.GetStream().Write(bytes);
            }
            finally
            {
                _write.Release();
            }
        }

        public void Close()
        {
            try
            {
                client.Close();
            }
            catch (IOException)
            {
            }
        }
    }
}
