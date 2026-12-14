using System;
using System.Collections.Generic;

namespace RhinoClaude.Core
{
    /// <summary>Error con código del protocolo (bad_request, no_document, script_error…).</summary>
    public class BridgeException : Exception
    {
        public string Code { get; }

        public BridgeException(string code, string message) : base(message) { Code = code; }
    }

    /// <summary>
    /// Convierte una línea de petición en una línea de respuesta: comprueba el token,
    /// busca el método registrado y traduce las excepciones a errores del protocolo.
    /// </summary>
    public class Dispatcher
    {
        readonly string _token;
        readonly Dictionary<string, Func<Dictionary<string, object>, object>> _handlers =
            new Dictionary<string, Func<Dictionary<string, object>, object>>();

        public Dispatcher(string token) { _token = token; }

        public void Register(string method, Func<Dictionary<string, object>, object> handler)
        {
            _handlers[method] = handler;
        }

        public string Handle(string line)
        {
            Dictionary<string, object> request;
            try
            {
                request = Json.Parse(line) as Dictionary<string, object>;
            }
            catch (FormatException e)
            {
                return Error(null, "bad_request", "JSON no válido: " + e.Message);
            }
            if (request == null) return Error(null, "bad_request", "La petición debe ser un objeto");

            request.TryGetValue("id", out var id);
            request.TryGetValue("token", out var token);
            if (!(token is string t) || !FixedTimeEquals(t, _token))
                return Error(id, "unauthorized", "Token incorrecto");

            if (!request.TryGetValue("method", out var m) || !(m is string method))
                return Error(id, "bad_request", "Falta method");
            if (!_handlers.TryGetValue(method, out var handler))
                return Error(id, "unknown_method", "Método desconocido: " + method);

            request.TryGetValue("params", out var p);
            var parameters = p as Dictionary<string, object> ?? new Dictionary<string, object>();
            try
            {
                var result = handler(parameters);
                return Json.Serialize(new Dictionary<string, object> { ["id"] = id, ["result"] = result });
            }
            catch (BridgeException e)
            {
                return Error(id, e.Code, e.Message);
            }
            catch (Exception e)
            {
                return Error(id, "internal", e.GetType().Name + ": " + e.Message);
            }
        }

        static string Error(object id, string code, string message) =>
            Json.Serialize(new Dictionary<string, object>
            {
                ["id"] = id,
                ["error"] = new Dictionary<string, object> { ["code"] = code, ["message"] = message },
            });

        static bool FixedTimeEquals(string a, string b)
        {
            if (a.Length != b.Length) return false;
            var diff = 0;
            for (var i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }
    }
}
