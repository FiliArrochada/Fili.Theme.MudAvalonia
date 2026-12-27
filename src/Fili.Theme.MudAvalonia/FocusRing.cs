using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Fili.Theme.MudAvalonia;

/// <summary>
/// Whether the focus ring is drawn: the <c>FiliFocusRing</c> token, read by each window's and
/// popup's <c>AdornerLayer</c>, which then draws the ring round whichever control the keyboard
/// focuses (its <c>DefaultFocusAdorner</c>). A control's own <c>FocusAdorner</c> still wins.
/// </summary>
/// <remarks>
/// <para>
/// On in every variant: the state layer's tint, MudBlazor's only focus indicator, is about 1.1:1
/// and a keyboard user loses it. The layer adorns only a control focused by the keyboard, so a
/// click or a touch draws no ring. False in an app's resources turns it off in every variant,
/// leaving MudBlazor's tint alone. The ring uses adjacent text-primary and white strokes so at
/// least one remains visible against light, dark and coloured surfaces.
/// </para>
/// <para>
/// A property on the layer rather than a lookup, because a style can only test a property, and a
/// token rather than a class for the reason <see cref="Motion"/> gives: a popup's layer is in a
/// window of its own.
/// </para>
/// </remarks>
internal sealed class FocusRing
{
    /// <summary>
    /// The inner stroke's width, against the control: 2px of white where a single ring had a
    /// 2px gap. The outer stroke, <see cref="WidthProperty"/>, sits outside it.
    /// </summary>
    private const double Gap = 2;

    private FocusRing()
    {
    }

    static FocusRing()
    {
        AdornerLayer.AdornedElementProperty.Changed.AddClassHandler<Border>((ring, _) =>
        {
            Paint(ring);
            Fit(ring);
            Track(ring);
        });
        WidthProperty.Changed.AddClassHandler<Border>((ring, _) => Fit(ring));
    }

    public static readonly AttachedProperty<bool> ShownProperty =
        AvaloniaProperty.RegisterAttached<FocusRing, AdornerLayer, bool>("Shown");

    /// <summary>
    /// Set on the ring: its corners follow the control it frames, each the control's own radius
    /// plus the ring's outset (<see cref="Gap"/> plus <see cref="WidthProperty"/>), so the ring
    /// runs parallel to a pill, a circle or a square. XAML cannot say this: the adorned element
    /// is a <c>Visual</c>, and only some visuals have a corner radius. The ring is built afresh
    /// each time a control takes keyboard focus.
    /// </summary>
    public static readonly AttachedProperty<bool> FollowsProperty =
        AvaloniaProperty.RegisterAttached<FocusRing, Border, bool>("Follows");

    /// <summary>
    /// The outer stroke's width, <c>FiliFocusRingThickness</c>: it sets the ring's
    /// <c>BorderThickness</c> and moves the ring out by as much, so the inner stroke keeps its
    /// 2px. XAML cannot add the two: a margin is not a sum of resources.
    /// </summary>
    public static readonly AttachedProperty<double> WidthProperty =
        AvaloniaProperty.RegisterAttached<FocusRing, Border, double>("Width", Gap);

    public static bool GetShown(AdornerLayer layer) => layer.GetValue(ShownProperty);

    public static void SetShown(AdornerLayer layer, bool value) => layer.SetValue(ShownProperty, value);

    public static bool GetFollows(Border ring) => ring.GetValue(FollowsProperty);

    public static void SetFollows(Border ring, bool value) => ring.SetValue(FollowsProperty, value);

    public static double GetWidth(Border ring) => ring.GetValue(WidthProperty);

    public static void SetWidth(Border ring, double value) => ring.SetValue(WidthProperty, value);

