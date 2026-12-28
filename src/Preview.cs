// Creates the images for the documentation: invented sample data, no device, nothing from the user's screen.
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

static class Preview
{
    const double RenderScale = 1.5;

    public static void RenderAll(Application wpf, string folder)
    {
        Directory.CreateDirectory(folder);
        new Favorite { Number = 1, X = 0, Y = 110, Name = Language.T("Desk") }.Write();
        new Favorite { Number = 2, X = 45, Y = 120, Name = Language.T("Meeting") }.Write();
        new Favorite { Number = 3, X = -30, Y = 115, Name = Language.T("Sofa") }.Write();
        foreach (var theme in new[] { "dark", "light" })
        {
            Theme.Forced = theme;
            Theme.ApplyColors(wpf.Resources, theme == "dark");
            var app = new AppHost(wpf);
            app.Controller.Known = true;
            app.Controller.X = 15;
            app.Controller.Y = 111;

            var main = new MainWindow(app);
            Offscreen(main.W);
            foreach (var page in new[] { "control", "favorites", "hotkeys", "protection", "settings", "about" })
            {
                main.ShowPage(page);
                app.Controller.Idle();
                Capture((FrameworkElement)main.W.Content, "Display", "Base", Path.Combine(folder, page + "-" + theme + ".png"));
            }

            main.ShowPage("control");
            main.W.Width = 560;
            main.W.Height = 820;
            Settings.Set("locked", true);
            app.Controller.Idle();
            Capture((FrameworkElement)main.W.Content, "Display", "Base", Path.Combine(folder, "narrow-" + theme + ".png"));
            Settings.Set("locked", false);

            var quick = new QuickPanel(app);
            Offscreen(quick.W);
            quick.ShowNow();
            Capture((FrameworkElement)quick.W.Content, null, "PanelBase", Path.Combine(folder, "quickpanel-" + theme + ".png"));
            app.Controller.Report(Language.T("Trigger again to close"), Tone.Warning);
            Capture((FrameworkElement)quick.W.Content, null, "PanelBase", Path.Combine(folder, "quickpanel-message-" + theme + ".png"));

            var setup = Installer.CreateWindow(true, null, null, null);
            Offscreen(setup);
            Capture((FrameworkElement)setup.Content, Language.T("Install Display"), "Base", Path.Combine(folder, "install-" + theme + ".png"));
            app.Quitting = true;
            setup.Close();
            quick.W.Close();
            main.W.Close();
        }
    }

    static void Offscreen(Window w)
    {
        w.WindowStartupLocation = WindowStartupLocation.Manual;
        w.Left = w.Top = -9000;
        w.ShowActivated = false;
        w.ShowInTaskbar = false;
        w.Show();
    }

    static void Capture(FrameworkElement content, string title, string background, string file)
    {
        content.Dispatcher.Invoke(new Action(() => { }), DispatcherPriority.ApplicationIdle); // let the layout finish
        double b = content.ActualWidth, h = content.ActualHeight, messageBar = title != null ? 32 : 0, margin = 24;
        var bitmap = new RenderTargetBitmap((int)(b * RenderScale), (int)(h * RenderScale), 96 * RenderScale, 96 * RenderScale, PixelFormats.Pbgra32);
        bitmap.Render(content);

        // Frame and title bar are normally drawn by Windows. They are only here to make the image look complete.
        var inner = new DockPanel();
        if (title != null)
        {
            var header = new DockPanel { Height = messageBar };
            var glyph = new TextBlock { Text = title == "Display" ? "\uE921      \uE922      \uE8BB" : "\uE8BB", FontFamily = (FontFamily)content.FindResource("IconFont"), FontSize = 10, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 18, 0), Foreground = (Brush)content.FindResource("Text") };
            DockPanel.SetDock(glyph, Dock.Right);
            header.Children.Add(glyph);
            header.Children.Add(new TextBlock { Text = title, FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"), FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0), Foreground = (Brush)content.FindResource("Text") });
            DockPanel.SetDock(header, Dock.Top);
            inner.Children.Add(header);
        }

        inner.Children.Add(new Border { Width = b, Height = h, CornerRadius = new CornerRadius(title != null ? 0 : 8, title != null ? 0 : 8, 8, 8), Background = new ImageBrush(bitmap) });
        var surface = new Border { CornerRadius = new CornerRadius(8), Background = (Brush)content.FindResource(background), Child = inner };
        var edge = new Border { CornerRadius = new CornerRadius(9), BorderThickness = new Thickness(1), BorderBrush = (Brush)content.FindResource("MenuEdge"), Child = surface, Margin = new Thickness(margin), Effect = new DropShadowEffect { BlurRadius = 22, ShadowDepth = 4, Direction = 270, Opacity = 0.35 } };
        var full = new Border { Child = edge };
        full.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        full.Arrange(new Rect(full.DesiredSize));
        full.UpdateLayout();
        var done = new RenderTargetBitmap((int)(full.ActualWidth * RenderScale), (int)(full.ActualHeight * RenderScale), 96 * RenderScale, 96 * RenderScale, PixelFormats.Pbgra32);
        done.Render(full);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(done));
        using (var s = File.Create(file))
            png.Save(s);
    }
}
