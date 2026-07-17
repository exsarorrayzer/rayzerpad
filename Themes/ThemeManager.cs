using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using RayzerPad.Models;
using RayzerPad.Properties;

namespace RayzerPad.Themes
{
    public static class ThemeManager
    {
        public static List<ThemeColors> AllThemes { get; } = new()
        {
            new ThemeColors
            {
                Id = "dark", Name = "Dark",
                BgPrimary = ColorFromHex("#1a1a1a"), BgSecondary = ColorFromHex("#252525"),
                BgTertiary = ColorFromHex("#2d2d2d"), TextPrimary = ColorFromHex("#e0e0e0"),
                TextSecondary = ColorFromHex("#a0a0a0"), Accent = ColorFromHex("#4a9eff"),
                Border = ColorFromHex("#3a3a3a"), Hover = ColorFromHex("#333333")
            },
            new ThemeColors
            {
                Id = "light", Name = "Light",
                BgPrimary = ColorFromHex("#ffffff"), BgSecondary = ColorFromHex("#f5f5f5"),
                BgTertiary = ColorFromHex("#e8e8e8"), TextPrimary = ColorFromHex("#1a1a1a"),
                TextSecondary = ColorFromHex("#666666"), Accent = ColorFromHex("#0066cc"),
                Border = ColorFromHex("#d0d0d0"), Hover = ColorFromHex("#e0e0e0")
            },
            new ThemeColors
            {
                Id = "nord", Name = "Nord",
                BgPrimary = ColorFromHex("#2e3440"), BgSecondary = ColorFromHex("#3b4252"),
                BgTertiary = ColorFromHex("#434c5e"), TextPrimary = ColorFromHex("#eceff4"),
                TextSecondary = ColorFromHex("#d8dee9"), Accent = ColorFromHex("#88c0d0"),
                Border = ColorFromHex("#4c566a"), Hover = ColorFromHex("#434c5e")
            },
            new ThemeColors
            {
                Id = "monokai", Name = "Monokai",
                BgPrimary = ColorFromHex("#272822"), BgSecondary = ColorFromHex("#2d2e27"),
                BgTertiary = ColorFromHex("#3e3d32"), TextPrimary = ColorFromHex("#f8f8f2"),
                TextSecondary = ColorFromHex("#75715e"), Accent = ColorFromHex("#66d9ef"),
                Border = ColorFromHex("#3e3d32"), Hover = ColorFromHex("#3e3d32")
            },
            new ThemeColors
            {
                Id = "dracula", Name = "Dracula",
                BgPrimary = ColorFromHex("#282a36"), BgSecondary = ColorFromHex("#21222c"),
                BgTertiary = ColorFromHex("#343746"), TextPrimary = ColorFromHex("#f8f8f2"),
                TextSecondary = ColorFromHex("#6272a4"), Accent = ColorFromHex("#bd93f9"),
                Border = ColorFromHex("#44475a"), Hover = ColorFromHex("#44475a")
            },
            new ThemeColors
            {
                Id = "solarized-dark", Name = "Solarized Dark",
                BgPrimary = ColorFromHex("#002b36"), BgSecondary = ColorFromHex("#073642"),
                BgTertiary = ColorFromHex("#094656"), TextPrimary = ColorFromHex("#839496"),
                TextSecondary = ColorFromHex("#586e75"), Accent = ColorFromHex("#268bd2"),
                Border = ColorFromHex("#073642"), Hover = ColorFromHex("#094656")
            },
            new ThemeColors
            {
                Id = "solarized-light", Name = "Solarized Light",
                BgPrimary = ColorFromHex("#fdf6e3"), BgSecondary = ColorFromHex("#eee8d5"),
                BgTertiary = ColorFromHex("#e4ddc7"), TextPrimary = ColorFromHex("#657b83"),
                TextSecondary = ColorFromHex("#93a1a1"), Accent = ColorFromHex("#268bd2"),
                Border = ColorFromHex("#d9d2c2"), Hover = ColorFromHex("#e4ddc7")
            },
            new ThemeColors
            {
                Id = "gruvbox", Name = "Gruvbox",
                BgPrimary = ColorFromHex("#282828"), BgSecondary = ColorFromHex("#3c3836"),
                BgTertiary = ColorFromHex("#504945"), TextPrimary = ColorFromHex("#ebdbb2"),
                TextSecondary = ColorFromHex("#a89984"), Accent = ColorFromHex("#fe8019"),
                Border = ColorFromHex("#504945"), Hover = ColorFromHex("#504945")
            },
            new ThemeColors
            {
                Id = "tokyo-night", Name = "Tokyo Night",
                BgPrimary = ColorFromHex("#1a1b26"), BgSecondary = ColorFromHex("#24283b"),
                BgTertiary = ColorFromHex("#414868"), TextPrimary = ColorFromHex("#c0caf5"),
                TextSecondary = ColorFromHex("#565f89"), Accent = ColorFromHex("#7aa2f7"),
                Border = ColorFromHex("#414868"), Hover = ColorFromHex("#414868")
            },
            new ThemeColors
            {
                Id = "one-dark", Name = "One Dark",
                BgPrimary = ColorFromHex("#282c34"), BgSecondary = ColorFromHex("#21252b"),
                BgTertiary = ColorFromHex("#2c313c"), TextPrimary = ColorFromHex("#abb2bf"),
                TextSecondary = ColorFromHex("#5c6370"), Accent = ColorFromHex("#61afef"),
                Border = ColorFromHex("#3e4451"), Hover = ColorFromHex("#2c313c")
            },
            new ThemeColors
            {
                Id = "github-dark", Name = "GitHub Dark",
                BgPrimary = ColorFromHex("#0d1117"), BgSecondary = ColorFromHex("#161b22"),
                BgTertiary = ColorFromHex("#21262d"), TextPrimary = ColorFromHex("#c9d1d9"),
                TextSecondary = ColorFromHex("#8b949e"), Accent = ColorFromHex("#58a6ff"),
                Border = ColorFromHex("#30363d"), Hover = ColorFromHex("#21262d")
            }
        };

