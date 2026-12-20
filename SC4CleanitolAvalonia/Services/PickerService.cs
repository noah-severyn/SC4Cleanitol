using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace SC4CleanitolAvalonia.Services;
/// <summary>
/// Provides folder and file selection through a window's storage provider.
/// </summary>
/// <param name="w">The window providing the storage provider to use.</param>
internal class PickerService(Window w) : IPickerService {

    private readonly Window _window = w;

    /// <inheritdoc/>
    public Task<IStorageFolder?> GetFolderAsync(string path) {
        return _window.StorageProvider.TryGetFolderFromPathAsync(path);
    }

    /// <inheritdoc/>
    public async Task<IStorageFolder?> PickFolderAsync(FolderPickerOpenOptions options) {
        var storage = _window.StorageProvider;
        if (!storage.CanPickFolder) {
            return null;
        }

        var folder = await storage.OpenFolderPickerAsync(options);
        if (folder.Count == 0) {
            return null;
        } else {
            return folder?[0];
        }
    }

    /// <inheritdoc/>
    public async Task<IStorageFile?> PickFileAsync(FilePickerOpenOptions options) {
        var storage = _window.StorageProvider;
        var file = await storage.OpenFilePickerAsync(options);
        if (file.Count == 0) {
            return null;
        } else {
            return file?[0];
        }
    }

    /// <inheritdoc/>
    public async Task<SaveFilePickerResult?> SaveFileAsync(FilePickerSaveOptions options) {
        var storage = _window.StorageProvider;
        return await storage.SaveFilePickerWithResultAsync(options);
    }
}

