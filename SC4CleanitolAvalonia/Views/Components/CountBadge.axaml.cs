using Avalonia;
using Avalonia.Controls;

namespace SC4CleanitolAvalonia.Views.Components {
    public partial class CountBadge : UserControl {
        public static readonly StyledProperty<int?> CountProperty = AvaloniaProperty.Register<CountBadge, int?>(nameof(Count));

        public int? Count {
            get {
                return GetValue(CountProperty);
            }
            set {
                SetValue(CountProperty, value);
            }
        }

        public CountBadge() {
            InitializeComponent();
        }
    }
}
