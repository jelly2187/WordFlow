using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace WordFlow.Services;

public sealed class HotkeyService : IDisposable
{
    private const int HotkeyId = 9001;
    private readonly SettingsService _settingsService;
    private readonly SelectionReaderService _selectionReader;
    private readonly Action<string> _onTextCaptured;
    private HwndSource? _source;

    public HotkeyService(SettingsService settingsService, SelectionReaderService selectionReader, Action<string> onTextCaptured)
    {
        _settingsService = settingsService;
        _selectionReader = selectionReader;
        _onTextCaptured = onTextCaptured;
    }

    public void Register(Window window)
    {
        var helper = new WindowInteropHelper(window);
        _source = HwndSource.FromHwnd(helper.Handle);
        _source?.AddHook(WndProc);

        if (TryParseHotkey(_settingsService.Current.Hotkey, out var modifiers, out var key))
        {
            NativeMethods.RegisterHotKey(helper.Handle, HotkeyId, modifiers, key);
        }
    }

    public void Refresh(Window window)
    {
        Dispose();
        Register(window);
    }

    public void Dispose()
    {
        if (_source is not null)
        {
            NativeMethods.UnregisterHotKey(_source.Handle, HotkeyId);
            _source.RemoveHook(WndProc);
            _source = null;
        }
    }

    private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY && wParam.ToInt32() == HotkeyId && !_settingsService.Current.IsPaused)
        {
            handled = true;
            System.Windows.Application.Current.Dispatcher.BeginInvoke(async () =>
            {
                var text = await _selectionReader.ReadSelectedTextAsync();
                if (!string.IsNullOrWhiteSpace(text))
                {
                    _onTextCaptured(text);
                }
            });
        }

        return nint.Zero;
    }

    private static bool TryParseHotkey(string hotkey, out uint modifiers, out uint key)
    {
        modifiers = 0;
        key = 0;

        var parts = hotkey.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var part in parts)
        {
            if (part.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) || part.Equals("Control", StringComparison.OrdinalIgnoreCase))
            {
                modifiers |= NativeMethods.MOD_CONTROL;
            }
            else if (part.Equals("Alt", StringComparison.OrdinalIgnoreCase))
            {
                modifiers |= NativeMethods.MOD_ALT;
            }
            else if (part.Equals("Shift", StringComparison.OrdinalIgnoreCase))
            {
                modifiers |= NativeMethods.MOD_SHIFT;
            }
            else if (part.Equals("Win", StringComparison.OrdinalIgnoreCase))
            {
                modifiers |= NativeMethods.MOD_WIN;
            }
            else if (Enum.TryParse<Key>(part, ignoreCase: true, out var parsedKey))
            {
                key = (uint)KeyInterop.VirtualKeyFromKey(parsedKey);
            }
        }

        return key != 0;
    }
}
