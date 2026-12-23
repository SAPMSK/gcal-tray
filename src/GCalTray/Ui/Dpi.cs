using System.Runtime.InteropServices;

namespace GCalTray.Ui;

/// <summary>Масштаб интерфейса под системный DPI. Формы масштабируем вручную (AutoScaleMode.None),
/// чтобы размеры попапа не зависели от капризов автоскейла WinForms.</summary>
internal static class Dpi
{
    [DllImport("user32.dll")]
    private static extern uint GetDpiForSystem();

    public static float SystemScale
    {
        get
        {
            try
            {
                return Math.Max(1f, GetDpiForSystem() / 96f);
            }
            catch (EntryPointNotFoundException)
            {
                return 1f;
            }
        }
    }

    public static int Scaled(int px) => (int)Math.Round(px * SystemScale);
}
