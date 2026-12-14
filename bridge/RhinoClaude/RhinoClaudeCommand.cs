using Rhino;
using Rhino.Commands;

namespace RhinoClaude
{
    /// <summary>Comando "RhinoClaude": dice si Claude puede conectarse y reinicia la conexión.</summary>
    public class RhinoClaudeCommand : Command
    {
        public override string EnglishName => "RhinoClaude";

        protected override Result RunCommand(RhinoDoc doc, RunMode mode)
        {
            var plugin = RhinoClaudePlugIn.Instance;
            return plugin.StartServer() ? Result.Success : Result.Failure;
        }
    }
}
