using System.Threading.Tasks;
using Avalonia.Platform.Storage;

namespace SC4CleanitolAvalonia.Services {
    /// <summary>
    /// Provides an interface for asynchronously using file and folder picker dialogs.
    /// </summary>
    internal interface IPickerService {
        /// <summary>
        /// Return a <see cref="IStorageFolder"/> object from the specified folder path.
        /// </summary>
        /// <param name="path">The folder path</param>
        /// <returns>The selected folder, or <see langword="null"/> if the folder could not be fetched.</returns>
        Task<IStorageFolder?> GetFolderAsync(string path);

        /// <summary>
        /// Opens a folder picker to select a plugins folder.
        /// </summary>
        /// <param name="options">Options to configure the folder picker.</param>
        /// <returns>The selected folder, or <see langword="null"/> if folder picking is unavailable or no folder is selected.</returns>
        Task<IStorageFolder?> PickFolderAsync(FolderPickerOpenOptions options);

        /// <summary>
        /// Opens a file picker with the specified dialog title.
        /// </summary>
        /// <param name="options">Options to configure the file picker.</param>
        /// <returns>The selected storage file, or <see langword="null"/> if no file was selected.</returns>
        Task<IStorageFile?> PickFileAsync(FilePickerOpenOptions options);

        /// <summary>
        /// Saves a file using the configured file picker.
        /// </summary>
        /// <param name="options">Options to configure the save file picker.</param>
        /// <returns>The save file picker result, or <see langword="null"/> if no file was selected.</returns>
        Task<SaveFilePickerResult?> SaveFileAsync(FilePickerSaveOptions options);
    }
}
