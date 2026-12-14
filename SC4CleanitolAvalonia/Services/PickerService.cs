using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace SC4CleanitolAvalonia.Services;
/// <summary>
/// Provides folder and file selection through a window's storage provider.
/// </summary>
/// <param name="w">The window whose storage provider is used to open the folder picker.</param>
internal class PickerService(Window w) : IPickerService {

    private readonly Window _window = w;

    /// <summary>
    /// Opens a folder picker to select a plugins folder.
    /// </summary>
    /// <returns>The selected folder, or <see langword="null"/> if folder picking is unavailable or no folder is selected.</returns>
    public async Task<IStorageFolder?> PickFolderAsync() {
        var storage = _window.StorageProvider;
        if (!storage.CanPickFolder) {
            return null;
        }

        var folder = await storage.OpenFolderPickerAsync(new FolderPickerOpenOptions {
            Title = "Select plugins folder",
            AllowMultiple = false
        });

        return folder?[0];
    }

    public async Task<IStorageFile?> PickFileAsync(string dialogTitle) {
        var storage = _window.StorageProvider;

        var file = await storage.OpenFilePickerAsync(new FilePickerOpenOptions {
            Title = dialogTitle,
            AllowMultiple = false
        });

        return file?[0];
    }
}

