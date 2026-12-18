using System.Globalization;
using System.Runtime.InteropServices;

namespace CaptainLog.Desktop;

internal static class Program
{
    // FOLDERID_SavedGames follows shell folder redirection, including other drives.
    private static readonly Guid SavedGames = new("4C5C32FF-BB9D-43b0-B5B4-2D72E54EAAA4");

    [DllImport("shell32.dll", ExactSpelling = true)]
    private static extern int SHGetKnownFolderPath(in Guid folder, uint flags, IntPtr token, out IntPtr path);

    private static string GamesFolder()
    {
        const uint DontVerify = 0x4000;
        int result = SHGetKnownFolderPath(in SavedGames, DontVerify, IntPtr.Zero, out IntPtr path);
        try
        {
            return result == 0 ? Marshal.PtrToStringUni(path) ?? "" : "";
        }
        finally
        {
            Marshal.FreeCoTaskMem(path);
        }
    }

    [STAThread]
    private static void Main()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        ApplicationConfiguration.Initialize();
        string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments, Environment.SpecialFolderOption.DoNotVerify);
        Application.Run(new MainForm(Chronicle.DesktopSettings.Defaults(GamesFolder(), documents)));
    }
}
