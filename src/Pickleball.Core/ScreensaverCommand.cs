using System.Globalization;

namespace Pickleball.Core;

/// <summary>How Windows asked the screensaver to run.</summary>
public enum ScreensaverMode
{
    /// <summary>Open the Options dialog (<c>/c</c>, <c>/c:HWND</c>, or no argument).</summary>
    Configure,

    /// <summary>Run full screen on every monitor (<c>/s</c>).</summary>
    Fullscreen,

    /// <summary>Draw inside the preview box of Screen Saver Settings (<c>/p HWND</c>).</summary>
    Preview,

    /// <summary>The arguments can't be acted on (for example <c>/p</c> without a window); exit quietly.</summary>
    Invalid,
}

/// <summary>
/// The screensaver's command line, as Windows passes it: <c>/s</c>, <c>/p HWND</c> or
/// <c>/p:HWND</c>, <c>/c</c> or <c>/c:HWND</c>. Switches are case-insensitive and may start with
/// <c>/</c> or <c>-</c>. An empty or unknown command line opens Options, as Windows does when the
/// file is double-clicked or "Settings" is pressed on older versions.
/// </summary>
public readonly record struct ScreensaverCommand(ScreensaverMode Mode, nint WindowHandle)
{
    public static ScreensaverCommand Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        if (args.Count == 0)
        {
            return new(ScreensaverMode.Configure, 0);
        }

        var first = args[0].Trim();
        if (first.Length < 2 || (first[0] != '/' && first[0] != '-'))
        {
            return new(ScreensaverMode.Configure, 0);
        }

        var letter = char.ToLowerInvariant(first[1]);
        // The handle is either attached ("/p:1234", "/c:1234") or the next argument ("/p 1234").
        string? handleText = first.Length > 2
            ? first[2..].TrimStart(':')
            : (args.Count > 1 ? args[1] : null);

        switch (letter)
        {
            case 's':
                return new(ScreensaverMode.Fullscreen, 0);

            case 'p':
                return TryParseHandle(handleText, out var preview) && preview != 0
                    ? new(ScreensaverMode.Preview, preview)
                    : new(ScreensaverMode.Invalid, 0);

            case 'c':
                // The owner window is optional; a bad one only means the dialog has no owner.
                return new(ScreensaverMode.Configure, TryParseHandle(handleText, out var owner) ? owner : 0);

            default:
                return new(ScreensaverMode.Configure, 0);
        }
    }

    private static bool TryParseHandle(string? text, out nint handle)
    {
        handle = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        // Windows passes window handles in decimal. Read them unsigned so a handle with the
        // high bit set still round-trips on 64-bit.
        if (!ulong.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var value))
        {
            return false;
        }

        handle = unchecked((nint)value);
        return true;
    }
}
