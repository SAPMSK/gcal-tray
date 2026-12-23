using GCalTray.Services;
using GCalTray.Ui;

namespace GCalTray;

internal static class Program
{
    private const string InstanceMutex = @"Local\GCalTray.SingleInstance";

    /// <summary>Событие, которым второй экземпляр просит уже запущенное приложение показать календарь.</summary>
    public const string ShowEventName = @"Local\GCalTray.Show";

    [STAThread]
    private static void Main()
    {
        // Простая установка: запущенный не из папки установки exe сам копирует себя туда,
        // делает ярлык на рабочем столе и перезапускается уже из установленной копии.
        if (SelfInstaller.TryInstallAndRelaunch())
        {
            return;
        }

        using var mutex = new Mutex(initiallyOwned: true, InstanceMutex, out bool createdNew);
        if (!createdNew)
        {
            // Экземпляр уже запущен: просим его показать календарь.
            // Так работает ярлык на рабочем столе и повторный запуск exe — попап просто открывается.
            try
            {
                using var showEvent = EventWaitHandle.OpenExisting(ShowEventName);
                showEvent.Set();
            }
            catch (Exception ex) when (ex is WaitHandleCannotBeOpenedException or UnauthorizedAccessException)
            {
                // Первый экземпляр ещё не успел создать событие — молча выходим.
            }

            return;
        }

        ApplicationConfiguration.Initialize();

        var store = new SettingsStore();
        var settings = store.Load();

        using var context = new TrayContext(store, settings);
        Application.Run(context);
    }
}
