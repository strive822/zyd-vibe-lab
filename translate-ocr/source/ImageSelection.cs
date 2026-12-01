using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TranslateOcr;

internal sealed record OcrGlyph(string Text, float[] Quad);
internal sealed record OcrLine(OcrGlyph[] Glyphs);

public sealed class ImageSelection : FrameworkElement
{
    private static readonly Brush Highlight = new SolidColorBrush(Color.FromArgb(110, 37, 132, 211));
    private readonly List<(string Text, Point[] Quad, StreamGeometry? Outline)> glyphs = [];
    private BitmapSource? bitmap;
    private int anchor = -1;
    private int active = -1;

    public event EventHandler? SelectionChanged;
    public bool HasSelection => anchor >= 0 && active >= 0;

    public string SelectedText => HasSelection
        ? string.Concat(glyphs.Skip(Math.Min(anchor, active)).Take(Math.Abs(anchor - active) + 1)
            .Select(glyph => glyph.Text))
        : "";

    internal void SetImage(BitmapSource? image)
    {
        bitmap = image;
        SetText([], 1, 1);
    }

    internal void SetText(OcrLine[] lines, double scaleX, double scaleY)
    {
        if (IsMouseCaptured)
            ReleaseMouseCapture();
        glyphs.Clear();
        foreach (var line in lines)
        {
            if (glyphs.Count > 0)
                glyphs.Add((Environment.NewLine, [], null));
            foreach (var glyph in line.Glyphs)
            {
                var q = glyph.Quad;
                Point[] quad = [new(q[0] * scaleX, q[1] * scaleY), new(q[2] * scaleX, q[3] * scaleY),
                    new(q[4] * scaleX, q[5] * scaleY), new(q[6] * scaleX, q[7] * scaleY)];
                var outline = new StreamGeometry();
                using (var context = outline.Open())
                {
                    context.BeginFigure(quad[0], true, true);
                    context.PolyLineTo(quad[1..], true, false);
                }
                outline.Freeze();
                glyphs.Add((glyph.Text, quad, outline));
            }
        }
        anchor = active = -1;
        NotifySelectionChanged();
    }

    private Rect ImageBounds()
    {
        if (bitmap == null || ActualWidth <= 0 || ActualHeight <= 0)
            return Rect.Empty;
        double scale = Math.Min(ActualWidth / bitmap.PixelWidth, ActualHeight / bitmap.PixelHeight);
        double width = bitmap.PixelWidth * scale, height = bitmap.PixelHeight * scale;
        return new((ActualWidth - width) / 2, (ActualHeight - height) / 2, width, height);
    }

    protected override void OnRender(DrawingContext drawing)
    {
        base.OnRender(drawing);
        drawing.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        var bounds = ImageBounds();
        if (bitmap == null || bounds.IsEmpty)
            return;
        drawing.DrawImage(bitmap, bounds);
        if (!HasSelection)
            return;
        drawing.PushTransform(new MatrixTransform(bounds.Width / bitmap.PixelWidth, 0, 0,
            bounds.Height / bitmap.PixelHeight, bounds.X, bounds.Y));
        for (int index = Math.Min(anchor, active); index <= Math.Max(anchor, active); index++)
        {
            if (glyphs[index].Outline is { } outline)
                drawing.DrawGeometry(Highlight, null, outline);
        }
        drawing.Pop();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        Focus();
        anchor = active = FindGlyph(e.GetPosition(this), dragging: false);
        if (HasSelection)
            CaptureMouse();
        NotifySelectionChanged();
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed)
            ExtendSelection(e.GetPosition(this));
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (!IsMouseCaptured)
            return;
        ExtendSelection(e.GetPosition(this));
        ReleaseMouseCapture();
        e.Handled = true;
    }

    private void ExtendSelection(Point position)
    {
        int index = FindGlyph(position, dragging: true);
        if (index >= 0 && index != active)
        {
            active = index;
            NotifySelectionChanged();
        }
    }

    private int FindGlyph(Point point, bool dragging)
    {
        var bounds = ImageBounds();
        if (bitmap == null || bounds.IsEmpty || (!dragging && !bounds.Contains(point)))
            return -1;
        var pixel = new Point((point.X - bounds.X) * bitmap.PixelWidth / bounds.Width,
            (point.Y - bounds.Y) * bitmap.PixelHeight / bounds.Height);
        int nearest = -1;
        double best = double.PositiveInfinity;
        for (int i = 0; i < glyphs.Count; i++)
        {
            var glyph = glyphs[i];
            if (glyph.Outline == null)
                continue;
            if (glyph.Outline.FillContains(pixel))
                return i;
            var r = glyph.Outline.Bounds;
            double dx = Math.Max(0, Math.Max(r.Left - pixel.X, pixel.X - r.Right));
            double dy = Math.Max(0, Math.Max(r.Top - pixel.Y, pixel.Y - r.Bottom));
            if (!dragging && (dx > 8 * bitmap.PixelWidth / bounds.Width || dy > 4 * bitmap.PixelHeight / bounds.Height))
                continue;
            double distance = dx * dx + 4 * dy * dy;
            if (distance < best)
            {
                nearest = i;
                best = distance;
            }
        }
        return nearest;
    }

    private void NotifySelectionChanged()
    {
        InvalidateVisual();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }
}
