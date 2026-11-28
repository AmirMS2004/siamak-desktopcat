namespace Siamak.Core.Input;

/// <summary>
/// Maps a physical key (hardware scan code, set 1) to a key on Siamak's mini keyboard.
/// Scan codes are physical positions, so the result is the same for Persian, English or any layout.
/// Keys the mini keyboard doesn't have (F-keys, arrows, numpad…) go to the nearest sensible key.
/// </summary>
public static class ScanCodeMap
{
    private static readonly Dictionary<int, string> Normal = Build();

    private static readonly Dictionary<int, string> Extended = new()
    {
        [0x1D] = "CTRLR", [0x38] = "ALTR", [0x5B] = "WIN", [0x5C] = "WIN", [0x5D] = "FN",
        [0x1C] = "↵", [0x35] = "/",                                  // numpad enter, numpad /
        [0x48] = "SHIFTR", [0x4B] = "SHIFTR", [0x4D] = "SHIFTR", [0x50] = "SHIFTR", // arrows
        [0x47] = "\\", [0x4F] = "\\", [0x49] = "\\", [0x51] = "\\", [0x52] = "\\", // home end pgup pgdn ins
        [0x53] = "⌫",                                                // delete
        [0x36] = "SHIFTR",                                           // right Shift, when reported as extended
    };

    public static string? ToKeyId(int scanCode, bool extended) =>
        (extended ? Extended : Normal).TryGetValue(scanCode, out var id) ? id : null;

    private static Dictionary<int, string> Build()
    {
        var m = new Dictionary<int, string>
        {
            [0x01] = "ESC", [0x0C] = "-", [0x0D] = "=", [0x0E] = "⌫", [0x0F] = "TAB",
            [0x1A] = "[", [0x1B] = "]", [0x1C] = "↵", [0x1D] = "CTRL",
            [0x27] = ";", [0x28] = "'", [0x29] = "ESC", [0x2A] = "SHIFT", [0x2B] = "\\",
            [0x33] = ",", [0x34] = ".", [0x35] = "/", [0x36] = "SHIFTR",
            [0x38] = "ALT", [0x39] = "SPACE", [0x3A] = "CAPS",
            [0x57] = "-", [0x58] = "=",                                 // F11, F12
            // numpad (without NumLock extension)
            [0x47] = "7", [0x48] = "8", [0x49] = "9", [0x4A] = "-", [0x4B] = "4", [0x4C] = "5",
            [0x4D] = "6", [0x4E] = "=", [0x4F] = "1", [0x50] = "2", [0x51] = "3", [0x52] = "0",
            [0x53] = ".", [0x37] = "8",
        };
        Row(m, 0x02, "1234567890");
        Row(m, 0x10, "QWERTYUIOP");
        Row(m, 0x1E, "ASDFGHJKL");
        Row(m, 0x2C, "ZXCVBNM");
        Row(m, 0x3B, "1234567890");                                     // F1–F10 → number row
        return m;
    }

    private static void Row(Dictionary<int, string> m, int first, string keys)
    {
        for (var i = 0; i < keys.Length; i++) m[first + i] = keys[i].ToString();
    }
}
