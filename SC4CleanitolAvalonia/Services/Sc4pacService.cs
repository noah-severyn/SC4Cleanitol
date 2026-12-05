using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using SC4CleanitolAvalonia.Services;

internal sealed class Sc4pacService: ISc4pacService {
    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    /// <summary>
    /// Adds packages to the <c>explicit</c> array of the sc4pac config. The original is replaced atomically and kept as a timestamped backup.
    /// </summary>
    /// <returns>The backup path, or <see langword="null"/> if every package was already present and nothing was written.</returns>
    public async Task<string?> AddPackagesToConfigAsync(string path, IEnumerable<string> packages) {
        var root = ParseConfig(await File.ReadAllTextAsync(path));
        if (!root.ContainsKey("explicit")) {
            root["explicit"] = new JsonArray();
        }
        var explicitPkgs = root["explicit"] as JsonArray ?? throw new InvalidDataException("Expected an 'explicit' array in the sc4pac config.");

        var existingPkgs = explicitPkgs.Select(p => p?.GetValue<string>()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        bool changed = false;
        foreach (var id in packages.Distinct(StringComparer.OrdinalIgnoreCase)) {
            if (!existingPkgs.Contains(id)) {
                explicitPkgs.Add(id);
                changed = true;
            }
        }
        if (!changed) {
            return null;
        }

        return await ReplaceWithBackupAsync(path, root.ToJsonString(WriteOptions));
    }

    /// <summary>
    /// Restores a backup over the current config. The current config is itself backed up first, and the chosen backup is left in place.
    /// </summary>
    /// <returns>The backup path of the config that was replaced.</returns>
    public async Task<string> RestoreConfigAsync(string path, string backupPath) {
        string json = await File.ReadAllTextAsync(backupPath);
        ParseConfig(json); // validate before touching the current config
        return await ReplaceWithBackupAsync(path, json);
    }

    private static JsonObject ParseConfig(string json) {
        try {
            return JsonNode.Parse(json) as JsonObject ?? throw new InvalidDataException("Invalid sc4pac config.");
        } catch (JsonException ex) {
            throw new InvalidDataException("Invalid sc4pac config: " + ex.Message, ex);
        }
    }

    // The temp file is in the same folder so File.Replace stays on one volume. If anything throws before Replace, the original is untouched.
    private static async Task<string> ReplaceWithBackupAsync(string path, string contents) {
        string tempPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        string backupPath = path + "." + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".bak";
        try {
            await File.WriteAllTextAsync(tempPath, contents);
            File.Replace(tempPath, path, backupPath);
            return backupPath;
        } finally {
            if (File.Exists(tempPath)) {
                File.Delete(tempPath);
            }
        }
    }


    public async Task CloseApplication() {
        try {
            // The GUI spawns cmd.exe -> java.exe (the sc4pac server). Kill the whole tree. Killing the main exe usually also closes the others.
            foreach (var process in System.Diagnostics.Process.GetProcessesByName("sc4pac-gui")) {
                using (process) {
                    process.Kill(entireProcessTree: true);
                    await process.WaitForExitAsync();
                }
            }
        }
        catch (Exception ex) {
            throw new InvalidOperationException("Failed to close sc4pac application.", ex);
        }
    }
}
