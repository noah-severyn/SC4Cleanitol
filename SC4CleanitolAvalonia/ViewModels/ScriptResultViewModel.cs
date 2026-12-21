using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;
using CommunityToolkit.Mvvm.Input;
using SC4CleanitolEngine;
using Strings = SC4CleanitolAvalonia.Translations.Resources;

namespace SC4CleanitolAvalonia.ViewModels {
    public partial class ScriptResultViewModel {
        [GeneratedRegex(@"^[a-z0-9-]+:[a-z0-9-]+$")]
        private static partial Regex Sc4pacPackageRegex();

        public ScriptResultViewModel(string scriptName, IEnumerable<Finding> findings) {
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
                MainViewModel.OpenUrl(uri);
            }
            catch (Exception) {
                throw;
            }
        }
    }
}
