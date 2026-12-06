using System.Data;
using System.Text;
using csDBPF;

namespace SC4CleanitolEngine {
    /// <summary>
    /// Provides task-based operations for configuring and using the Cleanitol Engine.
    /// </summary>
    public sealed class CleanitolService: ICleanitolService {
        private readonly CleanitolEngine _engine = new();
        ///<inheritdoc/>
        public void Configure(List<string> pluginFolders, string backupFolder) {
            _engine.Configure(pluginFolders, backupFolder);
        }
        ///<inheritdoc/>
        public Task<ScanResult> ScanAsync(IProgress<CleanitolProgress>? progress = null, bool parseTGIs = false) {
            return Task.Run(() => _engine.Scan(progress, parseTGIs));
        }
        ///<inheritdoc/>
        public Task<RunResult> RunAsync(string scriptPath, bool ignoreSc4pac = true) {
            return Task.Run(() => _engine.Run(scriptPath, ignoreSc4pac));
        }
        ///<inheritdoc/>
        public Task<RunResult> RunAsync(string scriptName, IEnumerable<string> rules, bool ignoreSc4pac = true) {
            return Task.Run(() => _engine.Run(scriptName, rules, ignoreSc4pac));
        }
    }


    /// <summary>
    /// Contains the functions and logic to process Cleanitol rules and operate on a user's plugins folder.
    /// </summary>
    internal sealed class CleanitolEngine {
        private string _backupFolder = string.Empty;
        private List<string> _pluginFolders = [];
        private ScanResult? _scan;

        /// <summary>
        /// Configure the private fields of the engine.
        /// </summary>
        internal void Configure(List<string> pluginFolders, string backupFolder) {
            _pluginFolders = pluginFolders;
            _backupFolder = backupFolder;
        }

