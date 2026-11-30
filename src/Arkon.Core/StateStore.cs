using System;
using System.IO;
using System.Text;
using System.Text.Json;

namespace Arkon.Core
{
    /// <summary>
    /// Reads and writes <see cref="ArkonState"/> as JSON. Writes go to a temporary file first and
    /// then replace the real one, so a crash mid-write never leaves a half-written file.
    /// A corrupt file is set aside (never deleted) and Arkon starts with everything visible.
    /// </summary>
    public sealed class StateStore
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        };

        public StateStore(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentException("Caminho vazio.", nameof(filePath));
            FilePath = Path.GetFullPath(filePath);
        }

        public string FilePath { get; }

        public ArkonState Load()
        {
            if (!File.Exists(FilePath)) return new ArkonState();

            string json;
            try
            {
                json = File.ReadAllText(FilePath, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                ArkonLog.Error($"Não foi possível ler {FilePath}. Arkon inicia com tudo visível.", ex);
                return new ArkonState();
            }

            try
            {
                var state = JsonSerializer.Deserialize<ArkonState>(json, Options);
                if (state is null) throw new JsonException("Arquivo vazio.");
                return state.Normalize();
            }
            catch (Exception ex) when (ex is JsonException || ex is NotSupportedException)
            {
                var backup = SetAsideCorruptFile();
                ArkonLog.Error($"Configuração inválida em {FilePath}; cópia guardada em {backup ?? "(falhou)"}. Arkon inicia com tudo visível.", ex);
                return new ArkonState();
            }
        }

        /// <summary>Saves the state. Throws if the file cannot be written.</summary>
        public void Save(ArkonState state)
        {
            if (state is null) throw new ArgumentNullException(nameof(state));
            var directory = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

            var json = JsonSerializer.Serialize(state, Options);
            var temp = FilePath + ".tmp";
            File.WriteAllText(temp, json, new UTF8Encoding(false));
            File.Move(temp, FilePath, overwrite: true);
        }

        private string? SetAsideCorruptFile()
        {
            try
            {
                var backup = FilePath + ".corrompido-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json";
                File.Copy(FilePath, backup, overwrite: true);
                return backup;
            }
            catch (Exception ex)
            {
                ArkonLog.Error("Não foi possível guardar a cópia do arquivo inválido.", ex);
                return null;
            }
        }
    }
}
