using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace TranslateOcr;

public partial class MainWindow : Window
{
    private CancellationTokenSource? imageRequest;
    private CancellationTokenSource? translationRequest;
    private AppSettings settings;
    private BitmapSource? currentImage;
    private bool imageRecognized;

    public MainWindow()
    {
        try { settings = AppSettings.Load(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            settings = new();
            startupMessage = "无法读取便携配置，已使用默认设置。";
        }
        InitializeComponent();
        TranslationStatus.Text = TranslationHint();
        ContentRendered += (_, _) => FocusCurrentTab();
    }

    private async void OpenImage(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "打开图片",
            Filter = "图片 (*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff)|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|所有文件|*.*"
        };
        if (dialog.ShowDialog(this) == true)
            await ImportFile(dialog.FileName);
    }

    private void OnImageDragOver(object sender, DragEventArgs e)
    {
        e.Effects = GetDropFile(e.Data) == null ? DragDropEffects.None : DragDropEffects.Copy;
        e.Handled = true;
    }

    private async void OnImageDrop(object sender, DragEventArgs e)
    {
        e.Handled = true;
        if (GetDropFile(e.Data) is { } path)
            await ImportFile(path);
    }

    private static string? GetDropFile(IDataObject data) =>
        data.GetDataPresent(DataFormats.FileDrop) && data.GetData(DataFormats.FileDrop) is string[] { Length: 1 } files
            ? files[0] : null;

