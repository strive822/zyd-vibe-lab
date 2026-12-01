using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace TranslateOcr;

public partial class SettingsWindow : Window
{
    private readonly AppSettings previous;
    private readonly Action<AppSettings, bool> apply;
    private readonly string savedKey = "";
    private readonly string? savedOrigin;
    private Hotkey shortcut;

    internal SettingsWindow(AppSettings settings, Action<AppSettings, bool> apply)
    {
        previous = settings;
        this.apply = apply;
        shortcut = settings.Shortcut;
        InitializeComponent();
        Delay.Text = settings.DelayMs.ToString(CultureInfo.InvariantCulture);
        Endpoint.Text = settings.Endpoint;
        Model.Text = settings.Model;
        try { ApiKey.Password = savedKey = settings.ReadApiKey(); }
        catch (InvalidOperationException ex) { Error.Text = ex.Message; }
        savedOrigin = Origin(settings.Endpoint);
        Endpoint.TextChanged += (_, _) =>
        {
            if (savedKey.Length > 0 && ApiKey.Password == savedKey && Origin(Endpoint.Text.Trim()) != savedOrigin)
            {
                ApiKey.Clear();
                Error.Text = "API 地址已更换，请填写此地址的密钥。";
            }
        };
        Service.SelectedIndex = (int)settings.Service;
        Tray.IsChecked = settings.KeepInTray;
        Startup.IsChecked = StartupRegistration.IsEnabled;
        OcrMode.SelectedIndex = settings.VerifyGlyphs ? 0 : 1;
        Shortcut.Text = shortcut.ToString();
    }

    private void ServiceChanged(object sender, SelectionChangedEventArgs e)
    {
        var visibility = Service.SelectedIndex == (int)TranslationService.OpenAi
            ? Visibility.Visible : Visibility.Collapsed;
        foreach (var field in new FrameworkElement[] { ApiLabel, Endpoint, ModelLabel, Model, KeyLabel, ApiKey })
        {
            if (field != null)
                field.Visibility = visibility;
        }
    }

    private void CaptureShortcut(object sender, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is Key.Tab or Key.Escape or Key.Enter)
            return;
        e.Handled = true;
        var candidate = new Hotkey(Keyboard.Modifiers, key);
        if (candidate.IsValid)
        {
            shortcut = candidate;
            Shortcut.Text = shortcut.ToString();
        }
    }

    private void Save(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(Delay.Text, out int delay) || delay is < AppSettings.MinDelay or > AppSettings.MaxDelay)
        {
            Error.Text = "延迟请输入 100 到 10000 之间的整数。";
            Delay.Focus();
            return;
        }
        var service = (TranslationService)Service.SelectedIndex;
        string endpoint = Endpoint.Text.Trim(), model = Model.Text.Trim();
        try
        {
            if (service == TranslationService.OpenAi)
            {
                var uri = Translation.ParseEndpoint(endpoint);
                if (uri == null || model.Length == 0)
                    throw new InvalidOperationException("请填写 HTTPS API 地址和模型。回环地址也可用 HTTP。");
                if (!uri.IsLoopback && string.IsNullOrWhiteSpace(ApiKey.Password))
                    throw new InvalidOperationException("请填写 API 密钥。");
            }

            string key = ApiKey.Password.Trim();
            string encrypted = service == TranslationService.OpenAi && (key != savedKey || Origin(endpoint) != savedOrigin
                || savedKey.Length == 0 && previous.EncryptedApiKey.Length > 0)
                ? AppSettings.ProtectApiKey(key) : previous.EncryptedApiKey;
            var settings = previous with
            {
                DelayMs = delay,
                Service = service,
                Endpoint = service == TranslationService.OpenAi ? endpoint : previous.Endpoint,
                Model = service == TranslationService.OpenAi ? model : previous.Model,
                EncryptedApiKey = encrypted,
                VerifyGlyphs = OcrMode.SelectedIndex == 0,
                KeepInTray = Tray.IsChecked == true,
                Shortcut = shortcut
            };
            apply(settings, Startup.IsChecked == true);
            DialogResult = true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException
            or CryptographicException or System.Security.SecurityException)
        {
            Error.Text = ex.Message;
        }
    }

    private static string? Origin(string endpoint) =>
        Translation.ParseEndpoint(endpoint)?.GetLeftPart(UriPartial.Authority);
}