        /// <summary>
        /// Parse the specified folders to generate an internal index of files and optionally, TGIs. Required before any other actions may be taken.
        /// </summary>
        internal ScanResult Scan(IProgress<CleanitolProgress>? progress = null, bool parseTGIs = false) {
            var scannedFiles = new Dictionary<string, string>();
            var scannedTgis = new List<KeyValuePair<string, string>>();
            var findings = new List<Finding>();

            foreach (string folder in _pluginFolders) {
                var allFiles = Directory.EnumerateFiles(folder, "*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true });
                var allFileCnt = allFiles.Count();
                foreach (string file in allFiles) {
                    if (scannedFiles.TryAdd(file, Path.GetFileName(file))) {
                        progress?.Report(new CleanitolProgress(scannedFiles.Count, allFileCnt, 0));
                    }
                }
            }

            if (parseTGIs) {
                int filesScanned = 0;

                foreach (string filepath in scannedFiles.Keys) {
                    filesScanned++;
                    progress?.Report(new CleanitolProgress(filesScanned, scannedFiles.Count, 0));

                    try {
                        if (filepath.IsDBPF()) {
                            DBPFFile dbpf = new DBPFFile(filepath);
                            foreach (var tgi in dbpf.ListOfTGIs) {
                                scannedTgis.Add(new KeyValuePair<string, string>(filepath, tgi.ToString()));
                            }
                            progress?.Report(new CleanitolProgress(filesScanned, scannedFiles.Count, scannedTgis.Count));
                        }
                    }
                    catch (Exception ex) {
                        findings.Add(new Finding() {
                            Severity = FindingSeverity.Error,
                            Script = "N/A",
                            Item = Path.GetFileName(filepath),
                            MatchingFile = filepath,
                            Message = "Could not open file.",
                            Error = ex
                        });
                    }
                }
            } else {
                progress?.Report(new CleanitolProgress(scannedFiles.Count, scannedFiles.Count, 0));
            }

            _scan = new ScanResult(scannedFiles, scannedTgis, findings);
            return _scan;
        }

        /// <summary>
        /// Process a collection of rules as if they were a script.
        /// </summary>
        
        internal RunResult Run(string scriptName, IEnumerable<string> rules, bool ignoreSc4pac = true) {
            if (_scan is null) {
                throw new InvalidOperationException("Scan must be completed before running a script.");
            }
            var findings = new List<Finding>();
            var filesToRemove = new List<string>();
            foreach (var rule in rules) {
                var res = ProcessRule(rule.Trim(), scriptName, ignoreSc4pac);
                findings.AddRange(res.findings);
                filesToRemove.AddRange(res.filesToRemove);
            }
            return new RunResult(scriptName, findings, filesToRemove);
        }

        /// <summary>
        /// Run the specified script.
        /// </summary>
        /// <exception cref="InvalidOperationException">The scan has not been completed.</exception>
        internal RunResult Run(string scriptPath, bool ignoreSc4pac = true) {
            if (_scan is null) {
                throw new InvalidOperationException("Scan must be completed before running a script.");
            }
            var scriptName = Path.GetFileName(scriptPath);
            var findings = new List<Finding>();
            List<string> rawRules;
            if (scriptPath.StartsWith("https://raw.githubusercontent.com")) {
                rawRules = ImportScriptFromGithub(scriptPath, ref findings);
            } else {
                rawRules = File.ReadAllLines(scriptPath).ToList();
            }

            //Expand remote script imports in place, in order, guarding against cycles
            var rules = ExpandImports(rawRules, ref findings, [scriptPath]);

            var filesToRemove = new List<string>();
            foreach (var rule in rules) {
                var res = ProcessRule(rule.Trim(), scriptName, ignoreSc4pac);
                findings.AddRange(res.findings);
                filesToRemove.AddRange(res.filesToRemove);
            }
            return new RunResult(scriptName, findings, filesToRemove);
        }

        /// <summary>
        /// Expands rules to a flat list by recursively adding rules imported from GitHub URLs.
        /// </summary>
        private static List<string> ExpandImports(List<string> rules, ref List<Finding> findings, HashSet<string> visited) {
            var expanded = new List<string>();
            foreach (var rule in rules) {
                expanded.Add(rule);
                var trimmed = rule.Trim();
                if (trimmed.StartsWith("@https://raw.githubusercontent.com")) {
                    var url = trimmed.Substring(1);
                    if (visited.Add(url)) {
                        expanded.AddRange(ExpandImports(ImportScriptFromGithub(url, ref findings), ref findings, visited));
                    }
                }
            }
            return expanded;
        }

        /// <summary>
        /// Imports a script from a GitHub file URL and returns its contents as lines. An empty list is returned if the import fails, and an error finding is added to the findings list.
        /// </summary>
        private static List<string> ImportScriptFromGithub(string githubFilePath, ref List<Finding> findings) {
            try {
                HttpClient client = new HttpClient();
                HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, githubFilePath);
                HttpResponseMessage response = client.Send(request);
                StreamReader reader = new StreamReader(response.Content.ReadAsStream());
                string content = reader.ReadToEnd();
                return content.Split('\n').ToList();
            }
            catch (Exception ex) {
                findings.Add(new Finding() {
                    Severity = FindingSeverity.Error,
                    Script = Path.GetFileName(githubFilePath),
                    Item = githubFilePath,
                    MatchingFile = githubFilePath,
                    Message = string.Empty,
                    Error = ex
                });
                return [];
            }
        }

