using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using Xunit;

namespace Fili.Theme.MudAvalonia.UnitTests;

/// <summary>
/// A control flush with the edge of the scroll viewer round it keeps its whole focus ring while
/// nothing is scrolled past that edge. The ring is clipped to the viewport (FocusRing.Clip), so a
/// first row or a control against the viewport's side lost every stroke but the far one: an open
/// select's first option in 1.2.4, a nav menu's first link in 1.2.5, both found by an adopting app.
/// </summary>
public class FlushFocusRingTests
{
    public static TheoryData<string> Cases => ["nav tree", "tree", "list", "tabs", "buttons"];

    [Theory]
    [MemberData(nameof(Cases))]
    public Task AFlushControlKeepsItsWholeRing(string name) => UiThread.RunAsync(() =>
    {
        var (content, focused) = Build(name);
        var window = new Window { Width = 320, Height = 240, Content = content };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            focused().Focus(NavigationMethod.Tab);
            Dispatcher.UIThread.RunJobs();

            var layer = AdornerLayer.GetAdornerLayer(focused())!;
            var ring = Assert.Single(layer.Children.OfType<Border>());
            var adorned = (Visual)AdornerLayer.GetAdornedElement(ring)!;
            var whole = new Rect(adorned.Bounds.Size).Inflate(new Thickness(-ring.Margin.Left, -ring.Margin.Top, -ring.Margin.Right, -ring.Margin.Bottom));
            var size = new Rect(whole.Size);
            Assert.True(ring.Clip is null || ring.Clip.Bounds.Contains(size), $"The ring round {adorned.GetType().Name} ({size}) is clipped to {ring.Clip?.Bounds}.");
        }
        finally
        {
            window.Close();
        }
    });

    /// <summary>
    /// A field below the viewport, focused by Tab, is brought into view far enough for its ring:
    /// brought only to its own bounds it sat flush with the viewport's lower edge, more content
    /// below, and the clip took the ring's bottom stroke, found by an adopting app.
    /// </summary>
    [Theory]
    [InlineData("text box")]
    [InlineData("button")]
    public Task AFieldTabbedIntoViewShowsItsWholeRing(string kind) => UiThread.RunAsync(() =>
    {
        var fields = new StackPanel { Margin = new Thickness(24, 0), Spacing = 16 };
        for (var i = 1; i <= 12; i++)
        {
            fields.Children.Add(kind == "button"
                ? new Button { Content = $"Field {i}", Width = 200, Height = 48 }
                : new TextBox { Text = $"Field {i}", Width = 200 });
        }

        var window = new Window { Width = 320, Height = 240, Content = new ScrollViewer { Content = fields } };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var field = (Control)fields.Children[6];
            field.Focus(NavigationMethod.Tab);
            Dispatcher.UIThread.RunJobs();
            Dispatcher.UIThread.RunJobs();

            var ring = Assert.Single(AdornerLayer.GetAdornerLayer(field)!.Children.OfType<Border>());
            var size = new Rect(field.Bounds.Size).Inflate(new Thickness(-ring.Margin.Left, -ring.Margin.Top, -ring.Margin.Right, -ring.Margin.Bottom));
            var whole = new Rect(size.Size);
            Assert.True(ring.Clip is null || ring.Clip.Bounds.Contains(whole), $"The ring round the field ({whole}) is clipped to {ring.Clip?.Bounds}.");
        }
        finally
        {
            window.Close();
        }
    });

    public static TheoryData<string> Rows => ["nav tree", "tree", "list", "list-item"];

    /// <summary>
    /// A row takes its ring inside its edge, so a row scrolled part way still shows its ring on the
    /// sides, and a ring cannot spill onto the next row (FocusRing.IsRow).
    /// </summary>
    [Theory]
    [MemberData(nameof(Rows))]
    public Task ARowsRingSitsInsideIt(string name) => UiThread.RunAsync(() =>
    {
        var (content, focused) = Build(name);
        var window = new Window { Width = 320, Height = 240, Content = content };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            focused().Focus(NavigationMethod.Tab);
            Dispatcher.UIThread.RunJobs();

            var ring = Assert.Single(AdornerLayer.GetAdornerLayer(focused())!.Children.OfType<Border>());
            Assert.Equal(default, ring.Margin);
        }
        finally
        {
            window.Close();
        }
    });

    private static (Control Content, Func<InputElement> Focused) Build(string name)
    {
        switch (name)
        {
            case "nav tree":
            case "tree":
            {
                var tree = new TreeView { Items = { new TreeViewItem { Header = "Home" }, new TreeViewItem { Header = "Settings" } } };
                if (name == "nav tree")
                {
                    tree.Classes.Add("nav");
                }

                return (tree, () => (TreeViewItem)tree.Items[0]!);
            }

            case "list":
            {
                var list = new ListBox { Items = { "Challenge", "Duel", "Practice" } };
                return (list, () => (InputElement)list.ContainerFromIndex(0)!);
            }

            case "tabs":
            {
                var tabs = new TabControl { Items = { new TabItem { Header = "One" }, new TabItem { Header = "Two" } } };
                return (tabs, () => (TabItem)tabs.Items[0]!);
            }

            case "list-item":
            {
                // MudListItem, away from every edge, so only its being a row moves the ring in.
                var row = new Button { Content = "Where to?", Classes = { "list-item" } };
                return (new StackPanel { Margin = new Thickness(24), Children = { row } }, () => row);
            }

            default:
            {
                var first = new Button { Content = "First", HorizontalAlignment = HorizontalAlignment.Stretch };
                var panel = new StackPanel { Children = { first, new Button { Content = "Second" } } };
                return (new ScrollViewer { Content = panel }, () => first);
            }
        }
    }
}
