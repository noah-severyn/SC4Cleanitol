using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls.Notifications;
using MsBox.Avalonia.Enums;
using System.Threading.Tasks;

namespace SC4CleanitolAvalonia.Services {
    internal interface IDialogService {
        Task<ButtonResult> ShowMessageBoxAsync(string title, string message, Icon icon);
        Task<bool> ShowDbUpdateDialogAsync(bool dbMissing, DateTime lastCheckedDate, DateTime dbUpdateDate);
        void ShowNotification(string title, string message, NotificationType type);
    }
}