        /// <summary>
        /// Process a Cleanitol rule, optionally ignoring any files found in an sc4pac folder.
        /// </summary>
        private (List<Finding> findings, List<string> filesToRemove) ProcessRule(string rule, string scriptName, bool ignoreSc4pac) {
            var findings = new List<Finding>();
            var filesToRemove = new List<string>();
            var type = ScriptRule.Parse(rule);
            switch (type) {
                case ScriptRule.Type.Invalid:
                    findings.Add(new Finding() {
                        Severity = FindingSeverity.Error,
                        RuleType = type,
                        Script = scriptName,
                        Item = rule,
                        Message = "is an invalid rule. Check syntax."
                    });
                    break;

                case ScriptRule.Type.Removal:
                    var res = ProcessRemovalRule(rule, scriptName, ignoreSc4pac);
                    findings.AddRange(res.findings);
                    filesToRemove.AddRange(res.filesToRemove);
                    break;

                case ScriptRule.Type.ConditionalDependency:
                case ScriptRule.Type.Dependency:
                    findings.Add(ProcessDependencyRule(rule, scriptName));
                    break;

                case ScriptRule.Type.Comment:
                    findings.Add(new Finding() {
                        Severity = FindingSeverity.Output,
                        RuleType = type,
                        Script = scriptName,
                        Item = rule,
                        Message = rule.Substring(1)
                    });
                    break;

                case ScriptRule.Type.Heading:
                    findings.Add(new Finding() {
                        Severity = FindingSeverity.Output,
                        RuleType = type,
                        Script = scriptName,
                        Item = rule,
                        Message = rule.TrimStart('#')
                    });
                    break;

                case ScriptRule.Type.HiddenComment:
                case ScriptRule.Type.Import:
                default:
                    return ([], []);
            }
            return (findings, filesToRemove);
        }

        /// <summary>
        /// Finds scanned files matching a removal rule and returns findings and files to remove.
        /// </summary>
        /// <exception cref="InvalidOperationException">The scan has not been completed.</exception>
        private (List<Finding> findings, List<string> filesToRemove) ProcessRemovalRule(string rule, string scriptName, bool ignoreSc4pac) {
            var findings = new List<Finding>();
            var filesToRemove = new List<string>();
            ScanResult scan = _scan ?? throw new InvalidOperationException("Scan must be completed before running a script.");

            rule = rule.Replace("*", string.Empty);
            List<string> matchingFiles = scan.ScannedFiles.Keys
                .Where(item => item.EndsWith(rule) && (!ignoreSc4pac || !CleanitolHelpers.IsSc4pacFile(item)))
                .AsParallel()
                .ToList();

            if (matchingFiles.Count != 0) {
                foreach (string file in matchingFiles) {
                    var filename = Path.GetFileName(file);
                    //Make a special exception for the PNG images used for the in-game grid (the one that appears in the background when you play city tiles)
                    if (filename == "Background3D0.png" || filename == "Background3D1.png" || filename == "Background3D2.png" || filename == "Background3D3.png" || filename == "Background3D4.png") {
                        continue;
                    }
                    filesToRemove.Add(file);
                    findings.Add(new Finding() {
                        Severity = FindingSeverity.Warning,
                        RuleType = ScriptRule.Type.Removal,
                        Script = scriptName,
                        Item = rule,
                        MatchingFile = file,
                        Message = $"was found in {Path.GetDirectoryName(file)}."
                    });
                }
            } else {
                findings.Add(new Finding() {
                    Severity = FindingSeverity.Info,
                    RuleType = ScriptRule.Type.Removal,
                    Script = scriptName,
                    Item = rule,
                    Message = "is not present."
                });
            }
            return (findings, filesToRemove);
        }

