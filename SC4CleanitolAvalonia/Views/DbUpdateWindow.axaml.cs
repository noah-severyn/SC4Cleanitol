using System;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace SC4CleanitolAvalonia.Views {
    public partial class DbUpdateWindow : Window {
        public DbUpdateWindow() : this(true, default, default) { }

        public DbUpdateWindow(bool dbMissing, DateTime lastCheckedDate, DateTime dbUpdateDate) {
            InitializeComponent();
            if (dbMissing) {
                Title = "Catalog Database Missing";
                PrimaryMessageText.Text = "The SC4 Prop Texture Catalog database has not been downloaded yet. Download it now?";
                SecondaryMessageText.Text = "The database is required to identify which files are included in sc4pac packages, enabling this application to identify installed content that can be migrated to sc4pac packages.";
            } else {
                Title = "Catalog Database Update Available";
                PrimaryMessageText.Text = $"A newer SC4 Prop Texture Catalog database is available. Download it now?";
                SecondaryMessageText.Text = $"Database last downloaded: {lastCheckedDate}.\nLatest Database update: {dbUpdateDate}.\n";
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