using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using RhinoClaude.Core;

public class BridgeServerTests : IDisposable
{
    readonly BridgeServer _server;
    readonly CountingInvoker _invoker = new CountingInvoker();

    public BridgeServerTests()
    {
        var d = new Dispatcher("tok");
        d.Register("echo", p => p["v"]);
        _server = new BridgeServer(d, _invoker, 0);
        _server.Start();
    }

    public void Dispose() => _server.Stop();

    sealed class CountingInvoker : IUiInvoker
    {
        public int Calls;
        public T Invoke<T>(Func<T> work) { Interlocked.Increment(ref Calls); return work(); }
    }

    static (StreamReader, StreamWriter, TcpClient) Connect(int port)
    {
        var c = new TcpClient("127.0.0.1", port);
        var s = c.GetStream();
        return (new StreamReader(s, new UTF8Encoding(false)), new StreamWriter(s, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" }, c);
    }

    static object Ask(StreamReader r, StreamWriter w, int id, string v)
    {
        w.WriteLine("{\"id\":" + id + ",\"token\":\"tok\",\"method\":\"echo\",\"params\":{\"v\":\"" + v + "\"}}");
        var reply = (Dictionary<string, object>)Json.Parse(r.ReadLine());
        Assert.Equal((long)id, reply["id"]);
        return reply["result"];
    }

    [Fact]
    public void Answers_several_requests_on_one_connection_through_the_ui_invoker()
    {
        var (r, w, c) = Connect(_server.Port);
        using (c)
        {
            Assert.Equal("uno", Ask(r, w, 1, "uno"));
            Assert.Equal("dós", Ask(r, w, 2, "dós"));
        }
        Assert.Equal(2, _invoker.Calls);
    }

    [Fact]
    public void Listens_only_on_loopback()
    {
        Assert.Equal(System.Net.IPAddress.Loopback, _server.Address);
    }

    [Fact]
    public void Serves_two_connections_at_the_same_time()
    {
        var (r1, w1, c1) = Connect(_server.Port);
        var (r2, w2, c2) = Connect(_server.Port);
        using (c1) using (c2)
        {
            Assert.Equal("a", Ask(r1, w1, 1, "a"));
            Assert.Equal("b", Ask(r2, w2, 1, "b"));
            Assert.Equal("c", Ask(r1, w1, 2, "c"));
        }
    }

    [Fact]
    public void After_stop_nobody_can_connect()
    {
        var port = _server.Port;
        _server.Stop();
        Assert.ThrowsAny<SocketException>(() => new TcpClient("127.0.0.1", port));
    }
}
