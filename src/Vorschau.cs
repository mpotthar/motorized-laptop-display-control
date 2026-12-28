// Erzeugt die Bilder für die Anleitung: erfundene Beispieldaten, kein Gerät, nichts vom Bildschirm des Nutzers.
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

static class Vorschau
{
    const double Schaerfe = 1.5;

    public static void Bilder(Application wpf, string ordner)
    {
        Directory.CreateDirectory(ordner);
        new Favorit { Nr = 1, X = 0, Y = 110, Name = Sprache.T("Schreibtisch") }.Schreibe();
        new Favorit { Nr = 2, X = 45, Y = 120, Name = Sprache.T("Besprechung") }.Schreibe();
        new Favorit { Nr = 3, X = -30, Y = 115, Name = Sprache.T("Sofa") }.Schreibe();
        foreach (var thema in new[] { "dunkel", "hell" })
        {
            Stil.Fest = thema;
            Stil.Farben(wpf.Resources, thema == "dunkel");
            var app = new Anwendung(wpf);
            app.Steuerung.Bekannt = true;
            app.Steuerung.X = 15;
            app.Steuerung.Y = 111;

            var haupt = new Hauptfenster(app);
            Abseits(haupt.W);
            foreach (var seite in new[] { "steuerung", "favoriten", "tasten", "schutz", "einstellungen", "info" })
            {
                haupt.Seite(seite);
                app.Steuerung.Ruhe();
                Aufnehmen((FrameworkElement)haupt.W.Content, "Display", "Grund", Path.Combine(ordner, seite + "-" + thema + ".png"));
            }

            haupt.Seite("steuerung");
            haupt.W.Width = 560;
            haupt.W.Height = 820;
            Einst.Setze("gesperrt", true);
            app.Steuerung.Ruhe();
            Aufnehmen((FrameworkElement)haupt.W.Content, "Display", "Grund", Path.Combine(ordner, "schmal-" + thema + ".png"));
            Einst.Setze("gesperrt", false);

            var schnell = new Schnellfenster(app);
            Abseits(schnell.W);
            schnell.Zeige();
            Aufnehmen((FrameworkElement)schnell.W.Content, null, "Fluegrund", Path.Combine(ordner, "schnellfenster-" + thema + ".png"));
            app.Steuerung.Melde(Sprache.T("Zum Zuklappen noch einmal auslösen"), Ton.Achtung);
            Aufnehmen((FrameworkElement)schnell.W.Content, null, "Fluegrund", Path.Combine(ordner, "schnellfenster-meldung-" + thema + ".png"));

            var setup = Einrichtung.Fenster(true, null, null, null);
            Abseits(setup);
            Aufnehmen((FrameworkElement)setup.Content, Sprache.T("Display installieren"), "Grund", Path.Combine(ordner, "installation-" + thema + ".png"));
            app.Beendet = true;
            setup.Close();
            schnell.W.Close();
            haupt.W.Close();
        }
    }

    static void Abseits(Window w)
    {
        w.WindowStartupLocation = WindowStartupLocation.Manual;
        w.Left = w.Top = -9000;
        w.ShowActivated = false;
        w.ShowInTaskbar = false;
        w.Show();
    }

    static void Aufnehmen(FrameworkElement inhalt, string titel, string grund, string datei)
    {
        inhalt.Dispatcher.Invoke(new Action(() => { }), DispatcherPriority.ApplicationIdle); // fertig anordnen lassen
        double b = inhalt.ActualWidth, h = inhalt.ActualHeight, leiste = titel != null ? 32 : 0, rand = 24;
        var bild = new RenderTargetBitmap((int)(b * Schaerfe), (int)(h * Schaerfe), 96 * Schaerfe, 96 * Schaerfe, PixelFormats.Pbgra32);
        bild.Render(inhalt);

        // Rahmen und Titelleiste zeichnet sonst Windows. Hier stehen sie nur, damit das Bild vollständig aussieht.
        var innen = new DockPanel();
        if (titel != null)
        {
            var kopf = new DockPanel { Height = leiste };
            var zeichen = new TextBlock { Text = titel == "Display" ? "\uE921      \uE922      \uE8BB" : "\uE8BB", FontFamily = (FontFamily)inhalt.FindResource("Symbole"), FontSize = 10, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 18, 0), Foreground = (Brush)inhalt.FindResource("Text") };
            DockPanel.SetDock(zeichen, Dock.Right);
            kopf.Children.Add(zeichen);
            kopf.Children.Add(new TextBlock { Text = titel, FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"), FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0), Foreground = (Brush)inhalt.FindResource("Text") });
            DockPanel.SetDock(kopf, Dock.Top);
            innen.Children.Add(kopf);
        }

        innen.Children.Add(new Border { Width = b, Height = h, CornerRadius = new CornerRadius(titel != null ? 0 : 8, titel != null ? 0 : 8, 8, 8), Background = new ImageBrush(bild) });
        var flaeche = new Border { CornerRadius = new CornerRadius(8), Background = (Brush)inhalt.FindResource(grund), Child = innen };
        var kante = new Border { CornerRadius = new CornerRadius(9), BorderThickness = new Thickness(1), BorderBrush = (Brush)inhalt.FindResource("MenueKante"), Child = flaeche, Margin = new Thickness(rand), Effect = new DropShadowEffect { BlurRadius = 22, ShadowDepth = 4, Direction = 270, Opacity = 0.35 } };
        var ganz = new Border { Child = kante };
        ganz.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        ganz.Arrange(new Rect(ganz.DesiredSize));
        ganz.UpdateLayout();
        var fertig = new RenderTargetBitmap((int)(ganz.ActualWidth * Schaerfe), (int)(ganz.ActualHeight * Schaerfe), 96 * Schaerfe, 96 * Schaerfe, PixelFormats.Pbgra32);
        fertig.Render(ganz);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(fertig));
        using (var s = File.Create(datei))
            png.Save(s);
    }
}
