using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GPN600_001_Testtool.Modules
{
    /// <summary>
    /// Small helpers for building module views in code (modules render their own UI
    /// programmatically rather than via per-module XAML — keeps each module a single
    /// build-time-gated .cs file). Styling is intentionally plain; the shared chrome
    /// (MainWindow) owns the theme, connection bar and log grid.
    /// </summary>
    internal static class ModuleUi
    {
        public static readonly FontFamily Mono = new FontFamily("Consolas");

        public static StackPanel Panel()
            => new StackPanel { Margin = new Thickness(14) };

        public static UIElement Header(string text, string specRef)
        {
            var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            sp.Children.Add(new TextBlock { Text = text, FontWeight = FontWeights.SemiBold, FontSize = 15 });
            if (!string.IsNullOrEmpty(specRef))
                sp.Children.Add(new TextBlock { Text = specRef, Foreground = Brushes.Gray, FontSize = 11 });
            return sp;
        }

        public static TextBlock Label(string text)
            => new TextBlock { Text = text, Margin = new Thickness(0, 6, 0, 2) };

        public static TextBox Input(string defaultValue = null, bool mono = true)
            => new TextBox
            {
                Text = defaultValue ?? string.Empty,
                Padding = new Thickness(6),
                FontFamily = mono ? Mono : SystemFonts.MessageFontFamily,
                MinWidth = 360,
                HorizontalAlignment = HorizontalAlignment.Left
            };

        public static Button PrimaryButton(string text, RoutedEventHandler onClick)
        {
            var b = new Button
            {
                Content = text,
                Padding = new Thickness(16, 6, 16, 6),
                Margin = new Thickness(0, 10, 8, 0),
                HorizontalAlignment = HorizontalAlignment.Left,
                IsEnabled = false
            };
            b.Click += onClick;
            return b;
        }

        public static TextBox Output()
            => new TextBox
            {
                IsReadOnly = true,
                MinHeight = 90,
                Margin = new Thickness(0, 10, 0, 0),
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                FontFamily = Mono
            };

        public static UserControl Scroll(UIElement content)
            => new UserControl
            {
                Content = new ScrollViewer
                {
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    Content = content
                }
            };
    }
}