    /// <summary>
    /// The ring's two brushes, looked up from the control it frames rather than from the adorner
    /// layer it sits in: the layer is the window's, so a ring round a control in a
    /// <c>ThemeVariantScope</c> took the window's variant, and a brush set in a container's
    /// resources never reached it. XAML cannot say this: a template's lookups start at the
    /// element they set, which here is the layer's child.
    /// </summary>
    private static void Paint(Border ring)
    {
        if (!GetFollows(ring) || AdornerLayer.GetAdornedElement(ring) is not Control control)
        {
            return;
        }

        ring.Bind(Border.BorderBrushProperty, control.GetResourceObservable("FiliFocusRingBrush"));
        if (ring.Child is Border inner)
        {
            inner.Bind(Border.BorderBrushProperty, control.GetResourceObservable("FiliFocusRingInnerBrush"));
        }
    }

    private static void Fit(Border ring)
    {
        if (!GetFollows(ring))
        {
            return;
        }

        var width = Math.Max(0, GetWidth(ring));
        var control = AdornerLayer.GetAdornedElement(ring);
        var outset = IsRow(control) || Leaves(control, Gap + width) ? 0 : Gap + width;
        ring.BorderThickness = new Thickness(width);
        ring.Margin = new Thickness(-outset);

        var radius = control switch
        {
            TemplatedControl templated => templated.CornerRadius,
            Border border => border.CornerRadius,
            _ => default,
        };
        ring.CornerRadius = new CornerRadius(
            radius.TopLeft + outset, radius.TopRight + outset, radius.BottomRight + outset, radius.BottomLeft + outset);

        // The inner stroke sits inside the outer one's width, so its corners are that much
        // tighter; the outer's own radius would leave a sliver of ground at each corner.
        if (ring.Child is Border inner)
        {
            var outer = ring.CornerRadius;
            inner.CornerRadius = new CornerRadius(
                Math.Max(0, outer.TopLeft - width),
                Math.Max(0, outer.TopRight - width),
                Math.Max(0, outer.BottomRight - width),
                Math.Max(0, outer.BottomLeft - width));
        }

        Clip(ring);
    }

    /// <summary>
    /// A row of a list or a menu takes its ring inside its own edge. A row fills its list's width
    /// and the first one starts at the list's top, flush with the viewport that clips the ring
    /// (<see cref="Clip"/>), so a ring outside it lost every side but the bottom; inside, nothing
    /// of it is cut, and it cannot spill onto the next row. A select's option is a list row; a
    /// tree's row, a nav menu's link among them, is framed through its template's focus target.
    /// </summary>
    private static bool IsRow(Visual? control) =>
        control is ListBoxItem or MenuItem
        || (control is Button button && button.Classes.Contains("list-item"))
        || (control as StyledElement)?.TemplatedParent is ListBoxItem or MenuItem or TreeViewItem;

    /// <summary>
    /// Whether a ring outside the control would run past its window's or popup's edge, where
    /// nothing draws: a control as wide as its window lost both sides of the ring. Such a control
    /// takes the ring inside its edge, worked out again on every layout pass, as a resize can
    /// bring the control off the edge or onto it. Only the window's sides count, and only for a
    /// control wholly between them: a page scrolls up and down, and a control scrolled near the
    /// window's top or bottom would have its ring jump in and out as it went, where the viewport's
    /// clip already does what is needed.
    /// </summary>
    private static bool Leaves(Visual? control, double outset)
    {
        if (control is null || TopLevel.GetTopLevel(control) is not { } top || control.TranslatePoint(default, top) is not { } at)
        {
            return false;
        }

        var (left, right, width) = (at.X, at.X + control.Bounds.Width, top.Bounds.Width);
        var between = left >= -Slack && right <= width + Slack;
        return between && (left - outset < -Slack || right + outset > width + Slack);
    }

    /// <summary>How far, in pixels, a scroll offset may be from an end and still be at it.</summary>
    private const double Slack = 0.5;

    /// <summary>The scroll and layout subscription of a ring, let go when it frames another control or leaves.</summary>
    private static readonly AttachedProperty<IDisposable?> TrackingProperty =
        AvaloniaProperty.RegisterAttached<FocusRing, Border, IDisposable?>("Tracking");

