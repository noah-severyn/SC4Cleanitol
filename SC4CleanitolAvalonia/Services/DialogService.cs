using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using SC4CleanitolAvalonia.Views;

namespace SC4CleanitolAvalonia.Services;

/// <summary>
/// Provides dialog operations for a specific owner window.
/// </summary>
/// <param name="window">Owner window used as the parent for displayed dialogs.</param>
internal class DialogService(Window window) : IDialogService {
    private readonly Window _window = window;
    private readonly WindowNotificationManager _notifications = new(window) { Position = NotificationPosition.TopCenter, MaxItems = 3 };

    /// <summary>
    /// Displays a toast-style notification using the Avalonia notification system. The notification will automatically disappear after a short duration.
    /// </summary>
    /// <param name="title">The notification title.</param>
    /// <param name="message">The notification message.</param>
    /// <param name="type">The notification severity or category.</param>
    public void ShowNotification(string title, string message, NotificationType type) {
        _notifications.Show(new Notification(title, message, type));
    }

    public async Task<ButtonResult> ShowMessageBoxAsync(string title, string message, Icon icon) {
        var msgbox = MessageBoxManager.GetMessageBoxStandard(title, message, ButtonEnum.YesNo, icon);
        return await msgbox.ShowWindowDialogAsync(_window);
    }

    public async Task<bool> ShowDbUpdateDialogAsync(bool dbMissing, DateTime lastCheckedDate, DateTime dbUpdateDate) {
        var dialog = new DbUpdateWindow(dbMissing, lastCheckedDate, dbUpdateDate);
        return await dialog.ShowDialog<bool>(_window);
    }
}