        /// <summary>
        /// Evaluates a dependency rule against the scanned files and creates a finding.
        /// </summary>
        /// <exception cref="InvalidOperationException">The scan has not been completed.</exception>
        /// <exception cref="NotImplementedException">The rule requires evaluation of a hexadecimal TGI, which is not supported.</exception>
        private Finding ProcessDependencyRule(string rule, string scriptName) {
            ScanResult scan = _scan ?? throw new InvalidOperationException("Scan must be completed before running a script.");
            var dr = new ScriptRule.DependencyRule(rule);

            if (dr.IsUnchecked) {
                return new Finding() {
                    Severity = FindingSeverity.Error,
                    RuleType = ScriptRule.Type.Dependency,
                    Script = scriptName,
                    Item = rule,
                    Message = " is an unchecked dependency (no backup folder provided). Validate manually. Download at: #url#",
                    Link = new Link() { Name = dr.LinkName, Path = dr.LinkUrl },
                };
            }

            bool isConditionalFound = false;
            if (dr.IsConditional) {
                if (dr.ConditionalItem.StartsWith("0x")) {
                    //isConditionalFound = _allTgis.BinarySearch(DBPFTGI.ParseTGIString(dr.ConditionalItem)) >= 0;
                    throw new NotImplementedException("Temporarily removed");
                } else {
                    isConditionalFound = scan.ScannedFiles.Values.Contains(dr.SearchItem);
                }
            }

            bool isItemFound = false;
            if (isConditionalFound || !dr.IsConditional) {
                if (dr.SearchItem.StartsWith("0x")) {
                    //isItemFound = _allTgis.BinarySearch(DBPFTGI.ParseTGIString(dr.SearchItem)) >= 0;
                    throw new NotImplementedException("Temporarily removed");
                } else {
                    isItemFound = scan.ScannedFiles.Values.Contains(dr.SearchItem);
                }
            }

            if (!dr.IsConditional) {
                if (isItemFound) {
                    //_dependenciesFound++;
                    return new Finding() {
                        Severity = FindingSeverity.Info,
                        RuleType = ScriptRule.Type.Dependency,
                        Script = scriptName,
                        Item = dr.SearchItem,
                        Message = " was found.",
                    };
                } else {
                    //_dependenciesMissing++;
                    return new Finding() {
                        Severity = FindingSeverity.Error,
                        RuleType = ScriptRule.Type.Dependency,
                        Script = scriptName,
                        Item = dr.SearchItem,
                        Message = " is missing. Download at: #url#",
                        Link = new Link() { Name = dr.LinkName, Path = dr.LinkUrl },
                    };
                }
            } else {
                if (isConditionalFound && isItemFound) {
                    //_dependenciesFound++;
                    return new Finding() {
                        Severity = FindingSeverity.Info,
                        RuleType = ScriptRule.Type.ConditionalDependency,
                        Script = scriptName,
                        Item = dr.SearchItem,
                        Message = " was found.",
                    };
                } else if (isConditionalFound && !isItemFound) {
                    //_dependenciesMissing++;
                    return new Finding() {
                        Severity = FindingSeverity.Error,
                        RuleType = ScriptRule.Type.ConditionalDependency,
                        Script = scriptName,
                        Item = dr.SearchItem,
                        Message = " is missing. Download at: #url#",
                        Link = new Link() { Name = dr.LinkName, Path = dr.LinkUrl },
                    };
                } else if (!isConditionalFound) {
                    //_dependenciesSkipped++;
                    return new Finding() {
                        Severity = FindingSeverity.Info,
                        RuleType = ScriptRule.Type.ConditionalDependency,
                        Script = scriptName,
                        Item = dr.SearchItem,
                        Message = $" was skipped as {dr.ConditionalItem} was not found in {dr.LinkName ?? dr.LinkUrl}",
                    };
                } else {
                    return new Finding() {
                        Severity = FindingSeverity.Error,
                        RuleType = ScriptRule.Type.ConditionalDependency,
                        Script = scriptName,
                        Item = dr.SearchItem,
                        Message = "Unexpected conditional dependency evaluation.",
                    };
                }
            }
        }



