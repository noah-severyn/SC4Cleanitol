using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SC4CleanitolAvalonia.Services {
    /// <summary>
    /// Handles integration with the sc4pac client and configuration files.
    /// </summary>
    internal interface ISc4pacService {
        Task<string?> AddPackagesToConfigAsync(string path, IEnumerable<string> packages);
        Task<string> RestoreConfigAsync(string path, string backupPath);
        /// <summary>
        /// Finds and closes the sc4pac application.
        /// </summary>
        Task CloseApplication();
    }
}
