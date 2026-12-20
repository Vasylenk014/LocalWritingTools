using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using Clipboard = System.Windows.Clipboard;

namespace WritingTools.Services;

public class GlobalHotkeyService : IDisposable
{
    private const int HOTKEY_ALT_SHIFT_G = 9001;
    private const int HOTKEY_CTRL_ALT_G = 9002;

    private HwndSource? _source;
    private IntPtr _hwnd;
    private bool _isDisposed;
    private bool _isHandlingHotkey;

    public event Action<string?>? HotkeyTriggered;

    public void Register(Window window)
    {
        var helper = new WindowInteropHelper(window);
        _hwnd = helper.Handle;

        _source = HwndSource.FromHwnd(_hwnd);
        _source?.AddHook(HwndHook);

        // Register Alt+Shift+G (0x47 = 'G')
        NativeMethods.RegisterHotKey(
            _hwnd,
            HOTKEY_ALT_SHIFT_G,
            NativeMethods.MOD_ALT | NativeMethods.MOD_SHIFT | NativeMethods.MOD_NOREPEAT,
            0x47
        );

        // Register Ctrl+Alt+G as alternative
        NativeMethods.RegisterHotKey(
            _hwnd,
            HOTKEY_CTRL_ALT_G,
            NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT,
            0x47
        );
    }

    public void Unregister()
    {
        if (_hwnd != IntPtr.Zero)
        {
            NativeMethods.UnregisterHotKey(_hwnd, HOTKEY_ALT_SHIFT_G);
            NativeMethods.UnregisterHotKey(_hwnd, HOTKEY_CTRL_ALT_G);
            _source?.RemoveHook(HwndHook);
            _source = null;
            _hwnd = IntPtr.Zero;
        }
    }

    private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY)
        {
            int id = wParam.ToInt32();
            if (id == HOTKEY_ALT_SHIFT_G || id == HOTKEY_CTRL_ALT_G)
            {
                handled = true;
                if (!_isHandlingHotkey)
                {
                    _ = OnHotkeyPressedAsync();
                }
            }
        }
        return IntPtr.Zero;
    }

    private async Task OnHotkeyPressedAsync()
    {
        _isHandlingHotkey = true;
        try
        {
            // If our own window is already the active foreground window, simply toggle/activate without sending synthetic Ctrl+C
            if (_hwnd != IntPtr.Zero && NativeMethods.GetForegroundWindow() == _hwnd)
            {
                HotkeyTriggered?.Invoke(null);
                return;
            }

            // 1. Wait briefly (up to 180ms) for physical Alt / Shift keys to be released by the user
            for (int i = 0; i < 12 && NativeMethods.AreAltOrShiftDown(); i++)
            {
                await Task.Delay(15);
            }

            // 2. Capture clipboard sequence number BEFORE sending Ctrl+C so we never grab stale old clipboard data
            uint seqBefore = NativeMethods.GetClipboardSequenceNumber();

            // 3. Release any remaining modifier state and simulate clean Ctrl+C in active external app
            NativeMethods.SimulateCopy();

            // 4. Poll up to 225ms for target application to update the Windows clipboard
            bool clipboardUpdated = false;
            for (int i = 0; i < 15; i++)
            {
                await Task.Delay(15);
                if (NativeMethods.GetClipboardSequenceNumber() != seqBefore)
                {
                    clipboardUpdated = true;
                    break;
                }
            }

            string? copiedText = null;
            if (clipboardUpdated)
            {
                // Retry clipboard read up to 3 times in case target app momentarily holds clipboard lock
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    try
                    {
                        if (Clipboard.ContainsText())
                        {
                            copiedText = Clipboard.GetText();
                        }
                        break;
                    }
                    catch
                    {
                        await Task.Delay(20);
                    }
                }
            }

            HotkeyTriggered?.Invoke(copiedText);
        }
        finally
        {
            _isHandlingHotkey = false;
        }
    }

    public void Dispose()
    {
        if (!_isDisposed)
        {
            Unregister();
            _isDisposed = true;
        }
    }
}
