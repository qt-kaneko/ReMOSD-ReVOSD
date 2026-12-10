#:property TargetFramework=net462
#:property PublishRelease=true
#:property LangVersion=latest
#:property OutputType=WinExe
#:property PublishAot=false
#:property DefineConstants=$(DefineConstants);$(AssemblyName)
#:property ApplicationIcon=assets/icon.ico
#:package Microsoft.Windows.CsWin32@*

using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;
using static Windows.Win32.PInvoke;
using static Windows.Win32.System.SystemServices.APPCOMMAND_ID;
using static Windows.Win32.Graphics.Gdi.GDI_REGION_TYPE;

#if ReMOSD
    const int CroppedWidth = 65;
    const int CroppedHeight = 140;
#elif ReVOSD
    const int CroppedWidth = 0;
    const int CroppedHeight = 0;
#endif

try
{
    var osdHWnd = FindMediaOsd();
    var hasRegion = GetWindowRgnBox(osdHWnd, out _) != RGN_ERROR;
    var newRegion = hasRegion ? HRGN.Null : CreateCropRegion(osdHWnd);

    if (SetWindowRgn(osdHWnd, newRegion, bRedraw: true) == 0)
        throw new InvalidOperationException("Couldn't apply crop region.");
}
catch (Exception ex)
{
    ShowError(ex);
}

static HWND FindMediaOsd()
{
    // https://stackoverflow.com/a/29301152/18449435
    const nint toggleMute = (int)APPCOMMAND_VOLUME_MUTE << 16;

    for (var attempt = 0; attempt < 5; ++attempt)
    {
        // Trigger the media OSD so it is created
        var shellHWnd = GetShellWindow();
        SendMessage(shellHWnd, WM_APPCOMMAND, 0, toggleMute);
        SendMessage(shellHWnd, WM_APPCOMMAND, 0, toggleMute);

        Thread.Sleep(200);

        var osd = FindWindow("NativeHWNDHost", null);
        if (osd != HWND.Null) return osd;
    }

    throw new InvalidOperationException("Couldn't find media OSD.");
}

static HRGN CreateCropRegion(HWND osdHWnd)
{
    var osdDpi = (int)GetDpiForWindow(osdHWnd);
    var scaledWidth = MulDiv(CroppedWidth, osdDpi, (int)USER_DEFAULT_SCREEN_DPI);
    var scaledHeight = MulDiv(CroppedHeight, osdDpi, (int)USER_DEFAULT_SCREEN_DPI);

    var region = CreateRectRgn(0, 0, scaledWidth, scaledHeight);
    if (region == HRGN.Null) throw new InvalidOperationException("Couldn't create crop region.");

    return region;
}

static void ShowError(Exception ex)
{
    AllocConsole();

    Console.Title = AppDomain.CurrentDomain.FriendlyName;
    Console.WriteLine($"""
        {ex}

        Please report the issue at: github.com/qt-kaneko/remosd/issues

        Press any key to close this window . . .
        """);
    Console.ReadKey(true);
}