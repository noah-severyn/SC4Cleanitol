using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Strings = SC4CleanitolAvalonia.Translations.Resources;

namespace SC4CleanitolAvalonia.Views {
    public partial class DbUpdateWindow : Window {
        public DbUpdateWindow() : this(true, default, default) { }

        public DbUpdateWindow(bool dbMissing, DateTime lastCheckedDate, DateTime dbUpdateDate) {
            InitializeComponent();
            if (dbMissing) {
                Title = Strings.DatabaseMissingTitle;
                PrimaryMessageText.Text = Strings.DatabaseMissingMessage;
                SecondaryMessageText.Text = Strings.DatabaseMissingExplanation;
            } else {
                Title = Strings.DatabaseUpdateTitle;
                PrimaryMessageText.Text = Strings.DatabaseUpdateMessage;
                SecondaryMessageText.Text = string.Format(Strings.DatabaseUpdateExplanation, lastCheckedDate, dbUpdateDate);
            }
        }

        public void OnYesClick(object sender, RoutedEventArgs e) {
            Close(true);
        }

        public void OnNoClick(object sender, RoutedEventArgs e) {
            Close(false);
        }
    }
}