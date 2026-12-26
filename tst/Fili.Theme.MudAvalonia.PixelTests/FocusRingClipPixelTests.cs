using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Xunit;

namespace Fili.Theme.MudAvalonia.PixelTests;

/// <summary>
/// The focus ring stops where a scrolling region does. A field scrolled half under a dialog's
/// title drew its whole ring, over the title too: the ring sits outside its control, so the layer
/// draws it unclipped, and no scroll viewer round the control clipped it either.
///
/// <para>
/// Read from the frame rather than against a baseline: the title is one flat colour no ring
/// stroke has, so a single pixel of anything else in it is the ring, and inside the viewport the
/// ring's outer stroke is where the control's edge puts it. Windows only, as the baselines are.
/// </para>
/// </summary>
public class FocusRingClipPixelTests
{
    private const double TitleHeight = 64;

    // A flat ground for the title that neither ring stroke has in any variant.
    private static readonly Color Title = Color.FromRgb(0x2E, 0x7D, 0x32);

    public static TheoryData<string> Variants => ["Light", "Dark", "HighContrast"];

    [Theory]
    [MemberData(nameof(Variants))]
    public Task TheRingStopsAtTheViewportsEdge(string name)
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Skip("The pixel tests are Windows' Skia rendering; this one runs where they do, not on "
                + RuntimeInformation.OSDescription + ".");
        }

        return UiThread.RunAsync(() => Check(name));
    }

    private static void Check(string name)
    {
        var variant = name switch
        {
            "Light" => ThemeVariant.Light,
            "Dark" => ThemeVariant.Dark,
            _ => FiliThemeVariants.HighContrast,
        };

        var fields = new StackPanel { Margin = new Thickness(24, 16), Spacing = 16 };
        for (var i = 1; i <= 8; i++)
        {
            fields.Children.Add(new Button { Content = $"Field {i}", Width = 240, Height = 48, Classes = { "outlined" } });
        }

        var focused = (Button)fields.Children[3];
        var scroller = new ScrollViewer { Content = fields };
        var title = new Border { Height = TitleHeight, Background = new SolidColorBrush(Title) };
        DockPanel.SetDock(title, Dock.Top);

        var window = new Window
        {
            RequestedThemeVariant = variant,
            Width = 320,
            Height = 280,
            Content = new DockPanel { Children = { title, scroller } },
            [!Window.BackgroundProperty] = new DynamicResourceExtension("FiliSurfaceBrush"),
        };

        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();

            // Focus first, as focus scrolls the field into view; then scroll it half out above.
            focused.Focus(NavigationMethod.Tab);
            Dispatcher.UIThread.RunJobs();
            Assert.True(focused.IsKeyboardFocusWithin);
            Assert.NotNull(AdornerLayer.GetAdornerLayer(focused)!.Children.OfType<Border>().SingleOrDefault());

            var top = focused.TranslatePoint(default, fields)!.Value.Y;
            scroller.Offset = new Vector(0, top + (focused.Bounds.Height / 2));
            Dispatcher.UIThread.RunJobs();

            var left = focused.TranslatePoint(default, window)!.Value.X;
            Assert.True(focused.TranslatePoint(default, window)!.Value.Y < TitleHeight, $"The field is not under the title: at {focused.TranslatePoint(default, window)}, offset {scroller.Offset} of {scroller.Extent} in {scroller.Viewport}, window {window.Bounds}.");

            var size = new PixelSize((int)Math.Ceiling(window.Bounds.Width), (int)Math.Ceiling(window.Bounds.Height));
            using var bitmap = new RenderTargetBitmap(size, new Vector(96, 96));
            bitmap.Render(window);
            var pixels = Frames.Read(bitmap);

            Color At(int x, int y)
            {
                var i = (y * pixels.Stride) + (x * 4);
                return Color.FromRgb(pixels.Bytes[i + 2], pixels.Bytes[i + 1], pixels.Bytes[i]);
            }

            static bool Near(Color a, Color b) =>
                Math.Abs(a.R - b.R) <= 8 && Math.Abs(a.G - b.G) <= 8 && Math.Abs(a.B - b.B) <= 8;

            // Nothing but the title's ground over the title.
            var stray = 0;
            PixelPoint? first = null;
            for (var y = 0; y < (int)TitleHeight; y++)
            {
                for (var x = 0; x < size.Width; x++)
                {
                    if (At(x, y) != Title)
                    {
                        stray++;
                        first ??= new PixelPoint(x, y);
                    }
                }
            }

            Assert.True(stray == 0, $"{stray} pixels of ring over the title, the first at {first}.");

            // Inside the viewport the ring still draws: its outer stroke, 4px to 2px left of the field.
            // Text-primary is translucent in some variants, so the stroke is it over the surface.
            Assert.True(Application.Current!.TryFindResource("FiliTextPrimaryColor", variant, out var textValue));
            Assert.True(Application.Current!.TryFindResource("FiliSurfaceColor", variant, out var surfaceValue));
            var (text, surface) = ((Color)textValue!, (Color)surfaceValue!);
            var alpha = text.A / 255d;
            byte Mix(byte over, byte under) => (byte)Math.Round((alpha * over) + ((1 - alpha) * under));
            var expected = Color.FromRgb(Mix(text.R, surface.R), Mix(text.G, surface.G), Mix(text.B, surface.B));

            var ring = At((int)Math.Round(left) - 3, (int)TitleHeight + 4);
            Assert.True(Near(expected, ring), $"The ring's outer stroke is missing inside the viewport: {ring} where {expected} was expected.");
        }
        finally
        {
            window.Close();
        }
    }
}
