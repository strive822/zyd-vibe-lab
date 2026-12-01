using System.Windows;

namespace TranslateOcr;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args is ["--ocr-worker"])
            return OcrWorker.Run();

        using var wake = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\TranslateOcr.Wake.1");
        using var instance = new Mutex(initiallyOwned: true, @"Local\TranslateOcr.Instance.1", out bool first);
        if (!first)
        {
            if (args is not ["--startup"])
                wake.Set();
            return 0;
        }

        var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
        var window = new MainWindow();
        app.MainWindow = window;
        var listener = ThreadPool.RegisterWaitForSingleObject(wake, (_, _) =>
        {
            if (!window.Dispatcher.HasShutdownStarted)
                window.Dispatcher.BeginInvoke(window.RestoreWindow);
        }, null, Timeout.Infinite, executeOnlyOnce: false);
        try
        {
            if (args is ["--startup"] && window.StartHidden)
                window.InitializeHiddenWindow();
            else
                window.Show();
            return app.Run();
        }
        finally
        {
            listener.Unregister(null);
            instance.ReleaseMutex();
        }
    }
}
