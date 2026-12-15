
namespace SC4CleanitolEngine {

    /// <summary>
    /// Stores metrics about the status of the current scan.
    /// </summary>
    /// <param name="FilesProcessed">Count of files processed so far.</param>
    /// <param name="FilesTotal">Count of all files in the specified plugins folder(s).</param>
    /// <param name="TgisProcessed">Count of TGIs processed so far.</param>
    public record CleanitolProgress(int FilesProcessed, int FilesTotal, int TgisProcessed) {
        public int FilesProcessed { get; internal set; } = FilesProcessed;
        public int FilesTotal { get; internal set; } = FilesTotal;
        public int TgisProcessed { get; internal set; } = TgisProcessed;
    }

    /// <summary>
    /// Summary metrics describing the outcome of the Cleanitol scan.
    /// </summary>
    public record ScanResult {
        public ScanResult(Dictionary<string, string> scannedFiles, List<KeyValuePair<string, string>> scannedTgis, List<Finding> findings) {
            ScannedFiles = scannedFiles;
            ScannedTGIs = scannedTgis;
            Findings = findings;
        }

        /// <summary>
        /// Files found from the scan. Key = file path, Value = file name.
        /// </summary>
        public IReadOnlyDictionary<string, string> ScannedFiles { get; private set; }
        /// <summary>
        /// File and TGI pairs discovered during scanning.
        /// </summary>
        public IReadOnlyList<KeyValuePair<string, string>> ScannedTGIs { get; private set; }
        /// <summary>
        /// Findings identified during the scan.
        /// </summary>
        public IReadOnlyList<Finding> Findings { get; private set; } = [];
    }

    /// <summary>
    /// Output of running a Cleanitol script, including the list of findings and files to remove.
    /// </summary>
    public record RunResult {
        public RunResult(string scriptName, List<Finding> findings, List<string>? filesToRemove = null) {
            ScriptName = scriptName;
            Findings = findings;
            FilesToRemove = filesToRemove ?? [];
        }

        /// <summary>
        /// Gets the Cleanitol script name.
        /// </summary>
        public string ScriptName { get; private set; } = string.Empty;
        /// <summary>
        /// Findings identified during the run.
        /// </summary>
        public IReadOnlyList<Finding> Findings { get; private set; } = [];
        /// <summary>
        /// Count of dependencies found during the run.
        /// </summary>
        //public int DependenciesFound { get; private set; }
        /// <summary>
        /// Count of dependencies missing during the run.
        /// </summary>
        //public int DependenciesMissing { get; private set; }
        /// <summary>
        /// Count of dependencies skipped during the run.
        /// </summary>
        //public int DependenciesSkipped { get; private set; }
        /// <summary>
        /// Files targeted for removal.
        /// </summary>
        public IReadOnlyList<string> FilesToRemove { get; private set; } = [];
    }



    /// <summary>
    /// Describes a finding or event as a result of a scan or run.
    /// </summary>
    public record Finding {
        public FindingSeverity Severity { get; internal set; }
        public ScriptRule.Type? RuleType { get; internal set; }
        public string Script { get; internal set; } = string.Empty;
        /// <summary>
        /// Rule or search item that generated this finding.
        /// </summary>
        public string Item { get; internal set; } = string.Empty;
        /// <summary>
        /// Full path of the matching file, if found.
        /// </summary>
        public string? MatchingFile { get; internal set; }
        public string Message { get; internal set; } = string.Empty;
        public Exception? Error { get; internal set; }
        public Link? Link { get; internal set; }
    }

    public record Link {
        public string Path { get; internal set; } = string.Empty;
        public string Name { get; internal set; } = string.Empty;
    }

    public enum FindingSeverity {
        /// <summary>
        /// A comment or heading always shown to the user.
        /// </summary>
        Output,
        /// <summary>
        /// Describes the evaluation if no action was taken.
        /// </summary>
        Info,
        /// <summary>
        /// Describes the evaluation of a recommended or important user action.
        /// </summary>
        Warning,
        /// <summary>
        /// Describes the evaluation of a user action that *must* be taken.
        /// </summary>
        Error,
    }

    /// <summary>
    /// Export file type.
    /// </summary>
    public enum ExportType {
        Csv,
        SQLite
    }
}
