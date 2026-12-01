using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Sdcb.SimdPaddleOCR;
using Sdcb.SimdPaddleOCR.Models.ChineseV6Small;

namespace TranslateOcr;

internal static class OcrWorker
{
    private const int MaxSide = 2560;

    internal static async Task<(OcrLine[] Lines, double ScaleX, double ScaleY)> Recognize(
        BitmapSource image, bool verifyGlyphs, CancellationToken cancellation)
    {
        double ratio = Math.Min(1, MaxSide / (double)Math.Max(image.PixelWidth, image.PixelHeight));
        BitmapSource scaled = ratio < 1 ? new TransformedBitmap(image, new ScaleTransform(ratio, ratio)) : image;
        var bitmap = new FormatConvertedBitmap(scaled, PixelFormats.Bgr24, null, 0);
        int width = bitmap.PixelWidth, height = bitmap.PixelHeight;
        double scaleX = image.PixelWidth / (double)width, scaleY = image.PixelHeight / (double)height;
        int stride = checked(width * 3);
        byte[] pixels = new byte[checked(stride * height)];
        bitmap.CopyPixels(pixels, stride, 0);
        cancellation.ThrowIfCancellationRequested();

        var executable = Environment.ProcessPath ?? throw new InvalidOperationException("找不到程序启动路径。");
        using var worker = new Process
        {
            StartInfo = new(executable, "--ocr-worker")
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true,
                RedirectStandardOutput = true, RedirectStandardError = true,
                StandardErrorEncoding = System.Text.Encoding.UTF8
            }
        };
        if (!worker.Start())
            throw new InvalidOperationException("无法启动取字进程。");

        using var stopWorker = cancellation.Register(() =>
        {
            try { worker.Kill(); }
            catch (InvalidOperationException) { }
        });
        var errors = worker.StandardError.ReadToEndAsync(cancellation);
        var result = JsonSerializer.DeserializeAsync<OcrLine[]>(worker.StandardOutput.BaseStream,
            cancellationToken: cancellation).AsTask();

        try
        {
            var input = worker.StandardInput.BaseStream;
            using (var header = new BinaryWriter(input, System.Text.Encoding.UTF8, leaveOpen: true))
            {
                header.Write(width);
                header.Write(height);
                header.Write(verifyGlyphs);
            }
            await input.WriteAsync(pixels, cancellation);
            worker.StandardInput.Close();
            await worker.WaitForExitAsync(cancellation);
            if (worker.ExitCode != 0)
                throw new InvalidOperationException((await errors).Trim());
            return (await result ?? [], scaleX, scaleY);
        }
        catch (IOException) when (cancellation.IsCancellationRequested)
        {
            throw new OperationCanceledException(cancellation);
        }
        finally
        {
            if (!worker.HasExited)
            {
                try { worker.Kill(); }
                catch (InvalidOperationException) { }
            }
            try { await result; }
            catch (Exception ex) when (ex is JsonException or IOException or OperationCanceledException) { }
            try { await errors; }
            catch (OperationCanceledException) { }
        }
    }

    internal static int Run()
    {
        try
        {
            using var input = new BinaryReader(Console.OpenStandardInput());
            int width = input.ReadInt32(), height = input.ReadInt32();
            bool verifyGlyphs = input.ReadBoolean();
            if (width is < 1 or > MaxSide || height is < 1 or > MaxSide)
                throw new InvalidDataException("图片尺寸超出取字范围。");
            int length = checked(width * height * 3);
            byte[] pixels = input.ReadBytes(length);
            if (pixels.Length != length)
                throw new InvalidDataException("图片数据不完整。");

            // Imports are upright, including JPEG after Exif rotation. A line of symmetric
            // letters and digits alone does not give the classifier a reliable up direction.
            using var ocr = PaddleOcrAll.Load(ChineseV6SmallModels.Default, new PaddleOcrOptions
            {
                Detector = new() { Backend = OcrBackend.Cpu },
                Recognizer = new() { Backend = OcrBackend.Cpu },
                Classifier = new() { Backend = OcrBackend.Cpu },
                ClassifierThreshold = 1,
                LineWorkerCount = 1
            });
            var result = ocr.Run(pixels, width, height, returnCtcAlignment: true);
            GlyphVerifier? verifier = verifyGlyphs ? new(pixels, width, height) : null;
            var lines = result.Lines.Select(line =>
            {
                var glyphs = line.EstimateCharacterBoxes()
                    .Select(box => new OcrGlyph(box.Text, [box.X1, box.Y1, box.X2, box.Y2,
                        box.X3, box.Y3, box.X4, box.Y4])).ToArray();
                return new OcrLine(verifier?.Verify(line.Box, glyphs) ?? glyphs);
            }).Where(line => line.Glyphs.Length > 0).ToArray();
            using var output = Console.OpenStandardOutput();
            JsonSerializer.Serialize(output, lines);
            return 0;
        }
        catch (Exception ex)
        {
            using var error = new StreamWriter(Console.OpenStandardError(), System.Text.Encoding.UTF8);
            error.WriteLine(ex.Message);
            return 1;
        }
    }
}
