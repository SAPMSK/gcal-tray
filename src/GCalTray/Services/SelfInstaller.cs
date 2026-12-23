using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace GCalTray.Services;

/// <summary>
/// «Простая установка»: если exe запущен не из папки установки, он копирует себя в
/// %LOCALAPPDATA%\Programs\GCalTray, создаёт ярлык на рабочем столе и запускает
/// установленную копию. Пользователю достаточно двойного клика по скачанному файлу.
/// </summary>
internal static class SelfInstaller
{
    private const string AppFolderName = "GCalTray";
    private const string ExeName = "GCalTray.exe";
    private const string ShortcutName = "Календарь (трей).lnk";

    /// <summary>Переменная окружения: 1 — не устанавливаться (отладка/тесты, запуск «как есть»).</summary>
    public const string NoInstallEnv = "GCALTRAY_NO_INSTALL";

    public static string InstallDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", AppFolderName);

    public static string InstalledExe => Path.Combine(InstallDirectory, ExeName);

    /// <summary>
    /// true — приложение только что установило себя и запустило установленную копию;
    /// текущий процесс должен просто завершиться.
    /// </summary>
    public static bool TryInstallAndRelaunch()
    {
        if (Environment.GetEnvironmentVariable(NoInstallEnv) == "1")
        {
            return false;
        }

        var current = Environment.ProcessPath;
        if (string.IsNullOrEmpty(current))
        {
            return false;
        }

        try
        {
            if (string.Equals(Path.GetFullPath(current), Path.GetFullPath(InstalledExe), StringComparison.OrdinalIgnoreCase))
            {
                return false; // уже работаем из папки установки
            }
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or NotSupportedException)
        {
            return false;
        }

        try
        {
            Directory.CreateDirectory(InstallDirectory);
            File.Copy(current, InstalledExe, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Файл занят уже запущенным экземпляром или нет прав.
            // Если установленная копия уже есть — просто запускаем её (она покажет календарь), иначе работаем «как есть».
            if (!File.Exists(InstalledExe))
            {
                return false;
            }
        }

        CreateDesktopShortcut();

        try
        {
            Process.Start(new ProcessStartInfo(InstalledExe)
            {
                WorkingDirectory = InstallDirectory,
                UseShellExecute = false,
            });
        }
        catch (Exception ex) when (ex is Win32Exception or IOException)
        {
            return false;
        }

        return true;
    }

    private static void CreateDesktopShortcut()
    {
        try
        {
            var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            var shortcutPath = Path.Combine(desktop, ShortcutName);

            var shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType is null)
            {
                return;
            }

            dynamic shell = Activator.CreateInstance(shellType)!;
            dynamic shortcut = shell.CreateShortcut(shortcutPath);
            shortcut.TargetPath = InstalledExe;
            shortcut.WorkingDirectory = InstallDirectory;
            shortcut.IconLocation = InstalledExe + ",0";
            shortcut.Description = "GCalTray — календарь из трея (Google / Яндекс)";
            shortcut.Save();
        }
        catch (Exception ex) when (ex is COMException or UnauthorizedAccessException or IOException)
        {
            // Ярлык — приятный бонус: без него приложение всё равно работает (иконка в трее, хоткей).
        }
    }
}
