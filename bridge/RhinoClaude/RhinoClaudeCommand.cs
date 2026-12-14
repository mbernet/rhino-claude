using Rhino;
using Rhino.Commands;

namespace RhinoClaude
{
    /// <summary>
    /// Comando "RhinoClaude": reinicia la conexión con Claude y lo dice en una ventana
    /// (el mensaje de la línea de comandos se pierde enseguida).
    /// </summary>
    public class RhinoClaudeCommand : Command
    {
        public override string EnglishName => "RhinoClaude";

        protected override Result RunCommand(RhinoDoc doc, RunMode mode)
        {
            var plugin = RhinoClaudePlugIn.Instance;
            var ok = plugin.StartServer();
            if (mode == RunMode.Interactive)
            {
                var message = ok
                    ? "Todo bien: Claude ya puede trabajar con Rhino."
                    : "Claude no puede conectarse con Rhino.\n\n" + plugin.LastError +
                      "\n\n¿Hay otro Rhino abierto? Ciérralo y vuelve a escribir RhinoClaude.";
                Rhino.UI.Dialogs.ShowMessage(message, "RhinoClaude");
            }
            return ok ? Result.Success : Result.Failure;
        }
    }
}
