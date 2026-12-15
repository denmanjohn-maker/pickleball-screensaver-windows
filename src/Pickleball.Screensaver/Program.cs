using Pickleball.Core;

namespace Pickleball.Screensaver;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        var command = ScreensaverCommand.Parse(args);
        ApplicationConfiguration.Initialize();

        switch (command.Mode)
        {
            case ScreensaverMode.Fullscreen:
                Application.Run(new FullscreenContext());
                return 0;

            case ScreensaverMode.Preview:
                // Screen Saver Settings closes the preview by destroying its window, which
                // destroys ours as a child and ends the message loop.
                if (!NativeMethods.IsWindow(command.WindowHandle))
                {
                    return 1;
                }

                Application.Run(ScreensaverForm.CreatePreview(command.WindowHandle));
                return 0;

            case ScreensaverMode.Configure:
                ShowOptions(command.WindowHandle);
                return 0;

            default:
                return 1;
        }
    }

    private static void ShowOptions(nint owner)
    {
        // Placeholder until Phase 3 brings the real Options dialog.
        IWin32Window? ownerWindow = owner != 0 && NativeMethods.IsWindow(owner)
            ? new HandleOwner(owner)
            : null;
        MessageBox.Show(
            ownerWindow,
            "Options aren't available yet in this early build.",
            "Pickleball Screensaver",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private sealed class HandleOwner(nint handle) : IWin32Window
    {
        public nint Handle { get; } = handle;
    }
}
