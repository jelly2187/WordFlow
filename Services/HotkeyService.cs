using System.Windows.Input;
using System.Windows.Interop;

namespace WordFlow.Services;

public sealed class HotkeyService(Action onPressed) : IDisposable
{
    private HwndSource? _source;
    private int _id = 9001;
    private (uint Modifiers, uint Key)? _current;

    public void Attach(System.Windows.Window window)
    {
        _source = HwndSource.FromHwnd(new WindowInteropHelper(window).EnsureHandle());
        _source.AddHook(WndProc);
    }

    public bool TrySet(string? shortcut)
    {
        if (_source == null) return false;
        if (shortcut == null)
        {
            if (_current != null) NativeMethods.UnregisterHotKey(_source.Handle, _id);
            _current = null;
            return true;
        }
        if (!TryParse(shortcut, out var modifiers, out var key)) return false;
        if (_current == (modifiers, key)) return true;

        // Keep the previous binding live until Windows accepts the replacement.
        var nextId = _id == 9001 ? 9002 : 9001;
        if (!NativeMethods.RegisterHotKey(_source.Handle, nextId, modifiers | NativeMethods.MOD_NOREPEAT, key))
            return false;
        if (_current != null) NativeMethods.UnregisterHotKey(_source.Handle, _id);
        _id = nextId;
        _current = (modifiers, key);
        return true;
    }

    public void Dispose()
    {
        if (_source is { IsDisposed: false })
        {
            TrySet(null);
            _source.RemoveHook(WndProc);
        }
        _source = null;
    }

    private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY && wParam == _id && _current != null)
        {
            handled = true;
            onPressed();
        }
        return 0;
    }

    public static bool TryParse(string? shortcut, out uint modifiers, out uint key)
    {
        modifiers = key = 0;
        if (string.IsNullOrWhiteSpace(shortcut)) return false;
        var parts = shortcut.Split('+', StringSplitOptions.TrimEntries);
        foreach (var part in parts[..^1])
        {
            uint flag = part.ToUpperInvariant() switch
            {
                "ALT" => 1, "CTRL" or "CONTROL" => 2, "SHIFT" => 4, "WIN" or "WINDOWS" => 8, _ => 0
            };
            if (flag == 0 || (modifiers & flag) != 0) return false;
            modifiers |= flag;
        }

        var name = parts[^1].ToUpperInvariant();
        if (name.Length == 1 && char.IsAsciiDigit(name[0])) name = "D" + name;
        if (modifiers == 0 || !Enum.TryParse<Key>(name, true, out var parsed)
            || !parsed.ToString().Equals(name, StringComparison.OrdinalIgnoreCase)
            || parsed is not (>= Key.A and <= Key.Z or >= Key.D0 and <= Key.D9 or >= Key.F1 and <= Key.F11 or Key.Space))
            return false;
        if (modifiers == 2 && parsed is Key.C or Key.X or Key.V or Key.A or Key.Z or Key.Y) return false;
        key = (uint)KeyInterop.VirtualKeyFromKey(parsed);
        return key != 0;
    }
}
