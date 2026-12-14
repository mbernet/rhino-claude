using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace RhinoClaude.Core
{
    public static class TokenFile
    {
        /// <summary>Token aleatorio de 64 caracteres hexadecimales.</summary>
        public static string NewToken()
        {
            var bytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            var sb = new StringBuilder(64);
            foreach (var b in bytes) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }

        /// <summary>Guarda el token (creando la carpeta). Escribirlo solo cuando el servidor ya escucha.</summary>
        public static void Write(string path, string token)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, token);
        }

        /// <summary>Genera un token nuevo, lo guarda y lo devuelve.</summary>
        public static string Create(string path)
        {
            var token = NewToken();
            Write(path, token);
            return token;
        }
    }
}