        private static readonly Dictionary<string, ThemeColors> _themeLookup =
            AllThemes.ToDictionary(t => t.Id, t => t);

        private static readonly Dictionary<string, string> _resourceKeyMap = new()
        {
            ["BgPrimary"] = "BgPrimary",
            ["BgSecondary"] = "BgSecondary",
            ["BgTertiary"] = "BgTertiary",
            ["TextPrimary"] = "TextPrimary",
            ["TextSecondary"] = "TextSecondary",
            ["Accent"] = "Accent",
            ["Border"] = "Border",
            ["Hover"] = "Hover"
        };

        public static ThemeColors GetTheme(string id) =>
            _themeLookup.TryGetValue(id, out var theme) ? theme : _themeLookup["dark"];

        public static void ApplyTheme(string themeId, double animationDuration = 350)
        {
            var theme = GetTheme(themeId);
            var app = Application.Current;
            if (app == null) return;

            var duration = TimeSpan.FromMilliseconds(animationDuration);
            var easing = new CubicEase { EasingMode = EasingMode.EaseInOut };

            AnimateColor(app, "BgPrimary", theme.BgPrimary, duration, easing);
            AnimateColor(app, "BgSecondary", theme.BgSecondary, duration, easing);
            AnimateColor(app, "BgTertiary", theme.BgTertiary, duration, easing);
            AnimateColor(app, "TextPrimary", theme.TextPrimary, duration, easing);
            AnimateColor(app, "TextSecondary", theme.TextSecondary, duration, easing);
            AnimateColor(app, "Accent", theme.Accent, duration, easing);
            AnimateColor(app, "Border", theme.Border, duration, easing);
            AnimateColor(app, "Hover", theme.Hover, duration, easing);

            var window = app.MainWindow;
            if (window != null)
            {
                var bgColor = new SolidColorBrush(theme.BgPrimary);
                bgColor.Freeze();
                window.Background = bgColor;
            }

            Settings.Default.CurrentTheme = themeId;
            Settings.Default.Save();
        }

        private static void AnimateColor(Application app, string key, Color target,
            TimeSpan duration, IEasingFunction easing)
        {
            try
            {
                if (!app.Resources.Contains(key)) return;
                if (app.Resources[key] is not SolidColorBrush) return;

                var fromColor = ((SolidColorBrush)app.Resources[key]).Color;

                if (duration.TotalMilliseconds == 0)
                {
                    var finalBrush = new SolidColorBrush(target);
                    finalBrush.Freeze();
                    app.Resources[key] = finalBrush;
                    return;
                }

                var animBrush = new SolidColorBrush(fromColor);
                app.Resources[key] = animBrush;

                var animation = new ColorAnimation
                {
                    To = target,
                    Duration = new Duration(duration),
                    EasingFunction = easing
                };

                animBrush.BeginAnimation(SolidColorBrush.ColorProperty, animation);
            }
            catch
            {
                var fallback = new SolidColorBrush(target);
                fallback.Freeze();
                try { app.Resources[key] = fallback; } catch { }
            }
        }

        private static Color ColorFromHex(string hex)
        {
            return (Color)ColorConverter.ConvertFromString(hex);
        }
    }
}
