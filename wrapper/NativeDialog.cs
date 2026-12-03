using System.Runtime.InteropServices;

namespace EwonFlexySdPrep;

/// <summary>
/// Message d'erreur natif (user32 MessageBox), sans WinForms ni WPF pour rester
/// compatible avec le trimming de l'exe (cf. <see cref="UpdateProgressDialog"/>).
/// </summary>
static class NativeDialog
{
    const uint MB_OK = 0x0;
    const uint MB_ICONERROR = 0x10;
    const uint MB_SETFOREGROUND = 0x10000;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

    /// <summary>Affiche une boîte d'erreur modale au premier plan.</summary>
    public static void Error(string caption, string text) =>
        MessageBoxW(IntPtr.Zero, text, caption, MB_OK | MB_ICONERROR | MB_SETFOREGROUND);
}
