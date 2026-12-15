using Avalonia;
using Avalonia.Controls;
using System.Collections;

namespace SC4CleanitolAvalonia.Views.Components {
    public partial class ScriptResultCollection : UserControl {
        public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty = AvaloniaProperty.Register<ScriptResultCollection, IEnumerable?>(nameof(ItemsSource));

        public ScriptResultCollection() {
            InitializeComponent();
        }

        public IEnumerable? ItemsSource {
            get {
                return GetValue(ItemsSourceProperty);
            }
            set {
                SetValue(ItemsSourceProperty, value);
            } 
        }
    }
}