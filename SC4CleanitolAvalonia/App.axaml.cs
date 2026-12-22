using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core.Plugins;
using Avalonia.Markup.Xaml;
using SC4CleanitolAvalonia.Models;
using SC4CleanitolAvalonia.Services;
using SC4CleanitolAvalonia.ViewModels;
using SC4CleanitolAvalonia.Views;
using SC4CleanitolEngine;
using System.Globalization;

namespace SC4CleanitolAvalonia;

public partial class App : Application {
    public override void Initialize() {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted() {
        // Line below is needed to remove Avalonia data validation.
        // Without this line you will get duplicate validations from both Avalonia and CT
        //BindingPlugins.DataValidators.RemoveAt(0);

        Translations.Resources.Culture = new CultureInfo("en-US");

        var cfg = new ConfigService();
        var config = cfg.Load();

        var mw = new MainWindow();
        var fps = new PickerService(mw);
        var cln = new CleanitolService();
        var ds = new DialogService(mw);
        var chk = new ChecksumService();
        var cat = new CatalogService();
        DataContext = new MainViewModel(cln, fps, ds, cfg, config, chk, cat);
        var vm = new MainViewModel(cln, fps, ds, cfg, config, chk, cat);
        mw.DataContext = vm;
        mw.Opened += async (_, _) => await vm.CheckForCatalogUpdateAsync();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop) {
            desktop.MainWindow = mw;
            desktop.Exit += (sender, e) => {
                cfg.Save(config);
            };
        } else if (ApplicationLifetime is ISingleViewApplicationLifetime singleViewPlatform) {
            singleViewPlatform.MainView = mw;
        }

        base.OnFrameworkInitializationCompleted();
    }
}
