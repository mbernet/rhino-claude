using System;
using System.IO;
using Rhino;
using Rhino.PlugIns;
using RhinoClaude.Core;

namespace RhinoClaude
{
    /// <summary>
    /// Se carga al arrancar Rhino, crea el token y abre el servidor local para que
    /// Claude Desktop (a través de rhino-claude-mcp.exe) pueda trabajar con el modelo.
    /// </summary>
    public class RhinoClaudePlugIn : PlugIn
    {
        public const int DefaultPort = 8765;

        BridgeServer _server;

        public RhinoClaudePlugIn() { Instance = this; }

        public static RhinoClaudePlugIn Instance { get; private set; }

        public override PlugInLoadTime LoadTime => PlugInLoadTime.AtStartup;

        public bool IsListening => _server != null;

        public int Port { get; private set; }

        /// <summary>Motivo del último fallo al arrancar, o null.</summary>
        public string LastError { get; private set; }

        public static string TokenPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RhinoClaude", "token.txt");

        public static string BackupDir => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "RhinoClaude", "copias");

        protected override LoadReturnCode OnLoad(ref string errorMessage)
        {
            RhinoApp.Closing += (s, e) => StopServer();
            StartServer();
            return LoadReturnCode.Success;
        }

        /// <summary>Arranca (o reinicia) el servidor. Devuelve false si el puerto está ocupado.</summary>
        public bool StartServer()
        {
            StopServer();
            Port = ReadPort();
            try
            {
                var token = TokenFile.NewToken();
                var dispatcher = new Dispatcher(token);
                RhinoHandlers.RegisterAll(dispatcher, Version);
                var server = new BridgeServer(dispatcher, new RhinoUiInvoker(), Port);
                server.Start();
                // El token se escribe solo si el puerto era nuestro: un segundo Rhino abierto
                // no debe pisar el token del primero.
                TokenFile.Write(TokenPath, token);
                _server = server;
                LastError = null;
                RhinoApp.WriteLine("RhinoClaude: listo para Claude (puerto {0}).", Port);
                return true;
            }
            catch (Exception e)
            {
                LastError = e.Message;
                RhinoApp.WriteLine("RhinoClaude: no se ha podido arrancar ({0}). ¿Hay otro Rhino abierto?", e.Message);
                return false;
            }
        }

        public void StopServer()
        {
            _server?.Stop();
            _server = null;
        }

        static int ReadPort()
        {
            var env = Environment.GetEnvironmentVariable("RHINO_CLAUDE_PORT");
            return int.TryParse(env, out var p) && p > 0 && p < 65536 ? p : DefaultPort;
        }
    }
}
