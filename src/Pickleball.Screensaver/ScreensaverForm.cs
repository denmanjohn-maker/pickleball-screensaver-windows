using System.Drawing.Text;
using Pickleball.Core;

namespace Pickleball.Screensaver;

/// <summary>
/// One screensaver surface: a borderless full-screen window on one monitor, or a child window
/// inside the Screen Saver Settings preview box. Phase 0 draws a placeholder; the court
/// renderer replaces it in Phase 2.
/// </summary>
internal sealed class ScreensaverForm : Form
{
    private readonly InputExitGate? gate;
    private readonly nint previewParent;
    private readonly Rectangle screenBounds;
    private readonly System.Windows.Forms.Timer? parentWatch;

    private ScreensaverForm(Rectangle screenBounds, InputExitGate? gate, nint previewParent)
    {
        this.screenBounds = screenBounds;
        this.gate = gate;
        this.previewParent = previewParent;

        Text = "Pickleball Screensaver";
        BackColor = Color.Black;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        // Sizes come from the monitor or the preview box in device pixels; don't let Windows
        // Forms rescale them when a window lands on a monitor of different DPI.
        AutoScaleMode = AutoScaleMode.None;
        DoubleBuffered = true;
        KeyPreview = true;

        if (previewParent == 0)
        {
            TopMost = true;
            Bounds = screenBounds;
        }
        else
        {
            // If Screen Saver Settings closes without destroying us (it normally does), notice.
            parentWatch = new System.Windows.Forms.Timer { Interval = 500 };
            parentWatch.Tick += (_, _) =>
            {
                if (!NativeMethods.IsWindow(this.previewParent))
                {
                    Close();
                }
            };
        }
    }

    /// <summary>Raised when input means the screensaver should end.</summary>
    public event EventHandler? ExitRequested;

    public bool IsPreview => previewParent != 0;

    public static ScreensaverForm CreateFullscreen(Rectangle screenBounds, InputExitGate gate) =>
        new(screenBounds, gate, 0);

    public static ScreensaverForm CreatePreview(nint parent) =>
        new(Rectangle.Empty, null, parent);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!IsPreview)
        {
            return;
        }

        // Become a child of the preview box and fill it.
        var style = (long)NativeMethods.GetWindowLongPtr(Handle, NativeMethods.GWL_STYLE);
        style = (style | NativeMethods.WS_CHILD) & ~NativeMethods.WS_POPUP;
        NativeMethods.SetWindowLongPtr(Handle, NativeMethods.GWL_STYLE, (nint)style);
        NativeMethods.SetParent(Handle, previewParent);
        if (NativeMethods.GetClientRect(previewParent, out var rect))
        {
            Bounds = new Rectangle(0, 0, rect.Right - rect.Left, rect.Bottom - rect.Top);
        }

        parentWatch?.Start();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (!IsPreview)
        {
            // Re-apply in case the window was resized while it moved to its monitor.
            Bounds = screenBounds;
        }
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        // Keep covering the monitor exactly rather than taking Windows' suggested size.
        e.Cancel = true;
        base.OnDpiChanged(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        RequestExit();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        RequestExit();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (gate is null)
        {
            return;
        }

        // Measure in device-independent pixels so the same hand movement counts on any monitor.
        var scale = DeviceDpi / 96.0;
        var position = Cursor.Position;
        if (gate.ShouldExitOnMove(position.X / scale, position.Y / scale))
        {
            RequestExit();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        var size = Math.Max(8f, ClientSize.Height / 24f);
        using var font = new Font("Segoe UI", size, FontStyle.Regular, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(Color.FromArgb(90, 255, 255, 255));
        using var format = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
        };
        g.DrawString("Pickleball Screensaver", font, brush, ClientRectangle, format);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            parentWatch?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void RequestExit()
    {
        // The preview box ignores input: Screen Saver Settings owns it.
        if (!IsPreview)
        {
            ExitRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
