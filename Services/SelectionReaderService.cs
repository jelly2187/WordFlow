using System.Windows;
using System.Windows.Automation;
using System.Runtime.InteropServices;

namespace WordFlow.Services;

public sealed class SelectionReaderService
{
    public async Task<string> ReadSelectedTextAsync()
    {
        var automationText = TryReadAutomationSelection();
        if (!string.IsNullOrWhiteSpace(automationText))
        {
            return automationText.Trim();
        }

        return await CopySelectionViaClipboardAsync();
    }

    private static string TryReadAutomationSelection()
    {
        try
        {
            var focused = AutomationElement.FocusedElement;
            if (focused is null)
            {
                return "";
            }

            if (!focused.TryGetCurrentPattern(TextPattern.Pattern, out var patternObj))
            {
                return "";
            }

            var pattern = (TextPattern)patternObj;
            var selected = pattern.GetSelection();
            return string.Join(Environment.NewLine, selected.Select(x => x.GetText(-1))).Trim();
        }
        catch
        {
            return "";
        }
    }

    private static async Task<string> CopySelectionViaClipboardAsync()
    {
        string? original = null;
        try
        {
            if (System.Windows.Clipboard.ContainsText())
            {
                original = System.Windows.Clipboard.GetText();
            }

            System.Windows.Clipboard.Clear();
            SendCopyGesture();
            await Task.Delay(120);
            return System.Windows.Clipboard.ContainsText() ? System.Windows.Clipboard.GetText().Trim() : "";
        }
        catch
        {
            return "";
        }
        finally
        {
            if (original is not null)
            {
                try
                {
                    System.Windows.Clipboard.SetText(original);
                }
                catch
                {
                    // Leave the captured clipboard value if restoring fails.
                }
            }
        }
    }

    private static void SendCopyGesture()
    {
        const ushort vkControl = 0x11;
        const ushort vkC = 0x43;
        const uint inputKeyboard = 1;
        const uint keyUp = 0x0002;

        var inputs = new[]
        {
            Key(vkControl, 0),
            Key(vkC, 0),
            Key(vkC, keyUp),
            Key(vkControl, keyUp)
        };
        NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeMethods.Input>());

        static NativeMethods.Input Key(ushort vk, uint flags) => new()
        {
            Type = inputKeyboard,
            U = new NativeMethods.InputUnion
            {
                Ki = new NativeMethods.KeyboardInput { Vk = vk, Flags = flags }
            }
        };
    }
}
