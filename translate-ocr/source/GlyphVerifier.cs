using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Sdcb.SimdPaddleOCR;

namespace TranslateOcr;

internal sealed class GlyphVerifier(byte[] pixels, int width, int height)
{
    private const int GridSize = 20;
    private const string Confusables = "0OI1l";
    private static readonly string[] FontNames = ["Consolas", "Arial", "Calibri", "Segoe UI", "Courier New", "Times New Roman"];
    private Dictionary<char, List<Shape>>? templates;

    // OCR supplies the text and location. Recheck only common confusions in code-like
    // lines, and only when there is one independent ink column group per token.
    internal OcrGlyph[] Verify(PaddleOcrDetectionBox bounds, OcrGlyph[] glyphs)
    {
        if (glyphs.Length < 2 || !glyphs.All(glyph => glyph.Text.Length == 1
            && (glyph.Text[0] is >= 'A' and <= 'Z' or >= '0' and <= '9' or 'l' or '-' or '_'))
            || !glyphs.Any(glyph => Confusables.Contains(glyph.Text[0]))
            || !glyphs.Any(glyph => char.IsAsciiDigit(glyph.Text[0])))
            return glyphs;

        double slope = Math.Abs(bounds.Y2 - bounds.Y1) / Math.Max(1, Math.Abs(bounds.X2 - bounds.X1));
        if (slope > 0.06)
            return glyphs;

        int left = Math.Max(0, (int)Math.Floor(Math.Min(bounds.X1, bounds.X4)));
        int right = Math.Min(width, (int)Math.Ceiling(Math.Max(bounds.X2, bounds.X3)));
        int top = Math.Max(0, (int)Math.Floor(Math.Min(bounds.Y1, bounds.Y2)));
        int bottom = Math.Min(height, (int)Math.Ceiling(Math.Max(bounds.Y3, bounds.Y4)));
        if (right - left < 10 || bottom - top < 10)
            return glyphs;

        var ink = ReadInk(left, top, right, bottom);
        if (ink == null)
            return glyphs;
        var strokes = ColumnGroups(ink);
        if (strokes.Count != glyphs.Length)
            return glyphs;

        var verified = new OcrGlyph[glyphs.Length];
        for (int i = 0; i < glyphs.Length; i++)
        {
            char original = glyphs[i].Text[0];
            var (start, end) = strokes[i];
            var shape = Measure(ink, start, end);
            char letter = shape == null ? original : Resolve(original, shape);
            float x1 = left + (i == 0 ? start : (strokes[i - 1].End + start) / 2f);
            float x2 = left + (i == strokes.Count - 1 ? end : (end + strokes[i + 1].Start) / 2f);
            verified[i] = new(letter.ToString(), [x1, top, x2, top, x2, bottom, x1, bottom]);
        }
        return verified;
    }

    private bool[,]? ReadInk(int left, int top, int right, int bottom)
    {
        int w = right - left, h = bottom - top;
        var light = new byte[w, h];
        var histogram = new int[256];
        long edgeLight = 0;
        int edgeCount = 0;
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            int index = ((top + y) * width + left + x) * 3;
            byte gray = (byte)((29 * pixels[index] + 150 * pixels[index + 1] + 77 * pixels[index + 2]) >> 8);
            light[x, y] = gray;
            histogram[gray]++;
            if (x == 0 || y == 0 || x == w - 1 || y == h - 1)
            {
                edgeLight += gray;
                edgeCount++;
            }
        }

        int low = Array.FindIndex(histogram, count => count > 0);
        int high = Array.FindLastIndex(histogram, count => count > 0);
        if (high - low < 40)
            return null;

        int threshold = (low + high) / 2;
        bool lightBackground = edgeLight > (long)threshold * edgeCount;
        var ink = new bool[w, h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
            ink[x, y] = lightBackground ? light[x, y] < threshold : light[x, y] > threshold;
        return ink;
    }

