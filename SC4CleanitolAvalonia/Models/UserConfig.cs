using System;
using System.Collections.Generic;

namespace SC4CleanitolAvalonia.Models;

public class UserConfig {
    public string UserPluginsPath { get; set; } = string.Empty;
    public string SystemPluginsPath { get; set; } = string.Empty;
    public string BackupPath { get; set; } = string.Empty;
    public DateTime LastScanned { get; set; }
    public string? PluginsChecksum { get; set; } = string.Empty;
    public List<string> AdditionalFolders { get; set; } = [];

    public bool CheckForCatalogUpdates { get; set; }
    public DateTime CatalogLastChecked { get; set; }

    public bool ShowApplicationHelp { get; set; } = true;
}