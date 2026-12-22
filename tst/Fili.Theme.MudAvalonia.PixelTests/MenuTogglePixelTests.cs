using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Xunit;

namespace Fili.Theme.MudAvalonia.PixelTests;

/// <summary>
/// Checkable menu rows, pixel for pixel, in every variant: ToggleType CheckBox and Radio, checked
/// and unchecked, in a list with icons and in one without, and a disabled checked row. A row's
/// mark is at its end and its icon keeps its column, so a radio list with icons shows its choice;
/// in 1.2.1 a checked row looked exactly like an unchecked one.
///
/// <para>
/// The rows are laid out in the window itself rather than in an open menu: a menu's rows live in
/// a popup, which a capture of the window does not draw. They are the same <c>MenuItem</c>s,
/// themed by type, on the dropdown's surface.
/// </para>
///
/// <para>
/// Accepting a change and the Windows-only rule are <see cref="BaselineTests"/>':
/// <c>FILI_PIXEL_BASELINES=accept</c> rewrites the PNGs beside this file.
/// </para>
/// </summary>
public class MenuTogglePixelTests
{
    // Filled.Edit, a stand-in for an item's own icon.
    private const string IconGlyph = "M3 17.25V21h3.75L17.81 9.94l-3.75-3.75L3 17.25zM20.71 7.04c.39-.39.39-1.02 0-1.41l-2.34-2.34c-.39-.39-1.02-.39-1.41 0l-1.83 1.83 3.75 3.75 1.83-1.83z";

    public static TheoryData<string> Variants => ["Light", "Dark", "HighContrast"];

    [Theory]
    [MemberData(nameof(Variants))]
    public Task CheckableRowsMatchTheirBaseline(string name)
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Skip("The pixel baselines are Windows' Skia rendering; text rasterises differently on "
                + RuntimeInformation.OSDescription + ", so the comparison runs on Windows only.");
        }

        return UiThread.RunAsync(() => Compare(name));
    }

    private static MenuItem Row(string header, MenuItemToggleType type, bool isChecked, bool icon, string? group = null, bool enabled = true) => new()
    {
        Header = header,
        ToggleType = type,
        IsChecked = isChecked,
        GroupName = group,
        IsEnabled = enabled,
        Icon = icon ? new PathIcon { Data = Geometry.Parse(IconGlyph), Width = 24, Height = 24 } : null,
    };

    private static Border Sheet(params MenuItem[] rows)
    {
        var list = new StackPanel();
        foreach (var row in rows)
        {
            list.Children.Add(row);
        }

        return new Border
        {
            Child = list,
            Width = 300,
            Padding = new Thickness(0, 4),
            Margin = new Thickness(16),
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top,
            [!Border.BackgroundProperty] = new DynamicResourceExtension("FiliSurfaceBrush"),
        };
    }

    private static void Compare(string name)
    {
        var variant = name switch
        {
            "Light" => ThemeVariant.Light,
            "Dark" => ThemeVariant.Dark,
            _ => FiliThemeVariants.HighContrast,
        };

        var withIcons = Sheet(
            Row("Wrap lines", MenuItemToggleType.CheckBox, true, icon: true),
            Row("Show grid", MenuItemToggleType.CheckBox, false, icon: true),
            Row("Light", MenuItemToggleType.Radio, true, icon: true, group: "theme"),
            Row("Dark", MenuItemToggleType.Radio, false, icon: true, group: "theme"),
            Row("Locked", MenuItemToggleType.Radio, true, icon: true, group: "locked", enabled: false));
        var withoutIcons = Sheet(
            Row("Ruler", MenuItemToggleType.CheckBox, true, icon: false),
            Row("Minimap", MenuItemToggleType.CheckBox, false, icon: false),
            Row("Small", MenuItemToggleType.Radio, true, icon: false, group: "size"),
            Row("Large", MenuItemToggleType.Radio, false, icon: false, group: "size"),
            Row("Locked", MenuItemToggleType.CheckBox, true, icon: false, enabled: false));

        var window = new Window
        {
            RequestedThemeVariant = variant,
            Content = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Children = { withIcons, withoutIcons } },
            Width = 664,
            SizeToContent = SizeToContent.Height,
            [!Window.BackgroundProperty] = new DynamicResourceExtension("FiliBackgroundGrayBrush"),
        };

        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var size = new PixelSize((int)Math.Ceiling(window.Bounds.Width), (int)Math.Ceiling(window.Bounds.Height));
            using var bitmap = new RenderTargetBitmap(size, new Vector(96, 96));
            bitmap.Render(window);

            var file = $"menu-toggle-{name}.png".ToLowerInvariant();
            var baselinePath = Path.Combine(Baselines.Directory, file);
            if (string.Equals(Environment.GetEnvironmentVariable("FILI_PIXEL_BASELINES"), "accept", StringComparison.OrdinalIgnoreCase))
            {
                Frames.Save(bitmap, baselinePath);
                return;
            }

            Assert.True(File.Exists(baselinePath), $"No baseline {file}. Create it with FILI_PIXEL_BASELINES=accept and review the PNG.");

            var actual = Frames.Read(bitmap);
            using var baselineBitmap = new Bitmap(baselinePath);
            var baseline = Frames.Read(baselineBitmap);
            var diffDirectory = Environment.GetEnvironmentVariable("FILI_PIXEL_DIFF_DIR") is { Length: > 0 } configured
                ? configured
                : Path.Combine(Path.GetTempPath(), "fili-pixel-diff");
            var actualPath = Path.Combine(diffDirectory, file.Replace(".png", "-actual.png"));
            var diffPath = Path.Combine(diffDirectory, file.Replace(".png", "-diff.png"));

            if (actual.Size != baseline.Size)
            {
                Directory.CreateDirectory(diffDirectory);
                Frames.Save(bitmap, actualPath);
                Assert.Fail($"{file} rendered {actual.Size} against a baseline of {baseline.Size}. rendered: {actualPath}");
            }

            var comparison = Frames.Compare(actual, baseline, []);
            if (!comparison.Matches)
            {
                Directory.CreateDirectory(diffDirectory);
                Frames.Save(bitmap, actualPath);
                Frames.WriteDiff(diffPath, actual, baseline, []);
                Assert.Fail($"{file}: {comparison.Differing:N0} pixels differ, the largest by {comparison.MaxDelta}, first at {comparison.First}. rendered: {actualPath} diff: {diffPath}");
            }
        }
        finally
        {
            window.Close();
        }
    }
}
