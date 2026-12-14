using System;
using System.Collections.Generic;

namespace RhinoClaude.Core
{
    /// <summary>Lectura de parámetros con valor por defecto; tipos erróneos → bad_request.</summary>
    public static class Params
    {
        public static string String(Dictionary<string, object> p, string key, string fallback)
        {
            if (!p.TryGetValue(key, out var v) || v == null) return fallback;
            return v as string ?? throw Bad(key, "texto");
        }

        public static string RequiredString(Dictionary<string, object> p, string key)
        {
            var v = String(p, key, null);
            if (string.IsNullOrWhiteSpace(v)) throw new BridgeException("bad_request", "Falta " + key);
            return v;
        }

        public static int Int(Dictionary<string, object> p, string key, int fallback)
        {
            if (!p.TryGetValue(key, out var v) || v == null) return fallback;
            if (v is long l && l >= int.MinValue && l <= int.MaxValue) return (int)l;
            if (v is double d && Math.Abs(d % 1) < 1e-9) return (int)d;
            throw Bad(key, "entero");
        }

        public static double Double(Dictionary<string, object> p, string key, double fallback)
        {
            if (!p.TryGetValue(key, out var v) || v == null) return fallback;
            if (v is long l) return l;
            if (v is double d) return d;
            throw Bad(key, "número");
        }

        public static bool Bool(Dictionary<string, object> p, string key, bool fallback)
        {
            if (!p.TryGetValue(key, out var v) || v == null) return fallback;
            return v is bool b ? b : throw Bad(key, "true/false");
        }

        static BridgeException Bad(string key, string expected) =>
            new BridgeException("bad_request", key + " debe ser " + expected);
    }
}
