using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Automation;
using static WordFlow.Services.NativeMethods;

namespace WordFlow.Services;

public sealed class SelectionReaderService
{
    private Task<string?>? _pending;

    public async Task<string> ReadAsync(nint foreground, Func<bool>? stillCurrent = null)
    {
        if (foreground == 0 || GetForegroundWindow() != foreground || _pending is { IsCompleted: false }) return "";
        var focus = FocusedWindow();
        bool IsCurrent() => (stillCurrent?.Invoke() ?? true) && GetForegroundWindow() == foreground
            && (focus == 0 || focus == FocusedWindow());

        try
        {
            // Null means protected or inaccessible. Only an empty, unprotected selection permits copy.
            _pending = Task.Run(() => ReadSelection(foreground));
            var text = await _pending.WaitAsync(TimeSpan.FromMilliseconds(650));
            if (text == null || !IsCurrent()) return "";
            if (!string.IsNullOrWhiteSpace(text)) return text;
            if (focus == 0 || IsTerminal(foreground) || IsTerminal(focus)) return "";
            return await CopySelectionAsync(foreground, focus, IsCurrent);
        }
        catch (TimeoutException) { return ""; }
        catch (ExternalException) { return ""; }
    }

    private static nint FocusedWindow()
    {
        var info = new GuiThreadInfo { Size = (uint)Marshal.SizeOf<GuiThreadInfo>() };
        return GetGUIThreadInfo(0, ref info) ? info.Focus : 0;
    }

    private static bool IsTerminal(nint handle)
    {
        var name = new StringBuilder(128);
        GetClassName(handle, name, name.Capacity);
        return name.ToString() is "ConsoleWindowClass" or "CASCADIA_HOSTING_WINDOW_CLASS"
            or "PseudoConsoleWindow" or "mintty" or "PuTTY";
    }

    private static string? ReadSelection(nint foreground)
    {
        try
        {
            if (GetForegroundWindow() != foreground) return null;
            return ReadElement(AutomationElement.FocusedElement);
        }
        catch (Exception) { return null; }
    }

    internal static string? ReadElement(AutomationElement? element)
    {
        if (element == null) return null;
        for (var depth = 0; element != null && depth < 5; depth++)
        {
            if (element.Current.IsPassword) return null;
            if (element.TryGetCurrentPattern(TextPattern.Pattern, out var raw))
            {
                var ranges = ((TextPattern)raw).GetSelection();
                var text = string.Join(Environment.NewLine, ranges.Select(r => r.GetText(-1)));
                if (!string.IsNullOrWhiteSpace(text)) return text;
            }
            if (element.Current.ControlType == ControlType.Window) break;
            element = TreeWalker.ControlViewWalker.GetParent(element);
        }
        return "";
    }

    private static bool ModifiersDown() => GetAsyncKeyState(0x12) < 0 || GetAsyncKeyState(0x11) < 0
        || GetAsyncKeyState(0x10) < 0 || GetAsyncKeyState(0x5B) < 0 || GetAsyncKeyState(0x5C) < 0;

    private static uint ProcessOf(nint hwnd)
    {
        GetWindowThreadProcessId(hwnd, out var process);
        return process;
    }

    private static async Task<string> CopySelectionAsync(nint foreground, nint focus, Func<bool> isCurrent)
    {
        // Do not turn Alt+3 into Alt+Ctrl+C, or send keys to an app the user just switched to.
        for (var i = 0; ModifiersDown() && i < 60 && isCurrent(); i++) await Task.Delay(15);
        if (ModifiersDown() || !isCurrent()) return "";
        var before = GetClipboardSequenceNumber();
        if (before == 0 || !SendCopy()) return "";

        // Never clear the clipboard or restore an old snapshot over a newer user copy.
        for (var i = 0; i < 32; i++)
        {
            await Task.Delay(15);
            if (!isCurrent()) return "";
            var sequence = GetClipboardSequenceNumber();
            if (sequence == 0 || sequence == before) continue;
            var owner = ProcessOf(GetClipboardOwner());
            if (owner == 0) continue;
            if (owner != ProcessOf(foreground) && owner != ProcessOf(focus)) return "";
            try
            {
                var text = System.Windows.Clipboard.GetText();
                if (GetClipboardSequenceNumber() == sequence && !string.IsNullOrWhiteSpace(text)) return text;
            }
            catch (ExternalException) { /* The source may still be publishing the text. */ }
        }
        return "";
    }

    private static bool SendCopy()
    {
        const ushort control = 0x11, c = 0x43;
        Input[] keys = [Input.Key(control), Input.Key(c), Input.Key(c, true), Input.Key(control, true)];
        int size = Marshal.SizeOf<Input>();
        var sent = SendInput((uint)keys.Length, keys, size);
        if (sent == keys.Length) return true;
        if (sent > 0)
        {
            Input[] release = sent == 2 ? [Input.Key(c, true), Input.Key(control, true)] : [Input.Key(control, true)];
            SendInput((uint)release.Length, release, size);
        }
        return false;
    }
}
