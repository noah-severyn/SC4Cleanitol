using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;
using Avalonia.Controls.Notifications;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MsBox.Avalonia.Enums;
using SC4CleanitolAvalonia.Models;
using SC4CleanitolAvalonia.Services;
using SC4CleanitolEngine;
using Strings = SC4CleanitolAvalonia.Translations.Resources;

namespace SC4CleanitolAvalonia.ViewModels;

internal partial class MainViewModel(ICleanitolService cleanitolService, IPickerService pickerService, IDialogService dialogService, IConfigService configService, UserConfig config, IChecksumService checksumService, ICatalogService catalogService) : ObservableObject {

    /// <summary>
    /// Parameterless constructor used only by the XAML previewer (<c>Design.DataContext</c>). Not used at runtime.
    /// </summary>
    public MainViewModel() : this(null!, null!, null!, null!, new UserConfig(), null!, null!) {
        LastScanned = "Last scan: " + DateTime.Now.ToString();

        foreach (var result in DesignData.ScriptResults) {
            Results.Add(result);
        }
    }



    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(config.UserPluginsPath))]
    public partial string UserPluginsPath { get; set; } = config.UserPluginsPath;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(config.SystemPluginsPath))]
    public partial string SystemPluginsPath { get; set; } = config.SystemPluginsPath;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(config.BackupPath))]
    public partial string BackupPath { get; set; } = config.BackupPath;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(config.CheckForCatalogUpdates))]
    public partial bool CheckForCatalogUpdates { get; set; } = config.CheckForCatalogUpdates;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(config.ShowApplicationHelp))]
    public partial bool ShowApplicationHelp { get; set; } = config.ShowApplicationHelp;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(config.PluginsChecksum))]
    public partial string? PluginsChecksum { get; set; } = config.PluginsChecksum;

    [ObservableProperty]
    public partial string AdditionalFoldersText { get; set; } = string.Join(Environment.NewLine, config.AdditionalFolders);
    partial void OnAdditionalFoldersTextChanged(string value) {
        config.AdditionalFolders = value
            .Split(new[] { Environment.NewLine, "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries)
            .Select(f => f.Trim())
            .Where(f => !string.IsNullOrWhiteSpace(f))
            .ToList();
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ScanProgress))]
    public partial int FilesTotal { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ScanProgress))]
    public partial int FilesProcessed { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(config.LastScanned))]
    public partial string LastScanned { get; set; } = Strings.LastScanned + " " + DateTime.Now.ToString();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsConfigurationSelected))]
    [NotifyPropertyChangedFor(nameof(IsCleanitolSelected))]
    [NotifyPropertyChangedFor(nameof(IsDuplicatesSelected))]
    [NotifyPropertyChangedFor(nameof(IsMigrationSelected))]
    [NotifyPropertyChangedFor(nameof(IsCleanupSelected))]
    [NotifyPropertyChangedFor(nameof(IsAboutSelected))]
    public partial int SelectedSectionIndex { get; set; }

    public bool IsConfigurationSelected => SelectedSectionIndex == 0;
    public bool IsCleanitolSelected => SelectedSectionIndex == 1;
    public bool IsDuplicatesSelected => SelectedSectionIndex == 2;
    public bool IsMigrationSelected => SelectedSectionIndex == 3;
    public bool IsCleanupSelected => SelectedSectionIndex == 4;
    public bool IsAboutSelected => SelectedSectionIndex == 5;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CleanitolScriptHeader))]
    public partial string? CleanitolScriptPath { get; set; }

    public string CleanitolScriptHeader {
        get {
            return Strings.CleanitolHeader + ": " + (Path.GetFileName(CleanitolScriptPath) ?? Strings.NoneSelected);
        }
    }


    [ObservableProperty]
    public partial ObservableCollection<ScriptResult> CleanitolResults { get; set; } = [];

    [ObservableProperty]
    public partial ObservableCollection<ScriptResult> Results { get; set; } = [];

    [ObservableProperty]
    public partial ObservableCollection<ScriptResult> MigrationResults { get; set; } = [];

    public string ScanProgress {
        get {
            if (FilesTotal == 0) {
                return string.Empty;
            } else if (FilesProcessed == FilesTotal) {
                return string.Format(Strings.ScanCompleted, FilesProcessed, FilesTotal);
            } else {
                return string.Format(Strings.ScanProgress, FilesProcessed, FilesTotal);
            }
        }
    }

    public string ChangesDetected {
        get {
            return PluginsChecksum != config.PluginsChecksum ? Strings.ChecksumWithChanges : Strings.ChecksumNoChanges;
        }
    }

    public int TgisProcessed { get; private set; }

    public ScanResult? ScanResults { get; private set; }

    //public List<RunResult>? CleanitolResults { get; private set; }

    //public List<RunResult>? RunResults { get; private set; }

    public int CleanitolResultsCount => CleanitolResults.Sum(r => r.Findings.Count);

    public int FilesToRemoveCount => Results.Sum(r => r.FilesToRemoveCount);

    /// <summary>
    /// Checks for a newer Catalog database (if enabled) and offers to download it. <see cref="UserConfig.CatalogLastChecked"/> stores the update date of the catalog last downloaded.
    /// </summary>
    public async Task CheckForCatalogUpdateAsync() {
        if (!CheckForCatalogUpdates) {
            return;
        }

        try {
            DateTime latest = await catalogService.GetLastUpdateAsync();
            bool missing = !File.Exists(CatalogService.DatabasePath);
            if (!missing && latest <= config.CatalogLastChecked) {
                return;
            }

            var shouldDownload = await dialogService.ShowDbUpdateDialogAsync(missing, config.CatalogLastChecked, latest);
            if (shouldDownload) {
                await catalogService.DownloadAsync();
                config.CatalogLastChecked = DateTime.Now;
                await configService.SaveAsync(config);
                dialogService.ShowNotification(Strings.DatabaseDownloadSuccessTitle, Strings.DatabaseDownloadSuccessMessage, NotificationType.Success);
            }
        } catch (Exception ex) {
            dialogService.ShowNotification(Strings.DatabaseDownloadFailedTitle, $"{Strings.DatabaseDownloadFailedMessage} {ex.Message}", NotificationType.Error);
        }
    }

    /// <summary>
    /// Opens a folder picker and set <see cref="UserPluginsPath"/>
    /// </summary>
    [RelayCommand]
    private async Task ChooseUserPluginsFolder() {
        var opts = new FolderPickerOpenOptions {
            Title = Strings.SelectUserPluginsLocation,
            SuggestedStartLocation = await pickerService.GetFolderAsync(UserPluginsPath),
            AllowMultiple = false
        };
        var folder = await pickerService.PickFolderAsync(opts);
        if (folder != null) {
            UserPluginsPath = folder.Path.LocalPath;
        }
    }

    /// <summary>
    /// Opens a folder picker and set <see cref="SystemPluginsPath"/>
    /// </summary>
    [RelayCommand]
    private async Task ChooseSystemPluginsFolder() {
        var opts = new FolderPickerOpenOptions {
            Title = Strings.SelectSystemPluginsLocation,
            SuggestedStartLocation = await pickerService.GetFolderAsync(SystemPluginsPath),
            AllowMultiple = false
        };
        var folder = await pickerService.PickFolderAsync(opts);
        if (folder != null) {
            SystemPluginsPath = folder.Path.LocalPath;
        }
    }

    /// <summary>
    /// Opens a folder picker and set <see cref="BackupPath"/>
    /// </summary>
    [RelayCommand]
    private async Task ChooseBackupFolder() {
        
        var opts = new FolderPickerOpenOptions {
            Title = Strings.SelectBackupFolderLocation,
            SuggestedStartLocation = await pickerService.GetFolderAsync(BackupPath),
            AllowMultiple = false
        };
        var folder = await pickerService.PickFolderAsync(opts);
        if (folder != null) {
            BackupPath = folder.Path.LocalPath;
        }
    }

    /// <summary>
    /// Opens <see cref="BackupPath"/> in the default folder explorer. Does nothing if the folder does not exist.
    /// </summary>
    [RelayCommand]
    private void OpenBackupFolder() {
        if (Directory.Exists(BackupPath)) {
            OpenUrl(BackupPath);
        }
    }

    /// <summary>
    /// Scans the configured plugin folders to a) find manually installed plugins duplicated with installed sc4pac packages, b) find manually installed plugins that can be removed in favor of an sc4pac package ("migrated").
    /// </summary>
    /// <remarks>Prompts to create missing folders and creates them if confirmed.</remarks>
    [RelayCommand]
    private async Task ScanPlugins() {
        var invalidFolders = ValidateFolderPaths();
        if (invalidFolders.Count > 0) {
            var message = Strings.InvalidFolderMessage + "\n\n" + string.Join("\n", invalidFolders);
            var result = await dialogService.ShowMessageBoxAsync(Strings.InvalidFolderTitle, message, Icon.Error);
            if (result == ButtonResult.Yes) {
                foreach (var folder in invalidFolders) {
                    Directory.CreateDirectory(folder);
                }
            }
        }

        await configService.SaveAsync(config);

        LastScanned = Strings.LastScanned + " " + DateTime.Now.ToString();


        var foldersToScan = new List<string> { config.UserPluginsPath, config.SystemPluginsPath };
        foldersToScan.AddRange(config.AdditionalFolders);

        cleanitolService.Configure(foldersToScan, BackupPath);
        var progress = new Progress<CleanitolProgress>(p => {
            FilesProcessed = p.FilesProcessed;
            FilesTotal = p.FilesTotal;
            TgisProcessed = p.TgisProcessed;
        });

        ScanResults = await cleanitolService.ScanAsync(progress);

        await FindSc4pacDuplicates(foldersToScan);

        //Separately keep track of the packag list to add to sc4pac explicit packages. Otherwise the items in MigrationResults are removed as the old files are removed.
        await FindFilesToMigrate();
    }

    /// <summary>
    /// Validate whether folder paths set in the <see cref="UserConfig"/> exist.
    /// </summary>
    /// <returns>A list of paths to folders that do not exist.</returns>
    private List<string> ValidateFolderPaths() {
        List<string> invalidFolders = [];
        if (!Directory.Exists(config.UserPluginsPath)) {
            invalidFolders.Add(config.UserPluginsPath);
        }
        if (!Directory.Exists(config.SystemPluginsPath)) {
            invalidFolders.Add(config.SystemPluginsPath);
        }
        if (!Directory.Exists(config.BackupPath)) {
            invalidFolders.Add(config.BackupPath);
        }
        foreach (var folder in config.AdditionalFolders) {
            if (!Directory.Exists(folder)) {
                invalidFolders.Add(folder);
            }

        }
        return invalidFolders;
    }



    /// <summary>
    /// Opens a file picker and sets <see cref="CleanitolScriptPath"/>.
    /// </summary>
    [RelayCommand]
    private async Task ChooseCleanitolScriptPath() {
        var opts = new FilePickerOpenOptions {
            Title = Strings.SelectCleanitolScript,
            //SuggestedStartLocation = await pickerService.GetFolderAsync(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)),
            AllowMultiple = false,
            FileTypeFilter = [
                new FilePickerFileType("Cleanitol Scripts") {
                    Patterns = ["*.txt"]
                }
            ]
        };
        var file = await pickerService.PickFileAsync(opts);
        if (file != null) {
            CleanitolScriptPath = file.Path.LocalPath;
        }
    }

    /// <summary>
    /// Runs the Cleanitol script and stores the results to <see cref="CleanitolResults"/>.
    /// </summary>
    [RelayCommand]
    private async Task RunCleanitolScript() {
        if (CleanitolScriptPath is null) {
            return;
        }
        if (ScanResults is null) {
            await ScanPlugins();
        }
        CleanitolResults?.Clear();
        OnPropertyChanged(nameof(CleanitolResultsCount));
        var results = await cleanitolService.RunAsync(CleanitolScriptPath);
        CleanitolResults?.Add(new ScriptResult(results.ScriptName, results.Findings));
        OnPropertyChanged(nameof(CleanitolResultsCount));
    }



    /// <summary>
    /// Find files that are duplicated with an installed sc4pac package.
    /// </summary>
    /// <param name="foldersToScan">List of folders to scan for sc4pac packages.</param>
    /// <remarks>The Cleanitol Engine can execute a collection of rules as if they were a script, so treat the set of files in an sc4pac package folder as a distinct Cleanitol script.</remarks>
    private async Task FindSc4pacDuplicates(List<string> foldersToScan) {
        Results.Clear();
        OnPropertyChanged(nameof(FilesToRemoveCount));

        //We first want to know what sc4pac packages are already installed to find any duplicates. Treat each package folder as a cleanitol script with its contents as the rules.
        var pkgFolders = new HashSet<string>();
        foreach (var folder in foldersToScan) {
            foreach (var dir in Directory.EnumerateDirectories(folder, "*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true })) {
                if (dir.EndsWith(".sc4pac")) {
                    pkgFolders.Add(dir);
                }
            }
        }
        foreach (var folder in pkgFolders) {
            var filesToFind = ScanResults?.ScannedFiles.Where(k => k.Key.StartsWith(folder)).Select(k => k.Value);
            if (filesToFind == null || !filesToFind.Any()) {
                continue;
            }
            var pkg = ExtractPackageIdFromFolder(folder);
            var result = await cleanitolService.RunAsync(pkg, filesToFind);

            //Exclude all packages that have a finding with a file size of 0 bytes; these are symlinked DLLs installed by sc4pac, and are the only items installed by sc4pac outside of the standard folders
            bool hasSymlinkedDll = result.Findings.Any(f => f.MatchingFile is not null && new FileInfo(f.MatchingFile).Length == 0);
            if (!hasSymlinkedDll) {
                Results.Add(new ScriptResult(pkg, result.Findings));
                OnPropertyChanged(nameof(FilesToRemoveCount));
            }
        }
    }

    /// <summary>
    /// Extract the sc4pac package identifier from a file path.
    /// </summary>
    /// <param name="path">File path to parse</param>
    /// <returns>A string representing an sc4pac package identifier in the format <c>group:name</c>.</returns>
    private static string ExtractPackageIdFromFolder(string path) {
        //Example paths are:
        //"C:\Users\Administrator\Documents\SimCity 4\Plugins\060-config\config.sc4-edition.Windows-digital.1.sc4pac"
        //"C:\Users\Administrator\Documents\SimCity 4\Plugins\300-commercial\b62.safeway-60s-retro-grocery.1.sc4pac\B62-Safeway 60's Retro\b62 safeway_sign_70s v 2.0-0x6534284a-0x50ec22ad-0xf2a67ca6.SC4Desc"
        string? pkgInfo = path.Split('\\').FirstOrDefault(f => f.Contains(".sc4pac"));
        var pkgParts = pkgInfo?.Split('.').Take(2).ToArray(); //keep only the group and name parts
        return pkgParts?[0] + ":" + pkgParts?[1];
    }



    /// <summary>
    /// Finds scanned files that are not already represented by an sc4pac package and updates <see cref="MigrationResults"/>.
    /// </summary>
    /// <remarks>Results already returned as duplicating an existing package are excluded.</remarks>
    /// <exception cref="InvalidOperationException">Thrown when <c>ScanResults</c> is <see langword="null"/>.</exception>
    /// <returns>A list of package names that can be installed.</returns>
    public async Task FindFilesToMigrate() {
        if (ScanResults is null) {
            throw new InvalidOperationException("ScanResults is null. Please run a scan first.");
        }

        MigrationResults.Clear();

        //Flag files that show up already as a duplicate to an existing sc4pac package to omit them from the migration results.
        var flaggedPaths = Results
            .SelectMany(result => result.Findings)
            .Where(finding => finding.MatchingFile is not null)
            .Select(finding => finding.MatchingFile!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var files = ScanResults.ScannedFiles
            .Where(kv => !CleanitolHelpers.IsSc4pacFile(kv.Key) && !flaggedPaths.Contains(kv.Key))
            .ToDictionary(kv => kv.Key, kv => kv.Value);

        var results = await CatalogService.QueryAsync(files);
        var pkgs = results.Where(r => r.PackageName is not null).GroupBy(r => r.PackageName!).ToList();
        foreach (var pkg in pkgs) {
            //pkg.Key = package id, pkg = its QueryResults
            var findings = new List<Finding>();
            foreach (var val in pkg) {
                findings.Add(new Finding() { Severity = FindingSeverity.Warning, RuleType = ScriptRule.Type.Removal, Script = pkg.Key, Item = val.FileName, MatchingFile = val.FilePath, Message = Strings.FoundIn + " " + val.FilePath});
            }

            MigrationResults.Add(new ScriptResult(pkg.Key, findings));
        }
    }

    /// <summary>
    /// Exports the migration results to a user specified file as a JSON modpack.
    /// </summary>
    [RelayCommand]
    private async Task ExportPackagesToJson() {
        var packages = MigrationResults.Select(g => g.ScriptName).ToList();
        if (packages.Count == 0) {
            dialogService.ShowNotification("No Packages Found", "No packages were found to export.", NotificationType.Warning);
            return;
        }

        var json = new {
            @explicit = packages,
            channels = new[] { "https://memo33.github.io/sc4pac/channel/", "https://sc4pac.simtropolis.com/", "https://sc4evermore.github.io/sc4pac-channel/channel/" }
        };

        var saveOptions = new FilePickerSaveOptions {
            Title = "Export JSON Modpack",
            SuggestedFileName = "my-plugins.json",
            DefaultExtension = ".json",
            FileTypeChoices = [
                new FilePickerFileType("JSON Files") {
                    Patterns = ["*.json"]
                }
            ],
        };
        var pickResult = await pickerService.SaveFileAsync(saveOptions);
        if (pickResult is null) {
            return;
        }
        var jsonFile = pickResult.Value.File?.TryGetLocalPath();
        if (jsonFile is null) {
            return;
        }
        var jsopts = new JsonSerializerOptions { WriteIndented = true };
        await File.WriteAllTextAsync(jsonFile, JsonSerializer.Serialize(json, jsopts));

        dialogService.ShowNotification("Export Complete", $"Exported {packages.Count} packages to {jsonFile}.", NotificationType.Success);
    }



    /// <summary>
    /// Moves files associated with removal findings to the backup location and then removes the item from <see cref="Results"/>.
    /// </summary>
    /// <param name="result">The script result containing file removal findings to process.</param>
    [RelayCommand]
    public void CleanUpFiles(ScriptResult result) {
        bool allMoved = true;
        foreach (var finding in result.Findings) {
            if (finding.RuleType == ScriptRule.Type.Removal && finding.MatchingFile is not null) {
                string? destination = GetBackupPath(finding.MatchingFile);
                if (destination is null) {
                    allMoved = false;
                    continue;
                }
                if (!File.Exists(finding.MatchingFile)) {
                    continue;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                if (File.Exists(destination)) {
                    string dir = Path.GetDirectoryName(destination)!;
                    string name = Path.GetFileNameWithoutExtension(destination);
                    string ext = Path.GetExtension(destination);
                    int i = 1;
                    while (File.Exists(destination)) {
                        destination = Path.Combine(dir, $"{name} ({i++}){ext}");
                    }
                }
                File.Move(finding.MatchingFile, destination);
            }
        }

        if (allMoved) {
            Results.Remove(result);
            OnPropertyChanged(nameof(FilesToRemoveCount));
        }
    }


    /// <summary>
    /// Maps a plugin file to the same relative location under the backup folder, or null if it is not under a plugins folder or no backup folder is set.
    /// </summary>
    private string? GetBackupPath(string file) {
        if (string.IsNullOrWhiteSpace(BackupPath)) {
            return null;
        }
        foreach (string root in new[] { UserPluginsPath, SystemPluginsPath }) {
            if (string.IsNullOrWhiteSpace(root)) {
                continue;
            }
            string relative = Path.GetRelativePath(root, file);
            if (!relative.StartsWith("..") && !Path.IsPathRooted(relative)) {
                return Path.Combine(BackupPath, relative);
            }
        }
        return null;
    }

    public partial class ScriptResult {
        [GeneratedRegex(@"^[a-z0-9-]+:[a-z0-9-]+$")]
        private static partial Regex Sc4pacPackageRegex();

        public ScriptResult(string scriptName, IEnumerable<Finding> findings) {
            ScriptName = scriptName;
            Findings = findings.ToList();
            IssueCount = findings.Count(i => i.Severity >= FindingSeverity.Warning);
            IssueCountLabel = $"({IssueCount} {Strings.Files})";
            HasFindings = IssueCount > 0;
            FilesToRemoveCount = findings.Count(f => f.Severity >= FindingSeverity.Warning && f.RuleType == ScriptRule.Type.Removal);
            IsSc4pacPackage = Sc4pacPackageRegex().IsMatch(scriptName);
            FindingDisplayItems = findings.Select(f => new FindingDisplayItem(f)).ToList();
        }

        /// <summary>
        /// Name of script run - either the Cleanitol file name or a sc4pac package.
        /// </summary>
        public string ScriptName { get; }
        /// <summary>
        /// All findings resulting from the executed script.
        /// </summary>
        public List<Finding> Findings { get; }
        /// <summary>
        /// Number of findings at warning level or higher. These indicate an action needs to be taken.
        /// </summary>
        public int IssueCount { get; }
        /// <summary>
        /// Display string for <see cref="IssueCount"/>.
        /// </summary>
        public string IssueCountLabel { get; }
        /// <summary>
        /// Results that don't have any results are not shown in the window.
        /// </summary>
        public bool HasFindings { get; }
        /// <summary>
        /// Count of files found for removal.
        /// </summary>
        public int FilesToRemoveCount { get; }
        /// <summary>
        /// Returns whether the script name is in sc4pac package format of <c>group:name</c>.
        /// </summary>
        public bool IsSc4pacPackage { get; }
        /// <summary>
        /// List of <see cref="Finding"/> containing extra properties for use in the UI.
        /// </summary>
        public List<FindingDisplayItem> FindingDisplayItems { get; }

        /// <summary>
        /// Opens the current package in sc4pac using a package URI built from the URL-encoded script name.
        /// </summary>
        [RelayCommand]
        public void OpenPackageInSc4pac() {
            //A package link looks like: sc4pac:///package?pkg=b62%3Asafeway-60s-retro-grocery
            string uri = "sc4pac:///package?pkg=" + HttpUtility.UrlEncode(ScriptName);
            try {
                OpenUrl(uri);
            }
            catch (Exception) {
                throw;
            }
        }

        /// <summary>
        /// A wrapper for a <see cref="Finding"/> containing all the properties needed for display.
        /// </summary>
        /// <param name="finding"></param>
        public partial class FindingDisplayItem(Finding finding) {
            public FindingSeverity Level { get; private set; } = finding.Severity;
            public string Icon {
                get {
                    return finding.Severity switch {
                        FindingSeverity.Output => "\ue06c",
                        FindingSeverity.Info => "\ue2ce",
                        FindingSeverity.Warning => "\uee44",
                        FindingSeverity.Error => "\ue7fc",
                        _ => "\ue31e",
                    };
                }
            }
            public IImmutableSolidColorBrush IconColor {
                get {
                    return finding.Severity switch {
                        FindingSeverity.Output => Brushes.Green,
                        FindingSeverity.Info => Brushes.SteelBlue,
                        FindingSeverity.Warning => Brushes.Tomato,
                        FindingSeverity.Error => Brushes.Crimson,
                        _ => Brushes.Black,
                    };
                }
            }
            public string Item { get; private set; } = Path.GetFileName(finding.Item);
            public string Message { get; private set; } = finding.Message;
            //public Exception Error { get; private set; } = item.Error;
            public Link? Link { get; private set; } = finding.Link;
        }
    }


    private static void OpenUrl(string url) {
        Process.Start(new ProcessStartInfo {
            FileName = url,
            UseShellExecute = true
        });
    }

}