        /// <summary>
        /// Move the files requested for removal to <see cref="_backupFolder"/> and create the html summary document and undo batch script. 
        /// </summary>
        /// <param name="result">The <see cref="RunResult"/> containing the files to remove.</param>
        /// <param name="createUndoScript">Create an undo batch script which moves the files back to their original location. Default is <see langword="true"/>.</param>
        /// <param name="createSummaryFile">Create an html summary document describing the script name and which files were removed. Default is <see langword="true"/>.</param>
        internal void RemoveFiles(RunResult result, bool createUndoScript = true, bool createSummaryFile = true) {
            if (result.FilesToRemove.Count == 0) {
                return;
            }
            string backupDir = Path.Combine(_backupFolder, DateTime.Now.ToString("yyyy-MM-dd_HHmmss"));
            Directory.CreateDirectory(backupDir);

            // Write batch undo file
            var isWindowsOS = System.Runtime.InteropServices.RuntimeInformation.OSDescription.Contains("Windows");
            string contents = string.Empty;

            foreach (string file in result.FilesToRemove) {
                string fname = Path.GetFileName(file);
                string archivePath = Path.Combine(backupDir, fname);
                if (File.Exists(file)) {
                    try {
                        if (!file.Contains("C:\\Windows")) {
                            File.Move(file, archivePath);
                        }
                    }
                    catch (IOException) {
                        //Catches error when trying to overwrite a file that already exists in backup (multiple of the same file were in the user's plugins in different folders. Still record each location so they can be moved back correctly.
                        File.Delete(archivePath);
                        File.Move(file, archivePath);
                    }
                    finally {
                        contents += (isWindowsOS ? "copy" : "cp") + $" \"{fname}\" \"{file}\"" + Environment.NewLine;
                    }
                }
            }

            if (createUndoScript) {
                if (isWindowsOS) {
                    File.WriteAllText(Path.Combine(backupDir, "undo.bat"), contents.ToString());
                } else {
                    File.WriteAllText(Path.Combine(backupDir, "undo.sh"), "#!/bin/bash" + Environment.NewLine + contents.ToString());
                }
            }

            if (createSummaryFile) {
                var assembly = typeof(CleanitolEngine).Assembly;
                using Stream stream = assembly.GetManifestResourceStream("SC4Cleanitol.Resources.SummaryTemplate.html")!;
                using StreamReader reader = new StreamReader(stream);
                string templateText = reader.ReadToEnd();
                templateText = templateText.Replace("#SCRIPTNAME", result.ScriptName);
                templateText = templateText.Replace("#COUNTFILES", result.FilesToRemove.Count.ToString());
                templateText = templateText.Replace("#FOLDERPATH", backupDir);
                templateText = templateText.Replace("#HELPDOC", "https://github.com/noah-severyn/SC4Cleanitol/wiki");
                templateText = templateText.Replace("#LISTOFFILES", string.Join("<br/>", result.FilesToRemove));
                templateText = templateText.Replace("#DATETIME", DateTime.Now.ToString("dd MMM yyyy HH:mm"));
                File.WriteAllText(Path.Combine(backupDir, "CleanupSummary.html"), templateText);
            }
        }




        /// <summary>
        /// Export the scanned TGIs a document in the specified format.
        /// </summary>
        /// <param name="fileType">Export file type. Default is <see cref="ExportType.Csv"/>.</param>
        /// <returns>The full path of the created export file.</returns>
        internal string ExportTGIs(ScanResult result, ExportType fileType = ExportType.Csv) {
            string outputPath = Path.Combine(_backupFolder, "ScannedTGIs " + DateTime.Now.ToString("yyyy-MM-dd_HHmmss"), fileType == ExportType.Csv ? ".csv" : ".db");

            if (fileType == ExportType.Csv) {
                StringBuilder list = new StringBuilder("File,Type,Group,Instance,\r\n");
                foreach (var item in result.ScannedTGIs) {
                    list.AppendLine(item.Key + "," + item.Value.ToString().Replace(" ", string.Empty));
                }
                File.WriteAllText(outputPath, list.ToString());
            } else {
                DatabaseBuilder.CreateDb(outputPath, result.ScannedTGIs);
            }
            return outputPath;
        }



        /// <summary>
        /// Create a new Cleanitol file containing all files in the chosen folder and its subfolders.
        /// </summary>
        /// <param name="folderPath">Folder containing files to add to the script</param>
        /// <param name="scriptPath">Full path of Cleanitol file to create</param>
        internal static void GenerateCleanitol(string folderPath, string scriptPath) {
            List<string> newRules = new List<string>();
            var di = new DirectoryInfo(folderPath);
            var files = di.GetFiles("*", SearchOption.AllDirectories);
            foreach (FileInfo file in files) {
                newRules.Add("#" + file.Name);
                newRules.AddRange(File.ReadAllLines(file.FullName));
            }
            File.WriteAllLines(scriptPath, newRules);
        }

        internal static void CombineCleanitols(string folderPath) {
            throw new NotImplementedException();
        }
    }
}