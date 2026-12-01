using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows.Input;
using Microsoft.Win32;

namespace TranslateOcr;

internal sealed record AppSettings
{
    internal const int MinDelay = 100;
    internal const int MaxDelay = 10000;
    internal const int DefaultDelay = 1000;
    private static readonly string FilePath = Path.Combine(AppContext.BaseDirectory, "data", "settings.json");
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public int DelayMs { get; init; } = DefaultDelay;
    public TranslationService Service { get; init; }
    public string Endpoint { get; init; } = "";
    public string Model { get; init; } = "";
    public string EncryptedApiKey { get; init; } = "";
    public bool VerifyGlyphs { get; init; } = true;
    public bool KeepInTray { get; init; }
    public Hotkey Shortcut { get; init; } = Hotkey.Default;

    internal static AppSettings Load()
    {
        if (!File.Exists(FilePath))
            return new();
        var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), JsonOptions) ?? new();
        return settings with
        {
            DelayMs = Math.Clamp(settings.DelayMs, MinDelay, MaxDelay),
            Service = Enum.IsDefined(settings.Service) ? settings.Service : TranslationService.MyMemory,
            Endpoint = settings.Endpoint ?? "",
            Model = settings.Model ?? "",
            EncryptedApiKey = settings.EncryptedApiKey ?? "",
            Shortcut = settings.Shortcut.IsValid ? settings.Shortcut : Hotkey.Default
        };
    }

    internal void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        string pending = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(pending, JsonSerializer.Serialize(this, JsonOptions));
            File.Move(pending, FilePath, overwrite: true);
        }
        finally
        {
            File.Delete(pending);
        }
    }

    internal string ReadApiKey()
    {
        if (EncryptedApiKey.Length == 0)
            return "";
        try
        {
            byte[] buffer = ProtectedData.Unprotect(Convert.FromBase64String(EncryptedApiKey), null,
                DataProtectionScope.CurrentUser);
            try { return Encoding.UTF8.GetString(buffer); }
            finally { CryptographicOperations.ZeroMemory(buffer); }
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            throw new InvalidOperationException("无法读取此 Windows 用户的 API 密钥，请在设置中重新输入。");
        }
    }

    internal static string ProtectApiKey(string key)
    {
        if (key.Length == 0)
            return "";
        byte[] buffer = Encoding.UTF8.GetBytes(key);
        try
        {
            return Convert.ToBase64String(ProtectedData.Protect(buffer, null, DataProtectionScope.CurrentUser));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(buffer);
        }
    }
}

internal readonly record struct Hotkey(ModifierKeys Modifiers, Key Key)
{
    private const ModifierKeys ControlAlt = ModifierKeys.Control | ModifierKeys.Alt;
    private const ModifierKeys ControlShift = ModifierKeys.Control | ModifierKeys.Shift;
    private const ModifierKeys AltShift = ModifierKeys.Alt | ModifierKeys.Shift;
    private const ModifierKeys ControlAltShift = ControlAlt | ModifierKeys.Shift;
    internal static Hotkey Default => new(ControlAlt, Key.T);
    internal bool IsValid => Modifiers is ControlAlt or ControlShift or AltShift or ControlAltShift
        && Key is >= Key.A and <= Key.Z or >= Key.D0 and <= Key.D9 or >= Key.F1 and <= Key.F12;

    public override string ToString() => string.Concat(
        Modifiers.HasFlag(ModifierKeys.Control) ? "Ctrl + " : "",
        Modifiers.HasFlag(ModifierKeys.Alt) ? "Alt + " : "",
        Modifiers.HasFlag(ModifierKeys.Shift) ? "Shift + " : "",
        Key is >= Key.D0 and <= Key.D9 ? ((int)Key - (int)Key.D0).ToString() : Key.ToString());
}

internal static class StartupRegistration
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Name = "TranslateOcr";
    private static string Command => $"\"{Environment.ProcessPath}\" --startup";

    internal static bool IsEnabled =>
        string.Equals(Registry.CurrentUser.OpenSubKey(RunKey) is { } key ? Read(key) : null,
            Command, StringComparison.OrdinalIgnoreCase);

    private static string? Read(RegistryKey key)
    {
        using (key)
            return key.GetValue(Name) as string;
    }

    internal static void Set(bool enable)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        var registered = key.GetValue(Name) as string;
        if (registered != null && !string.Equals(registered, Command, StringComparison.OrdinalIgnoreCase))
        {
            if (enable)
                throw new InvalidOperationException("另一份便携版已设置开机启动。请先在那份程序中关闭。");
            return;
        }
        if (enable)
            key.SetValue(Name, Command);
        else if (registered != null)
            key.DeleteValue(Name);
    }
}
