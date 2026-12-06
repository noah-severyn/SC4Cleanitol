
namespace SC4CleanitolEngine {
    /// <summary>
    /// Provides task-based operations for configuring and using the Cleanitol Engine by acting as a service layer on top of <see cref="CleanitolEngine"/>. Applications should implement this interface to code against.
    /// </summary>
    public interface ICleanitolService {
        /// <summary>
        /// Configure the engine with the folders to scan and the backup folder.
        /// </summary>
        /// <param name="pluginFolders">A list of folders to scan, which may include user plugins, system plugins, and/or additional folders.</param>
        /// <param name="backupFolder">Files targeted for removal will be moved to this location.</param>
        void Configure(List<string> pluginFolders, string backupFolder);

        /// <summary>
        /// Parse the specified folders to generate an internal index of files and optionally, TGIs. Required before any other actions may be taken.
        /// </summary>
        /// <param name="progress">Progress status of the scan.</param>
        /// <param name="parseTGIs">Optionally parse the TGIs out of each file found in the specified folders. If <see langword="false"/> (the default value), only files are scanned.</param>
        /// <returns>A task that represents the asynchronous scan operation.</returns>
        Task<ScanResult> ScanAsync(IProgress<CleanitolProgress>? progress = null, bool parseTGIs = false);

        /// <summary>
        /// Run the specified script.
        /// </summary>
        /// <remarks>Execution is offloaded by using Task.Run; exceptions are captured in the returned task.</remarks>
        /// <param name="scriptPath">Path of the script to run. May either be a local file path or a GitHub raw url.</param>
        /// <param name="ignoreSc4pac">Ignore files found in an sc4pac folder. Default is <see langword="true"/>.</param>
        /// <returns>A new <see cref="RunResult"/> containing only the findings of this run.</returns>
        Task<RunResult> RunAsync(string scriptPath, bool ignoreSc4pac = true);

        /// <summary>
        /// Process a collection of rules as if they were a script.
        /// </summary>
        /// <param name="scriptName">Name of the script.</param>
        /// <param name="rules">A collection of rules to run.</param>
        /// <param name="ignoreSc4pac">Ignore files found in an sc4pac folder. Default is <see langword="true"/>.</param>
        /// <returns>A new <see cref="RunResult"/> containing only the findings of this run.</returns>
        Task<RunResult> RunAsync(string scriptName, IEnumerable<string> rules, bool ignoreSc4pac = true);

        /// <summary>
        /// Move the files requested for removal to the configured backup folder and optionally create an html summary document and an undo batch script. 
        /// </summary>
        /// <param name="result">The <see cref="RunResult"/> containing the files to remove.</param>
        /// <param name="createUndoScript">Create an undo batch script which moves the files back to their original location. Default is <see langword="true"/>.</param>
        /// <param name="createSummaryFile">Create an html summary document describing the script name and which files were removed. Default is <see langword="true"/>.</param>
        Task RemoveFilesAsync(RunResult result, bool createUndoScript = true, bool createSummaryFile = true);

        /// <summary>
        /// Exports TGI entries from a scan result in the specified file format.
        /// </summary>
        /// <param name="result">The scan result containing the TGI entries to export.</param>
        /// <param name="fileType">The format to use for the export. Defaults to CSV.</param>
        /// <returns>A string containing the path of the created file.</returns>
        Task<string> ExportTGIsAsync(ScanResult result, ExportType fileType = ExportType.Csv);
    }
}
