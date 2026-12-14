// Rhino falso para la prueba de extremo a extremo en Mac: usa el Core real (token,
// despachador, servidor TCP) con respuestas inventadas en lugar de RhinoCommon.
// Uso: FakeRhino <ruta-token>   → imprime el puerto y sirve hasta que se cierre stdin.
using System;
using System.Collections.Generic;
using RhinoClaude.Core;

var token = TokenFile.Create(args[0]);
var d = new Dispatcher(token);
d.Register("ping", p => new Dictionary<string, object> { ["rhino_version"] = "fake", ["document"] = null });
d.Register("document_info", p => new Dictionary<string, object> { ["units"] = "Millimeters", ["layers"] = new object[0], ["object_count"] = 0 });
d.Register("list_objects", p => new Dictionary<string, object> { ["objects"] = new object[0], ["total"] = 0, ["truncated"] = false, ["layer"] = Params.String(p, "layer", null) });
d.Register("get_selection", p => new Dictionary<string, object> { ["objects"] = new object[0], ["total"] = 0, ["truncated"] = false });
d.Register("capture_view", p => new Dictionary<string, object>
{
    // PNG de 1×1 píxel.
    ["png_base64"] = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==",
    ["view"] = Params.String(p, "view", "Perspective"), ["width"] = 1, ["height"] = 1,
});
d.Register("run_script", p =>
{
    var code = Params.RequiredString(p, "code");
    if (code.Contains("raise")) throw new BridgeException("script_error", "Traceback: Exception");
    return new Dictionary<string, object> { ["ok"] = true, ["output"] = "ran " + code.Length };
});
d.Register("undo", p => new Dictionary<string, object> { ["undone"] = Params.Int(p, "steps", 1) });

var server = new BridgeServer(d, new DirectInvoker(), 0);
server.Start();
Console.WriteLine(server.Port);
Console.Out.Flush();
Console.In.ReadToEnd();
server.Stop();

sealed class DirectInvoker : IUiInvoker
{
    public T Invoke<T>(Func<T> work) => work();
}
