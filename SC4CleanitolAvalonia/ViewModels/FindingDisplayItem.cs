using System.IO;
using Avalonia.Media;
using SC4CleanitolEngine;

namespace SC4CleanitolAvalonia.ViewModels {
    /// <summary>
    /// A wrapper for a <see cref="Finding"/> containing all the properties needed for display.
    /// </summary>
    /// <param name="finding"></param>
    public partial class FindingDisplayItem(Finding finding) {
        public FindingSeverity Level { get; private set; } = finding.Severity;
        public string Icon {
            get {
                return finding.Severity switch {
                    FindingSeverity.Output => "", //right-arrow
                    FindingSeverity.Info => "\ue2ce",
                    FindingSeverity.Warning => "\ue4e0", //warning
                    FindingSeverity.Error => "\ue412", //shield-warning
                    _ => "\ue31e",
                };
            }
        }
        public IImmutableSolidColorBrush IconColor {
            get {
                return finding.Severity switch {
                    FindingSeverity.Output => Brushes.Green,
                    FindingSeverity.Info => Brushes.SteelBlue,
                    FindingSeverity.Warning => Brushes.Tomato,
                    FindingSeverity.Error => Brushes.Crimson,
                    _ => Brushes.Black,
                };
            }
        }
        public int FontSize {
            get {
                return finding.Severity switch {
                    FindingSeverity.Output => 24,
                    _ => 14,
                };
            }
        }

        public TextDecorationCollection? TextDecor {
            get {
                return finding.Severity switch {
                    FindingSeverity.Output => TextDecorations.Underline,
                    _ => null,
                };
            }
        }

        public string Item { get; private set; } = Path.GetFileName(finding.Item);
        public string Message { get; private set; } = finding.Message;
        //public Exception Error { get; private set; } = item.Error;
        public Link? Link { get; private set; } = finding.Link;
    }
}
