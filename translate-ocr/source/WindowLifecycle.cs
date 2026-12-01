using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace TranslateOcr;

public partial class MainWindow
{
    private Forms.NotifyIcon? tray;
    private HwndSource? sourceWindow;
    private int hotkeyId;
    private bool isExiting;
    private string? startupMessage;

    private const int HotkeyMessage = 0x0312;
    private const uint NoRepeat = 0x4000;
    private const uint KeepPositionSizeAndFocus = 0x0001 | 0x0002 | 0x0010;

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(nint window, int id, uint modifiers, uint key);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(nint window, int id);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(nint window, nint after, int x, int y,
        int width, int height, uint flags);

    internal bool StartHidden => settings.KeepInTray;

    internal void InitializeHiddenWindow() => new WindowInteropHelper(this).EnsureHandle();

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        sourceWindow = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
        sourceWindow?.AddHook(WindowMessage);
        if (!RegisterShortcut(settings.Shortcut))
            startupMessage = (startupMessage == null ? "" : startupMessage + " ") +
                "全局快捷键已被占用。可在设置中更换。";
        if (startupMessage != null)
            TranslationStatus.Text = startupMessage;
        UpdateTray();
    }

    private bool RegisterShortcut(Hotkey shortcut)
    {
        if (sourceWindow is not { } host)
            return false;
        int candidate = hotkeyId == 1 ? 2 : 1;
        if (!RegisterHotKey(host.Handle, candidate, (uint)shortcut.Modifiers | NoRepeat,
                (uint)KeyInterop.VirtualKeyFromKey(shortcut.Key)))
            return false;
        if (hotkeyId != 0)
            UnregisterHotKey(host.Handle, hotkeyId);
        hotkeyId = candidate;
        return true;
    }

    private nint WindowMessage(nint window, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == HotkeyMessage && wParam.ToInt32() == hotkeyId)
        {
            RestoreWindow();
            handled = true;
        }
        return 0;
    }

    internal void RestoreWindow()
    {
        if (isExiting)
            return;
        if (!IsVisible)
            Show();
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        var modal = OwnedWindows.OfType<Window>().FirstOrDefault(window => window.IsVisible);
        if (modal != null)
            modal.Activate();
        else if (Activate())
        {
            FocusCurrentTab();
        }
        else
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
            {
                if (isExiting || !IsVisible || IsActive)
                    return;
                if (!Activate() && sourceWindow is { IsDisposed: false } host)
                    SetWindowPos(host.Handle, 0, 0, 0, 0, 0, KeepPositionSizeAndFocus);
                FocusCurrentTab();
            });
        }
    }

    private void FocusCurrentTab()
    {
        if (MainTabs.SelectedIndex == ImageTabIndex)
            ImageSurface.Focus();
        else
            OriginalText.Focus();
    }

    private async void OpenSettings(object sender, RoutedEventArgs e)
    {
        var previous = settings;
        var dialog = new SettingsWindow(settings, ApplySettings) { Owner = this };
        if (dialog.ShowDialog() != true)
            return;

        bool translationChanged = previous.DelayMs != settings.DelayMs || previous.Service != settings.Service
            || previous.Endpoint != settings.Endpoint || previous.Model != settings.Model
            || previous.EncryptedApiKey != settings.EncryptedApiKey;
        var translation = translationChanged ? RunTranslation() : Task.CompletedTask;
        var ocr = previous.VerifyGlyphs != settings.VerifyGlyphs && currentImage != null
            ? RecognizeImage(currentImage) : Task.CompletedTask;
        await Task.WhenAll(translation, ocr);
    }

    private void ApplySettings(AppSettings candidate, bool startup)
    {
        bool oldStartup = StartupRegistration.IsEnabled;
        var previous = settings;
        bool replaceShortcut = candidate.Shortcut != previous.Shortcut || hotkeyId == 0;
        if (replaceShortcut && !RegisterShortcut(candidate.Shortcut))
        {
            if (candidate.Shortcut != previous.Shortcut)
                throw new InvalidOperationException("该组合键已被占用，请更换。");
            replaceShortcut = false;
        }
        bool applyStartup = startup != oldStartup;
        bool startupChanged = false;
        try
        {
            if (applyStartup)
            {
                StartupRegistration.Set(startup);
                startupChanged = true;
            }
            candidate.Save();
        }
        catch
        {
            if (replaceShortcut)
                RegisterShortcut(previous.Shortcut);
            if (startupChanged)
                StartupRegistration.Set(oldStartup);
            throw;
        }
        settings = candidate;
        UpdateTray();
    }

    private void UpdateTray()
    {
        if (!settings.KeepInTray)
        {
            DisposeTray();
            return;
        }
        if (tray != null)
            return;
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("打开窗口", null, (_, _) => RestoreWindow());
        menu.Items.Add("退出", null, (_, _) => { isExiting = true; Close(); });
        tray = new Forms.NotifyIcon
        {
            Text = "翻译与图片取字", Icon = System.Drawing.SystemIcons.Application,
            ContextMenuStrip = menu, Visible = true
        };
        tray.DoubleClick += (_, _) => RestoreWindow();
    }

    private void DisposeTray()
    {
        if (tray == null)
            return;
        tray.Visible = false;
        tray.ContextMenuStrip?.Dispose();
        tray.Dispose();
        tray = null;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (e.Cancel || !settings.KeepInTray || isExiting || tray is not { Visible: true })
            return;
        e.Cancel = true;
        Hide();
    }

    protected override void OnClosed(EventArgs e)
    {
        isExiting = true;
        imageRequest?.Cancel();
        translationRequest?.Cancel();
        DisposeTray();
        if (sourceWindow is { IsDisposed: false } host)
        {
            if (hotkeyId != 0)
                UnregisterHotKey(host.Handle, hotkeyId);
            host.RemoveHook(WindowMessage);
        }
        base.OnClosed(e);
    }
}
