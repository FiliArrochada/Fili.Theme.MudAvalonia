using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Xunit;

namespace Fili.Theme.MudAvalonia.PixelTests;

/// <summary>
/// A list row as wide as its window draws the sides of its focus ring, inside its edge. Found by an
/// adopting app: a row flush with the window's left and right edges showed its ring's top and
/// bottom strokes, and on each side the row's own fill where a stroke belonged.
///
/// <para>
/// Read from the frame rather than against a baseline: at the row's middle, its outer 2px on each
/// side has to be the ring's outer stroke. Windows only, as the baselines are.
/// </para>
/// </summary>
public class FullWidthRowFocusRingPixelTests
{
    public static TheoryData<string, string> Cases
    {
        get
        {
            var cases = new TheoryData<string, string>();
            foreach (var variant in new[] { "Light", "Dark", "HighContrast" })
            {
                foreach (var row in new[] { "list row", "list-item button", "button" })
                {
                    cases.Add(row, variant);
                }
            }

            return cases;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public Task AFullWidthRowDrawsItsRingsSides(string kind, string name)
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Skip("The pixel tests are Windows' Skia rendering; this one runs where they do, not on "
                + RuntimeInformation.OSDescription + ".");
        }

        return UiThread.RunAsync(() => Check(kind, name));
    }

    private static void Check(string kind, string name)
    {
        var variant = name switch
        {
            "Light" => ThemeVariant.Light,
            "Dark" => ThemeVariant.Dark,
            _ => FiliThemeVariants.HighContrast,
        };

        // Few enough rows to need no scroll bar, which would take the row's right edge in. A row
        // in the middle, so no edge but the window's sides touches it.
        Control content;
        Func<Control> focused;
        if (kind == "list row")
        {
            var list = new ListBox { ItemsSource = Enumerable.Range(1, 6).Select(i => $"Row {i}").ToArray() };
            (content, focused) = (list, () => list.ContainerFromIndex(4)!);
        }
        else
        {
            var rows = new StackPanel { Spacing = 4, Margin = new Thickness(0, 24) };
            for (var i = 1; i <= 6; i++)
            {
                var button = new Button { Content = $"Row {i}", MinHeight = 64, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch };
                if (kind == "list-item button")
                {
                    button.Classes.Add("list-item");
                }

                rows.Children.Add(button);
            }

            (content, focused) = (rows, () => rows.Children[4]);
        }

        var window = new Window
        {
            RequestedThemeVariant = variant,
            Width = 420,
            Height = 480,
            Content = content,
            [!Window.BackgroundProperty] = new Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("FiliSurfaceBrush"),
        };

        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var row = focused();
            row.Focus(NavigationMethod.Tab);
            Dispatcher.UIThread.RunJobs();
            Assert.True(row.IsFocused);
            Assert.NotNull(AdornerLayer.GetAdornerLayer(row)!.Children.OfType<Border>().SingleOrDefault());

            var size = new PixelSize((int)Math.Ceiling(window.Bounds.Width), (int)Math.Ceiling(window.Bounds.Height));
            using var bitmap = new RenderTargetBitmap(size, new Vector(96, 96));
            bitmap.Render(window);
            var pixels = Frames.Read(bitmap);

            Color At(int x, int y)
            {
                var i = (y * pixels.Stride) + (x * 4);
                return Color.FromRgb(pixels.Bytes[i + 2], pixels.Bytes[i + 1], pixels.Bytes[i]);
            }

            Color Resource(string key)
            {
                Assert.True(Application.Current!.TryFindResource(key, variant, out var value));
                return (Color)value!;
            }

            // The outer stroke is text-primary, translucent in some variants, over the row's ground.
            var text = Resource("FiliTextPrimaryColor");
            var origin = row.TranslatePoint(default, window)!.Value;
            var (left, right) = ((int)Math.Round(origin.X), (int)Math.Round(origin.X + row.Bounds.Width) - 1);
            var middle = (int)Math.Round(origin.Y + (row.Bounds.Height / 2));
            Assert.True(left == 0 && right == size.Width - 1, $"The row is not as wide as the window: {left} to {right} in {size}.");

            // The row's ground, clear of its label and of a ring inside its edge.
            var ground = At(left + 12, middle);
            var alpha = text.A / 255d;
            byte Mix(byte over, byte under) => (byte)Math.Round((alpha * over) + ((1 - alpha) * under));
            var stroke = Color.FromRgb(Mix(text.R, ground.R), Mix(text.G, ground.G), Mix(text.B, ground.B));
            static bool Near(Color a, Color b) =>
                Math.Abs(a.R - b.R) <= 16 && Math.Abs(a.G - b.G) <= 16 && Math.Abs(a.B - b.B) <= 16;

            var (atLeft, atRight) = (At(left, middle), At(right, middle));
            Assert.True(Near(atLeft, stroke) && Near(atRight, stroke),
                $"The ring's sides are missing: {atLeft} at the left and {atRight} at the right of row {left} to {right}, where the stroke is {stroke} over {ground}.");
        }
        finally
        {
            window.Close();
        }
    }
}
