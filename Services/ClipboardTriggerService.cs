using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using WordFlow.Models;

namespace WordFlow.Services;

public sealed class ClipboardTriggerService : IDisposable
{
    private readonly SettingsService _settingsService;
    private readonly Action<string> _onTextCaptured;
    private readonly NativeMethods.LowLevelKeyboardProc _callback;
    private nint _hook;
    private DateTimeOffset _lastCopyAt = DateTimeOffset.MinValue;

    public ClipboardTriggerService(SettingsService settingsService, Action<string> onTextCaptured)
    {
        _settingsService = settingsService;
        _onTextCaptured = onTextCaptured;
        _callback = HookCallback;
    }

    public void Start()
    {
        if (_hook != nint.Zero)
        {
            return;
        }

        using var process = Process.GetCurrentProcess();
        using var module = process.MainModule;
        _hook = NativeMethods.SetWindowsHookEx(
            NativeMethods.WH_KEYBOARD_LL,
            _callback,
            NativeMethods.GetModuleHandle(module?.ModuleName),
            0);
    }

    public void Dispose()
    {
        if (_hook != nint.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_hook);
            _hook = nint.Zero;
        }
    }

    private nint HookCallback(int nCode, nint wParam, nint lParam)
    {
        if (nCode >= 0
            && (wParam == NativeMethods.WM_KEYDOWN || wParam == NativeMethods.WM_SYSKEYDOWN)
            && !_settingsService.Current.IsPaused)
        {
            var data = Marshal.PtrToStructure<NativeMethods.KbdLlHookStruct>(lParam);
            if (data.VkCode == (uint)KeyInterop.VirtualKeyFromKey(Key.C) && IsCtrlDown())
            {
                var now = DateTimeOffset.Now;
                if ((now - _lastCopyAt).TotalMilliseconds <= _settingsService.Current.DoubleCopyWindowMs)
                {
                    System.Windows.Application.Current.Dispatcher.BeginInvoke(async () =>
                    {
                        await Task.Delay(80);
                        TryReadClipboard();
                    });
                }

                _lastCopyAt = now;
            }
        }

        return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    private static bool IsCtrlDown()
    {
        const int vkControl = 0x11;
        return (NativeMethods.GetKeyState(vkControl) & 0x8000) != 0;
    }

    private void TryReadClipboard()
    {
        try
        {
            if (System.Windows.Clipboard.ContainsText())
            {
                var text = System.Windows.Clipboard.GetText()?.Trim();
                if (!string.IsNullOrWhiteSpace(text))
                {
                    _onTextCaptured(text);
                }
            }
        }
        catch
        {
            // Clipboard can be temporarily locked by another process; ignore this trigger.
        }
    }
}
