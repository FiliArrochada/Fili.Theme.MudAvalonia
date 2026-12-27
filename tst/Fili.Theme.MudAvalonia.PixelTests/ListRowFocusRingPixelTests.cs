using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;

namespace Fili.Theme.MudAvalonia.PixelTests;

/// <summary>
/// An open select's rows draw their whole focus ring, the first row's included. The ring sat
/// outside the row, and a row is flush with the sides of its list's viewport and the first one
/// with its top too, so clipping the ring to the viewport left the first row only its bottom
/// stroke, found by an adopting app.
///
/// <para>
/// Read from the popup's frame rather than against a baseline: on each side of the row, across
/// its edge, the ring's outer stroke has to show. Windows only, as the baselines are.
/// </para>
/// </summary>
public class ListRowFocusRingPixelTests
{
    public static TheoryData<string> Variants => ["Light", "Dark", "HighContrast"];

    [Theory]
    [MemberData(nameof(Variants))]
    public Task AnOpenSelectsFirstRowDrawsItsWholeRing(string name)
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

        var select = new ComboBox
        {
            Width = 240,
            PlaceholderText = "Mode",
            ItemsSource = new[] { "Challenge", "Duel", "Practice", "Survival" },
        };
        // Reduced motion, so the popup is opaque from its first frame: its opening fade never
        // finishes headless, where nothing asks for another frame, and the rows would sit on a
        // blend of the window and the popup's surface.
        var window = new Window
        {
            RequestedThemeVariant = variant,
            Width = 320,
            Height = 400,
            Content = new StackPanel { Margin = new Thickness(24), Children = { select } },
            Resources = { ["FiliReducedMotion"] = true },
        };

        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            select.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();

            var first = (ComboBoxItem)select.ContainerFromIndex(0)!;
            var second = (ComboBoxItem)select.ContainerFromIndex(1)!;

            // A directional move onto the first row, as a gamepad or the arrow keys make it.
            second.Focus(NavigationMethod.Directional);
            Dispatcher.UIThread.RunJobs();
            first.Focus(NavigationMethod.Directional);
            Dispatcher.UIThread.RunJobs();
            Assert.True(first.IsFocused);
            Assert.NotNull(AdornerLayer.GetAdornerLayer(first)!.Children.OfType<Border>().SingleOrDefault());

            // Headless, a popup is drawn in its window's overlay layer; elsewhere in a root of its own.
            var popup = TopLevel.GetTopLevel(first)!;
            var size = new PixelSize((int)Math.Ceiling(popup.Bounds.Width), (int)Math.Ceiling(popup.Bounds.Height));
            using var bitmap = new RenderTargetBitmap(size, new Vector(96, 96));
            bitmap.Render(popup);
            var pixels = Frames.Read(bitmap);
            Color At(int x, int y)
            {
                var i = (y * pixels.Stride) + (x * 4);
                return Color.FromRgb(pixels.Bytes[i + 2], pixels.Bytes[i + 1], pixels.Bytes[i]);
            }

            // The outer stroke is text-primary, translucent in some variants, over the popup's
            // surface or the row's tint: near either is the stroke.
            Color Resource(string key)
            {
                Assert.True(Application.Current!.TryFindResource(key, variant, out var value));
                return (Color)value!;
            }

            var text = Resource("FiliTextPrimaryColor");
            var surface = Resource("FiliSurfaceColor");
            var alpha = text.A / 255d;
            byte Mix(byte over, byte under) => (byte)Math.Round((alpha * over) + ((1 - alpha) * under));
            var stroke = Color.FromRgb(Mix(text.R, surface.R), Mix(text.G, surface.G), Mix(text.B, surface.B));
            static bool Near(Color a, Color b) =>
                Math.Abs(a.R - b.R) <= 16 && Math.Abs(a.G - b.G) <= 16 && Math.Abs(a.B - b.B) <= 16;

            var origin = first.TranslatePoint(default, popup)!.Value;
            var (left, top) = ((int)Math.Round(origin.X), (int)Math.Round(origin.Y));
            var (right, bottom) = (left + (int)Math.Round(first.Bounds.Width) - 1, top + (int)Math.Round(first.Bounds.Height) - 1);
            var (midX, midY) = ((left + right) / 2, (top + bottom) / 2);

            // Each side, 4px either way of the row's edge: an outer or an inner ring both cross it.
            bool Drawn(int x, int y, int dx, int dy)
            {
                for (var step = -4; step <= 4; step++)
                {
                    var (px, py) = (x + (dx * step), y + (dy * step));
                    if (px >= 0 && py >= 0 && px < size.Width && py < size.Height && Near(At(px, py), stroke))
                    {
                        return true;
                    }
                }

                return false;
            }

            var missing = new List<string>();
            if (!Drawn(midX, top, 0, 1)) missing.Add("top");
            if (!Drawn(midX, bottom, 0, 1)) missing.Add("bottom");
            if (!Drawn(left, midY, 1, 0)) missing.Add("left");
            if (!Drawn(right, midY, 1, 0)) missing.Add("right");
            Assert.True(missing.Count == 0, $"The first row's ring has no {string.Join(", ", missing)} stroke: row {left},{top} to {right},{bottom} in a {size} popup, stroke {stroke}, at the top {At(midX, top)}.");
        }
        finally
        {
            select.IsDropDownOpen = false;
            window.Close();
        }
    }
}
