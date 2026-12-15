using Pickleball.Core;

namespace Pickleball.Screensaver;

/// <summary>
/// Full-screen mode: one window per monitor, as macOS gives each display its own view. Input on
/// any of them ends the screensaver on all of them.
/// </summary>
internal sealed class FullscreenContext : ApplicationContext
{
    private readonly List<ScreensaverForm> forms = [];
    private bool closing;

    public FullscreenContext()
    {
        // One gate for every window: pointer positions are in screen coordinates, so movement
        // that crosses from one monitor to another is still measured from the same origin.
        var gate = new InputExitGate();

        foreach (var screen in Screen.AllScreens)
        {
            var form = ScreensaverForm.CreateFullscreen(screen.Bounds, gate);
            form.ExitRequested += (_, _) => CloseAll();
            form.FormClosed += (_, _) => CloseAll();
            forms.Add(form);
        }

        foreach (var form in forms)
        {
            form.Show();
        }

        // Take focus so key presses arrive without a click first.
        forms.FirstOrDefault()?.Activate();
        Cursor.Hide();
    }

    private void CloseAll()
    {
        if (closing)
        {
            return;
        }

        closing = true;
        foreach (var form in forms)
        {
            if (!form.IsDisposed)
            {
                form.Close();
            }
        }

        ExitThread();
    }
}
