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
    }
}