    protected override async void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (MainTabs.SelectedIndex != ImageTabIndex || Keyboard.Modifiers != ModifierKeys.Control)
            return;
        if (e.Key == Key.C)
        {
            e.Handled = true;
            CopySelectedText();
        }
        if (e.Key == Key.V)
        {
            e.Handled = true;
            try
            {
                if (Clipboard.GetImage() is { } bitmap)
                {
                    await RecognizeImage(NormalizeBitmap(bitmap));
                }
                else if (GetDropFile(Clipboard.GetDataObject() ?? new DataObject()) is { } path)
                {
                    await ImportFile(path);
                }
                else
                {
                    ImageStatus.Text = "剪贴板里没有可导入的图片。";
                }
            }
            catch (Exception ex) when (ex is ExternalException or InvalidDataException or ArgumentException)
            {
                ImageStatus.Text = "无法粘贴图片。" + ex.Message;
            }
        }
    }

    private const int ImageTabIndex = 1;

    private async Task ImportFile(string path)
    {
        try
        {
            BitmapSource image;
            using (var input = File.OpenRead(path))
            {
                var decoder = BitmapDecoder.Create(input, BitmapCreateOptions.PreservePixelFormat,
                    BitmapCacheOption.OnDemand);
                var frame = decoder.Frames[0];
                image = NormalizeBitmap(frame, ReadExifOrientation(frame));
            }
            await RecognizeImage(image);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException
            or FileFormatException or InvalidDataException or ArgumentException or InvalidOperationException)
        {
            ImageStatus.Text = "无法打开图片。" + ex.Message;
        }
    }

    private static ushort ReadExifOrientation(BitmapFrame frame)
    {
        try
        {
            if (frame.Metadata is BitmapMetadata metadata)
            {
                var orientation = metadata.GetQuery("/app1/ifd/{ushort=274}");
                if (orientation is ushort value)
                    return value;
            }
        }
        catch (Exception ex) when (ex is NotSupportedException or ArgumentException or COMException) { }
        return 1;
    }

    private static BitmapSource NormalizeBitmap(BitmapSource bitmap, ushort orientation = 1)
    {
        const long maxPixels = 36_000_000;
        if ((long)bitmap.PixelWidth * bitmap.PixelHeight > maxPixels)
            throw new InvalidDataException("图片超过 3600 万像素，请缩小后重试。");

        Transform? transform = orientation switch
        {
            2 => new ScaleTransform(-1, 1),
            3 => new RotateTransform(180),
            4 => new ScaleTransform(1, -1),
            5 => ExifTransform(90, -1),
            6 => new RotateTransform(90),
            7 => ExifTransform(90, 1),
            8 => new RotateTransform(-90),
            _ => null
        };
        if (transform != null)
            bitmap = new TransformedBitmap(bitmap, transform);

        // Use source pixels for both the drawing and OCR, with transparent areas composited onto white.
        var drawing = new DrawingVisual();
        using (var context = drawing.RenderOpen())
        {
            var bounds = new Rect(0, 0, bitmap.PixelWidth, bitmap.PixelHeight);
            context.DrawRectangle(Brushes.White, null, bounds);
            context.DrawImage(bitmap, bounds);
        }
        var normalized = new RenderTargetBitmap(bitmap.PixelWidth, bitmap.PixelHeight, 96, 96, PixelFormats.Pbgra32);
        normalized.Render(drawing);
        normalized.Freeze();
        return normalized;
    }

    private static Transform ExifTransform(double rotation, double xScale)
    {
        var group = new TransformGroup();
        group.Children.Add(new RotateTransform(rotation));
        group.Children.Add(new ScaleTransform(xScale, -xScale));
        return group;
    }

    private async Task RecognizeImage(BitmapSource image)
    {
        currentImage = image;
        imageRequest?.Cancel();
        using var request = new CancellationTokenSource();
        imageRequest = request;
        imageRecognized = false;
        EmptyImage.Visibility = Visibility.Collapsed;
        ImageSurface.SetImage(image);
        ImageSurface.Focus();
        ImageStatus.Text = "正在识别…";
        try
        {
            bool verifyGlyphs = settings.VerifyGlyphs;
            var (lines, scaleX, scaleY) = await Task.Run(
                () => OcrWorker.Recognize(image, verifyGlyphs, request.Token), request.Token);
            if (imageRequest != request)
                return;
            imageRecognized = lines.Length > 0;
            ImageSurface.SetText(lines, scaleX, scaleY);
            if (!imageRecognized)
                ImageStatus.Text = "未识别到文字。可换一张更清晰的图片。";
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (imageRequest == request)
                ImageStatus.Text = "识别失败。" + ex.Message;
        }
        finally
        {
            if (imageRequest == request)
                imageRequest = null;
        }
    }

    private void ImageSelectionChanged(object? sender, EventArgs e)
    {
        CopyImageText.IsEnabled = ImageSurface.HasSelection;
        if (imageRecognized)
            ImageStatus.Text = ImageSurface.HasSelection
                ? "已选中文字。按 Ctrl+C 复制。"
                : "在原图上拖选文字，按 Ctrl+C 复制。";
    }

    private void CopySelection(object sender, RoutedEventArgs e) => CopySelectedText();

    private void CopySelectedText()
    {
        if (!ImageSurface.HasSelection)
            return;
        try
        {
            Clipboard.SetText(ImageSurface.SelectedText);
            ImageStatus.Text = "已复制所选文字。";
        }
        catch (ExternalException)
        {
            ImageStatus.Text = "剪贴板暂不可用。请再按一次 Ctrl+C。";
        }
    }

    private async void TranslateOnTextChange(object sender, TextChangedEventArgs e)
    {
        if (IsLoaded)
            await RunTranslation();
    }

    private async void TranslateOnLanguageChange(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded && e.Source == sender)
            await RunTranslation();
    }

    private async void RetryTranslation(object sender, RoutedEventArgs e) =>
        await RunTranslation(useDelay: false);

    private string TranslationHint() =>
        $"输入或粘贴文字，停输 {(settings.DelayMs / 1000.0):0.###} 秒后自动翻译。";

    private async Task RunTranslation(bool useDelay = true)
    {
        translationRequest?.Cancel();
        translationRequest = null;
        TranslatedText.Clear();
        string original = OriginalText.Text.Trim();
        if (original.Any(char.IsSurrogate))
            original = string.Concat(original.EnumerateRunes().Select(rune => rune.ToString()));
        TranslateNow.IsEnabled = Translation.NeedsTranslation(original);
        if (!TranslateNow.IsEnabled)
        {
            TranslationStatus.Text = original.Length == 0 ? TranslationHint() : "无需翻译";
            return;
        }
        var source = (TranslationLanguage)SourceLanguage.SelectedIndex;
        var selectedTarget = (TranslationLanguage)TargetLanguage.SelectedIndex;
        if (source == selectedTarget && source != TranslationLanguage.Auto)
        {
            TranslationStatus.Text = "源语言和目标语言相同，请切换其中一种语言。";
            return;
        }

        using var request = new CancellationTokenSource();
        translationRequest = request;
        var config = settings;
        TranslationLanguage target = selectedTarget != TranslationLanguage.Auto
            ? selectedTarget : Translation.DefaultTarget(original, source);
        try
        {
            if (useDelay)
            {
                TranslationStatus.Text = "等待停输…";
                await Task.Delay(config.DelayMs, request.Token);
            }
            if (translationRequest != request)
                return;
            TranslationStatus.Text = "正在翻译…";
            var translated = await Translation.RequestAsync(original, source, target, config, request.Token);
            if (translationRequest != request)
                return;
            if (source == TranslationLanguage.Auto && translated.SourceCode.Length > 0)
            {
                bool translatedMixedText = Translation.HasMixedText(original, target)
                    && !string.IsNullOrWhiteSpace(translated.Text) && !Translation.Unchanged(original, translated.Text);
                if (selectedTarget != TranslationLanguage.Auto && Translation.SameLanguage(translated.SourceCode, target)
                    && !translatedMixedText)
                {
                    TranslationStatus.Text = "检测出的源语言与目标语言相同，请切换目标语言。";
                    return;
                }
                var detectedTarget = Translation.SameLanguage(translated.SourceCode, TranslationLanguage.Chinese)
                    ? TranslationLanguage.English : TranslationLanguage.Chinese;
                if (selectedTarget == TranslationLanguage.Auto && target != detectedTarget)
                {
                    target = detectedTarget;
                    translated = await Translation.RequestAsync(original, source, target, config, request.Token);
                    if (translationRequest != request)
                        return;
                }
            }
            if (string.IsNullOrWhiteSpace(translated.Text) || Translation.Unchanged(original, translated.Text))
            {
                TranslationStatus.Text = "未得到译文。可以重新翻译或更换服务。";
                return;
            }
            TranslatedText.Text = translated.Text;
            TranslationStatus.Text = target == TranslationLanguage.Chinese ? "已译为简体中文。" : "已译为英语。";
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        catch (OperationCanceledException)
        {
            if (translationRequest == request)
                TranslationStatus.Text = "翻译超时。请重试。";
        }
        catch (InvalidOperationException ex) when (ex.Source == "TranslateOcr")
        {
            if (translationRequest == request)
                TranslationStatus.Text = ex.Message;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or JsonException
            or InvalidOperationException or KeyNotFoundException or IndexOutOfRangeException)
        {
            if (translationRequest == request)
                TranslationStatus.Text = "翻译服务暂不可用。请重试或在设置中更换服务。";
        }
        finally
        {
            if (translationRequest == request)
                translationRequest = null;
        }
    }
}
