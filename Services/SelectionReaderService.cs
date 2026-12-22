using System.Windows.Automation;

namespace WordFlow.Services;

public sealed class SelectionReaderService
{
    private Task<string>? _pending;

    public async Task<string> ReadAsync(nint foreground)
    {
        // A stalled accessibility provider must not block the dispatcher or spawn unlimited workers.
        if (foreground == 0 || _pending is { IsCompleted: false }) return "";
        _pending = Task.Run(() => ReadSelection(foreground));
        try
        {
            return await _pending.WaitAsync(TimeSpan.FromMilliseconds(650));
        }
        catch (TimeoutException) { return ""; }
    }

    private static string ReadSelection(nint foreground)
    {
        try
        {
            if (NativeMethods.GetForegroundWindow() != foreground) return "";
            return ReadElement(AutomationElement.FocusedElement);
        }
        catch (Exception) { return ""; } // Providers can disappear or reject access.
    }

    internal static string ReadElement(AutomationElement? element)
    {
        for (var depth = 0; element != null && depth < 5; depth++)
        {
            if (element.Current.IsPassword) return "";
            if (element.TryGetCurrentPattern(TextPattern.Pattern, out var raw))
            {
                var ranges = ((TextPattern)raw).GetSelection();
                var text = string.Join(Environment.NewLine, ranges.Select(r => r.GetText(-1)));
                if (!string.IsNullOrWhiteSpace(text)) return text;
            }
            element = TreeWalker.ControlViewWalker.GetParent(element);
        }
        return "";
    }
}
