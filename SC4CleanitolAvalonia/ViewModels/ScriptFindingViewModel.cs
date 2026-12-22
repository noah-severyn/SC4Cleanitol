using System.IO;
using Avalonia;
using Avalonia.Media;
using SC4CleanitolEngine;

namespace SC4CleanitolAvalonia.ViewModels {
    /// <summary>
    /// A wrapper for a <see cref="Finding"/> containing all the properties needed for display.
    /// </summary>
    /// <param name="finding"></param>
    public partial class ScriptFindingViewModel(Finding finding) {
        //public FindingSeverity Level { get; private set; } = finding.Severity;
        public Thickness Padding {
            get {
                if (finding.RuleType == ScriptRule.Type.Heading) {
                    return new Thickness(0, 25, 0, 10);
                } else {
                    return new Thickness(0);
                }
            }
        }


        public string Icon {
            get {
                return finding.Severity switch {
                    FindingSeverity.Output => "\ue15c", //chat
                    FindingSeverity.Info => "\ue2ce", //info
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
                    FindingSeverity.Warning => Brushes.Crimson,
                    FindingSeverity.Error => Brushes.Crimson,
                    _ => Brushes.Black,
                };
            }
        }
        public bool IconIsVisible { get; private set; } = finding.RuleType != ScriptRule.Type.Heading;


        public int FontSize {
            get {
                return finding.RuleType switch {
                    ScriptRule.Type.Heading => 24,
                    _ => 14,
                };
            }
        }

        public string Item { get; private set; } = Path.GetFileName(finding.Item);

        public bool ItemIsVisible { get; private set; } = !(finding.RuleType == ScriptRule.Type.Heading || finding.RuleType == ScriptRule.Type.Comment);

        public IImmutableSolidColorBrush ItemColor {
            get {
                if (finding.RuleType == ScriptRule.Type.Removal) {
                    return Brushes.SteelBlue;
                } else if (finding.RuleType == ScriptRule.Type.Dependency && finding.MatchingFile is null) {
                    return Brushes.Crimson;
                } else if (finding.RuleType == ScriptRule.Type.Removal && finding.MatchingFile is null) {
                    return Brushes.Crimson;
                }

                return Brushes.Black;
            }
        }

        public string Message { get; private set; } = finding.Message;
        public IImmutableSolidColorBrush MessageColor {
            get {
                if (finding.RuleType == ScriptRule.Type.Comment) {
                    return Brushes.Green;
                } else if (finding.RuleType == ScriptRule.Type.Dependency && finding.MatchingFile is null) {
                    return Brushes.Crimson;
                }

                return  Brushes.Black;
            }
        }

        public TextDecorationCollection? MessageTextDecor {
            get {
                return finding.RuleType switch {
                    ScriptRule.Type.Heading => TextDecorations.Underline,
                    _ => null,
                };
            }
        }

        //public Exception Error { get; private set; } = item.Error;

        public Link? Link { get; private set; } = finding.Link;
    }
}
