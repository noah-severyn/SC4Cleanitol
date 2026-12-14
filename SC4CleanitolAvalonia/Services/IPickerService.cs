using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;

namespace SC4CleanitolAvalonia.Services {
    /// <summary>
    /// Provides an interface for asynchronously using file and folder picker dialogs.
    /// </summary>
    internal interface IPickerService {
        Task<IStorageFolder?> PickFolderAsync();

        Task<IStorageFile?> PickFileAsync(string dialogTitle);
    }
}