    /// <summary>
    /// Clips the ring again whenever what the control can show of itself moves: a scroll, or a
    /// layout pass that moves the control or a viewport round it.
    /// </summary>
    private static void Track(Border ring)
    {
        ring.GetValue(TrackingProperty)?.Dispose();
        ring.ClearValue(TrackingProperty);
        if (!GetFollows(ring) || AdornerLayer.GetAdornedElement(ring) is not Control control)
        {
            return;
        }

        void Moved(object? sender, EffectiveViewportChangedEventArgs e) => Fit(ring);
        void Left(object? sender, VisualTreeAttachmentEventArgs e)
        {
            ring.GetValue(TrackingProperty)?.Dispose();
            ring.ClearValue(TrackingProperty);
        }

        control.EffectiveViewportChanged += Moved;
        ring.DetachedFromVisualTree += Left;
        ring.SetValue(TrackingProperty, new Unsubscribe(() =>
        {
            control.EffectiveViewportChanged -= Moved;
            ring.DetachedFromVisualTree -= Left;
        }));
        Clip(ring);
        Dispatcher.UIThread.Post(() => Reveal(ring, control), DispatcherPriority.Background);
    }

    /// <summary>
    /// Brings the ring into view, not only its control. Focus scrolls a control just into its
    /// viewport, so one tabbed to from below sat flush with the lower edge, more content beyond,
    /// and the clip took the ring's bottom stroke (<see cref="Clip"/>). Run after the control's
    /// own bring-into-view and a text box's caret, which come first; a ring inside its control,
    /// or one larger than the viewport, asks for nothing, as the latter cannot fit and would only
    /// scroll the control's top into view.
    /// </summary>
    private static void Reveal(Border ring, Control control)
    {
        var outset = -ring.Margin.Left;
        if (outset <= 0 || AdornerLayer.GetAdornedElement(ring) != control || !control.IsKeyboardFocusWithin
            || control.GetVisualAncestors().OfType<ScrollContentPresenter>().FirstOrDefault() is not { } presenter)
        {
            return;
        }

        var whole = new Rect(control.Bounds.Size).Inflate(outset);
        if (whole.Width <= presenter.Viewport.Width && whole.Height <= presenter.Viewport.Height)
        {
            control.BringIntoView(whole);
        }
    }

    /// <summary>
    /// Clips the ring to the viewports of the scrolling regions round its control, so a field
    /// scrolled under a dialog's title draws no ring over the title, while the control's own
    /// bounds leave it alone: the ring sits outside them. The layer's own clip cannot do this:
    /// it clips an adorner to its control, ring and all, which is why the ring turns it off.
    /// The clip is worked out in the control's coordinates, where the ring's place is fixed by
    /// its margin, so it does not wait for the layer to arrange the ring.
    /// </summary>
    private static void Clip(Border ring)
    {
        if (!GetFollows(ring) || AdornerLayer.GetAdornedElement(ring) is not Control control)
        {
            return;
        }

        Rect? visible = null;
        foreach (var presenter in control.GetVisualAncestors().OfType<ScrollContentPresenter>())
        {
            if (presenter.IsVisualAncestorOf(ring) || presenter.TransformToVisual(control) is not { } toControl)
            {
                break;
            }

            // An edge with nothing scrolled past it hides nothing, so it lets the ring out by
            // its outset: a control flush with that edge keeps its whole ring.
            var (offset, extent, size) = (presenter.Offset, presenter.Extent, presenter.Viewport);
            var open = -ring.Margin.Left;
            var viewport = new Rect(presenter.Bounds.Size).Inflate(new Thickness(
                offset.X > Slack ? 0 : open,
                offset.Y > Slack ? 0 : open,
                offset.X + size.Width < extent.Width - Slack ? 0 : open,
                offset.Y + size.Height < extent.Height - Slack ? 0 : open)).TransformToAABB(toControl);
            visible = visible is { } inner ? inner.Intersect(viewport) : viewport;
        }

        if (visible is not { } rect)
        {
            ring.Clip = null;
            return;
        }

        // The ring's top left is its margin out from the control's.
        ring.Clip = new RectangleGeometry(rect.Translate(new Vector(-ring.Margin.Left, -ring.Margin.Top)));
    }

    private sealed class Unsubscribe(Action action) : IDisposable
    {
        public void Dispose() => action();
    }
}