    private static List<(int Start, int End)> ColumnGroups(bool[,] mask)
    {
        int w = mask.GetLength(0), h = mask.GetLength(1);
        List<(int, int)> groups = [];
        int start = -1;
        for (int x = 0; x <= w; x++)
        {
            bool hasInk = false;
            for (int y = 0; x < w && y < h && !hasInk; y++)
                hasInk = mask[x, y];
            if (hasInk && start < 0)
                start = x;
            if (!hasInk && start >= 0)
            {
                groups.Add((start, x));
                start = -1;
            }
        }
        return groups;
    }

    private sealed record Shape(double Aspect, float[] Coverage);

    private static Shape? Measure(bool[,] mask, int start, int end)
    {
        int top = mask.GetLength(1), bottom = -1;
        for (int x = start; x < end; x++)
        for (int y = 0; y < mask.GetLength(1); y++)
        {
            if (!mask[x, y])
                continue;
            top = Math.Min(top, y);
            bottom = Math.Max(bottom, y);
        }
        int h = bottom - top + 1, w = end - start;
        if (w < 2 || h < 8)
            return null;

        var coverage = new float[GridSize * GridSize];
        for (int gy = 0; gy < GridSize; gy++)
        for (int gx = 0; gx < GridSize; gx++)
        {
            int filled = 0;
            for (int sy = 0; sy < 3; sy++)
            for (int sx = 0; sx < 3; sx++)
            {
                int x = start + ((gx * 3 + sx) * 2 + 1) * w / (GridSize * 6);
                int y = top + ((gy * 3 + sy) * 2 + 1) * h / (GridSize * 6);
                if (mask[x, y])
                    filled++;
            }
            coverage[gy * GridSize + gx] = filled / 9f;
        }
        return new(w / (double)h, coverage);
    }

    private char Resolve(char original, Shape shape)
    {
        string options = original switch
        {
            'O' or '0' => "O0",
            'I' or '1' or 'l' => "I1l",
            _ => ""
        };
        if (options.Length == 0)
            return original;

        templates ??= BuildTemplates();
        var scores = options.Select(letter => (Letter: letter,
            Error: templates[letter].Min(template => Distance(shape, template))))
            .OrderBy(score => score.Error).ToArray();
        // Leave the model's reading intact if the pictured glyph does not distinguish the candidates.
        return scores[0].Error < 0.23 && scores[1].Error - scores[0].Error > 0.025
            ? scores[0].Letter : original;
    }

    private static double Distance(Shape actual, Shape reference)
    {
        double error = 0;
        for (int i = 0; i < actual.Coverage.Length; i++)
            error += Math.Abs(actual.Coverage[i] - reference.Coverage[i]);
        return error / actual.Coverage.Length + 0.16 * Math.Abs(Math.Log(actual.Aspect / reference.Aspect));
    }

    private static Dictionary<char, List<Shape>> BuildTemplates()
    {
        var result = Confusables.ToDictionary(letter => letter, _ => new List<Shape>());
        const int size = 100;
        foreach (string font in FontNames)
        foreach (char letter in Confusables)
        {
            var typeface = new Typeface(new FontFamily(font), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
            var text = new FormattedText(letter.ToString(), CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                typeface, 64, Brushes.Black, 1);
            var geometry = text.BuildGeometry(new Point());
            var bounds = geometry.Bounds;
            var drawing = new DrawingVisual();
            using (var context = drawing.RenderOpen())
                context.DrawGeometry(Brushes.White, null, geometry);
            var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(drawing);
            byte[] data = new byte[size * size * 4];
            bitmap.CopyPixels(data, size * 4, 0);
            var mask = new bool[size, size];
            int start = size, end = 0;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                if (data[(y * size + x) * 4 + 3] < 128)
                    continue;
                mask[x, y] = true;
                start = Math.Min(start, x);
                end = Math.Max(end, x + 1);
            }
            if (Measure(mask, start, end) is { } shape)
                result[letter].Add(shape);
        }
        return result;
    }
}
