using System;
using System.IO;
using System.Text;

namespace Arkon.Core
{
    /// <summary>
    /// Minimal file log. Never throws: a logging failure must not break Revit.
    /// The file rolls over to "arkon.log.1" when it passes 1 MB.
    /// </summary>
    public static class ArkonLog
    {
        private const long MaxBytes = 1024 * 1024;
        private static readonly object Gate = new object();
        private static string? _filePath;

        public static string? FilePath => _filePath;

        public static void Initialize(string directory)
        {
            try
            {
                Directory.CreateDirectory(directory);
                _filePath = Path.Combine(directory, "arkon.log");
            }
            catch
            {
                _filePath = null;
            }
        }

        public static void Info(string message) => Write("INFO", message, null);

        public static void Error(string message, Exception? ex = null) => Write("ERRO", message, ex);

        private static void Write(string level, string message, Exception? ex)
        {
            var path = _filePath;
            if (path is null) return;
            try
            {
                var line = new StringBuilder()
                    .Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"))
                    .Append(' ').Append(level).Append(' ').Append(message);
                if (ex != null) line.AppendLine().Append(ex);
                line.AppendLine();

                lock (Gate)
                {
                    var info = new FileInfo(path);
                    if (info.Exists && info.Length > MaxBytes)
                    {
                        File.Move(path, path + ".1", overwrite: true);
                    }
                    File.AppendAllText(path, line.ToString(), Encoding.UTF8);
                }
            }
            catch
            {
                // Logging is best-effort.
            }
        }
    }
}
