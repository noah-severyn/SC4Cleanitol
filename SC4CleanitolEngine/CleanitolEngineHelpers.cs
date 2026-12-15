using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SC4CleanitolEngine {
    /// <summary>
    /// Small utility methods for use alongside the Cleanitol process.
    /// </summary>
    public static class CleanitolHelpers {

        /// <summary>
        /// Determines whether a file path is a sc4pac package directory.
        /// </summary>
        /// <param name="path">The file path to check.</param>
        /// <returns><see langword="true"/> if any directory segment ends with <c>.sc4pac</c>, ignoring case; otherwise, <see langword="false"/>.</returns>
        public static bool IsSc4pacFile(string path) {
            //sc4pac installs each package into a folder whose name ends in ".sc4pac". Files in 075-my-plugins and 895-my-overrides do not contain this ans as such are treated like any other non-sc4pac file.
            return path.Split(Path.DirectorySeparatorChar).Any(segment => segment.EndsWith(".sc4pac", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary> 
        /// Create a new Cleanitol script containing all files in the chosen folder and optionally its subfolders.
        /// </summary>
        /// <param name="folderPath">Folder containing files to add to the script</param>
        /// <param name="scriptPath">Full path of Cleanitol file to create</param>
        /// <param name="searchOption">Specifies whether to include subfolders. Default is <see cref="SearchOption.AllDirectories"/>.</param>
        public static void CreateCleanitolScript(string folderPath, string scriptPath, SearchOption searchOption = SearchOption.AllDirectories) {
            var newRules = new List<string>();
            var di = new DirectoryInfo(folderPath);
            var files = di.GetFiles("*", searchOption);
            foreach (FileInfo file in files) {
                newRules.Add("#" + file.Name);
                newRules.AddRange(File.ReadAllLines(file.FullName));
            }
            File.WriteAllLines(scriptPath, newRules);
        }

        public static void CombineCleanitolScripts(string folderPath) {
            throw new NotImplementedException();
        }
    }
}
