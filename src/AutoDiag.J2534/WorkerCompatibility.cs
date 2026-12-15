using System.Text.Json;
using AutoDiag.Core;
namespace AutoDiag.J2534;

public static class WorkerCompatibility
{
    // Status handshake checks compatibility, not authenticity or the actual vendor ABI.
    public static void Validate(string json, string expectedArchitecture, bool requireElm = false, bool requireEcuBinding = false)
    {
        if (expectedArchitecture is not ("x86" or "x64" or "arm64"))
            throw new InvalidDataException("Unbekannte Worker-Architektur.");
        if (json.Length > 16384) throw new InvalidDataException("Worker-Status zu groß.");
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object || root.EnumerateObject().Select(p => p.Name).Distinct(StringComparer.Ordinal).Count() != root.EnumerateObject().Count())
                throw new InvalidDataException("Mehrdeutiger Worker-Status.");
            if (requireElm && (!root.TryGetProperty("elm327",out var elm) || elm.ValueKind != JsonValueKind.True))
                throw new InvalidDataException("Dieser Worker unterstützt ELM327 noch nicht. Bitte das aktuelle Windows-Paket verwenden.");
            if (requireEcuBinding && (!root.TryGetProperty("pinnedEcu",out var pinned) || pinned.ValueKind != JsonValueKind.True))
                throw new InvalidDataException("Worker ohne DLL-Bindung für Fahrzeugabfragen. Aktuelles Windows-Paket verwenden.");
            if (root.GetProperty("version").GetString() != AppVersion.Value ||
                !string.Equals(root.GetProperty("architecture").GetString(), expectedArchitecture, StringComparison.OrdinalIgnoreCase) ||
                root.GetProperty("nativeMessageSize").GetInt32() != 4152 ||
                root.GetProperty("mode").GetString() != "read-only-development")
                throw new InvalidDataException("Worker-Version, Architektur, Nachrichtenlayout oder Betriebsmodus passt nicht. Worker neu veröffentlichen.");
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException or OverflowException)
        {
            throw new InvalidDataException("Ungültiger Worker-Status.", ex);
        }
    }
    public static async Task CheckAsync(string path, string architecture,CancellationToken cancel=default, bool requireElm = false, bool requireEcuBinding = false)
    {
        var result = await ProbeWorker.RunAsync(path, ["status"], TimeSpan.FromSeconds(10),cancel);
        if (result.ExitCode != 0) throw new IOException("Worker-Statusabfrage fehlgeschlagen: " + result.Error);
        Validate(result.Output, architecture, requireElm, requireEcuBinding);
    }
}
