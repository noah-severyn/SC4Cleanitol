using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using SC4CleanitolAvalonia.ViewModels;
using System;

namespace SC4CleanitolAvalonia.Views.Components {
    public partial class ScriptResultItem : UserControl {
        public ScriptResultItem() {
            InitializeComponent();
        }

        private async void CopyPackageToClipboard(object? sender, RoutedEventArgs e) {
            if (DataContext is not MainViewModel.ScriptResult result) {
                throw new InvalidOperationException("ScriptResultItem requires a ScriptResult data context.");
            }

            var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard is not null) {
                await clipboard.SetTextAsync(result.ScriptName);
            }
        }
    }
}
