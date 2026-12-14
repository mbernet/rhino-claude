using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace RhinoClaude.Core
{
    /// <summary>Copias de seguridad con fecha, guardando las últimas N de cada documento.</summary>
    public static class Backups
    {
        public const int Keep = 10;
        const string Stamp = "yyyyMMdd-HHmmss";

        /// <summary>
        /// Llama a <paramref name="write"/> con la ruta de la copia nueva, borra las más
        /// antiguas del mismo documento y devuelve la ruta.
        /// </summary>
        public static string Save(string dir, string documentName, DateTime now, Action<string> write)
        {
            Directory.CreateDirectory(dir);
            var baseName = SafeName(documentName);
            var path = Path.Combine(dir, baseName + "-" + now.ToString(Stamp, CultureInfo.InvariantCulture) + ".3dm");
            write(path);

            var old = Directory.GetFiles(dir, baseName + "-*.3dm")
                .Where(p => IsBackupOf(Path.GetFileName(p), baseName))
                .OrderByDescending(p => Path.GetFileName(p), StringComparer.Ordinal)
                .Skip(Keep);
            foreach (var p in old) File.Delete(p);
            return path;
        }

        static bool IsBackupOf(string fileName, string baseName)
        {
            // <base>-yyyyMMdd-HHmmss.3dm: evita que "a-b" cuente como copia de "a".
            var stamp = fileName.Substring(baseName.Length + 1, fileName.Length - baseName.Length - 1 - 4);
            return DateTime.TryParseExact(stamp, Stamp, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
        }

        static string SafeName(string documentName)
        {
            if (string.IsNullOrWhiteSpace(documentName)) return "sin-titulo";
            var name = documentName.EndsWith(".3dm", StringComparison.OrdinalIgnoreCase)
                ? documentName.Substring(0, documentName.Length - 4)
                : documentName;
            var sb = new StringBuilder();
            foreach (var c in name) sb.Append(c < 32 || "<>:\"/\\|?*".IndexOf(c) >= 0 ? '_' : c);
            return sb.ToString().Trim();
        }
    }
}
