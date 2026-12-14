using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace RhinoClaude.Core
{
    /// <summary>Ejecuta trabajo en el hilo de la interfaz de Rhino y espera el resultado.</summary>
    public interface IUiInvoker
    {
        T Invoke<T>(Func<T> work);
    }

    /// <summary>
    /// Servidor TCP en 127.0.0.1: lee una petición JSON por línea y responde con otra.
    /// Cada petición se despacha a través de <see cref="IUiInvoker"/>.
    /// </summary>
    public class BridgeServer
    {
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        readonly Dispatcher _dispatcher;
        readonly IUiInvoker _invoker;
        readonly int _requestedPort;
        readonly List<TcpClient> _clients = new List<TcpClient>();
        TcpListener _listener;
        volatile bool _running;

        public BridgeServer(Dispatcher dispatcher, IUiInvoker invoker, int port)
        {
            _dispatcher = dispatcher;
            _invoker = invoker;
            _requestedPort = port;
        }

        /// <summary>Puerto real (útil cuando se pide el 0).</summary>
        public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

        public IPAddress Address => ((IPEndPoint)_listener.LocalEndpoint).Address;

        public void Start()
        {
            _listener = new TcpListener(IPAddress.Loopback, _requestedPort);
            _listener.Start();
            _running = true;
            new Thread(AcceptLoop) { IsBackground = true, Name = "RhinoClaude accept" }.Start();
        }

        public void Stop()
        {
            _running = false;
            try { _listener?.Stop(); } catch (SocketException) { }
            lock (_clients)
            {
                foreach (var c in _clients) c.Close();
                _clients.Clear();
            }
        }

        void AcceptLoop()
        {
            while (_running)
            {
                TcpClient client;
                try { client = _listener.AcceptTcpClient(); }
                catch (SocketException) { return; }
                catch (ObjectDisposedException) { return; }
                lock (_clients) _clients.Add(client);
                new Thread(() => Serve(client)) { IsBackground = true, Name = "RhinoClaude client" }.Start();
            }
        }

        void Serve(TcpClient client)
        {
            try
            {
                using (client)
                using (var stream = client.GetStream())
                using (var reader = new StreamReader(stream, Utf8))
                using (var writer = new StreamWriter(stream, Utf8) { AutoFlush = true, NewLine = "\n" })
                {
                    string line;
                    while (_running && (line = reader.ReadLine()) != null)
                    {
                        if (line.Trim().Length == 0) continue;
                        var request = line;
                        writer.WriteLine(_invoker.Invoke(() => _dispatcher.Handle(request)));
                    }
                }
            }
            catch (IOException) { }
            catch (ObjectDisposedException) { }
            finally
            {
                lock (_clients) _clients.Remove(client);
            }
        }
    }
}
