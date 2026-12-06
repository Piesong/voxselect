using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;
using VoxSelect.Core;

namespace VoxSelect.Services;

/// <summary>
/// Registers exactly three global shortcuts with RegisterHotKey. No low-level keyboard hook is used.
/// </summary>
public sealed class HotkeyService : IDisposable
{
    private const int ReadId = 0x4A01;
    private const int StopId = 0x4A02;
    private const int NextVoiceId = 0x4A03;
    private static readonly IntPtr HwndMessage = new(-3);

    private readonly ILogService _log;
    private readonly HwndSource _sink;
    private HotkeyGesture? _read;
    private HotkeyGesture? _stop;
    private HotkeyGesture? _nextVoice;

    public event EventHandler? ReadPressed;
    public event EventHandler? StopPressed;
    public event EventHandler? NextVoicePressed;

    public HotkeyService(ILogService log)
    {
        _log = log;
        var parameters = new HwndSourceParameters("VoxSelect.HotkeySink")
        {
            Width = 0,
            Height = 0,
            WindowStyle = 0,
            ExtendedWindowStyle = 0,
            ParentWindow = HwndMessage
        };
        _sink = new HwndSource(parameters);
        _sink.AddHook(WndProc);
    }

    public HotkeyGesture? RegisteredRead => _read;
    public HotkeyGesture? RegisteredStop => _stop;
    public HotkeyGesture? RegisteredNextVoice => _nextVoice;
    public bool HasRegistrations => _read != null && _stop != null && _nextVoice != null;

    public bool TryRegister(
        HotkeyGesture read,
        HotkeyGesture stop,
        HotkeyGesture nextVoice,
        out string error)
    {
        error = string.Empty;
        if (read.Equals(stop) || read.Equals(nextVoice) || stop.Equals(nextVoice))
        {
            error = "The shortcuts must be different.";
            return false;
        }

        var previousRead = _read;
        var previousStop = _stop;
        var previousNext = _nextVoice;
        UnregisterAll();

        if (!RegisterOne(read, ReadId, out error))
        {
            RestorePrevious(previousRead, previousStop, previousNext);
            return false;
        }

        if (!RegisterOne(stop, StopId, out error))
        {
            UnregisterAll();
            RestorePrevious(previousRead, previousStop, previousNext);
            return false;
        }

        if (!RegisterOne(nextVoice, NextVoiceId, out error))
        {
            UnregisterAll();
            RestorePrevious(previousRead, previousStop, previousNext);
            return false;
        }

        _read = read;
        _stop = stop;
        _nextVoice = nextVoice;
        _log.Info($"Global shortcuts registered: read={read}, stop={stop}, nextVoice={nextVoice}.");
        return true;
    }

    private bool RegisterOne(HotkeyGesture gesture, int id, out string error)
    {
        error = string.Empty;
        var vk = (uint)KeyInterop.VirtualKeyFromKey(gesture.Key);
        var modifiers = (uint)gesture.Modifiers | NativeMethods.ModNoRepeat;
        if (vk == 0 || !NativeMethods.RegisterHotKey(_sink.Handle, id, modifiers, vk))
        {
            var code = Marshal.GetLastWin32Error();
            error = new Win32Exception(code).Message;
            return false;
        }

        return true;
    }

    private void RestorePrevious(
        HotkeyGesture? read,
        HotkeyGesture? stop,
        HotkeyGesture? nextVoice)
    {
        if (read != null && stop != null && nextVoice != null)
        {
            if (RegisterOne(read, ReadId, out _) &&
                RegisterOne(stop, StopId, out _) &&
                RegisterOne(nextVoice, NextVoiceId, out _))
            {
                _read = read;
                _stop = stop;
                _nextVoice = nextVoice;
                return;
            }

            UnregisterAll();
        }

        _read = null;
        _stop = null;
        _nextVoice = null;
    }

    public void UnregisterAll()
    {
        try
        {
            if (_sink.Handle != IntPtr.Zero)
            {
                NativeMethods.UnregisterHotKey(_sink.Handle, ReadId);
                NativeMethods.UnregisterHotKey(_sink.Handle, StopId);
                NativeMethods.UnregisterHotKey(_sink.Handle, NextVoiceId);
            }
        }
        catch (Exception ex)
        {
            _log.Warn("Could not unregister shortcuts.", ex);
        }

        _read = null;
        _stop = null;
        _nextVoice = null;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WmHotkey)
        {
            var id = wParam.ToInt32();
            if (id == ReadId)
            {
                _log.Info("Read shortcut pressed.");
                ReadPressed?.Invoke(this, EventArgs.Empty);
                handled = true;
            }
            else if (id == StopId)
            {
                _log.Info("Stop shortcut pressed.");
                StopPressed?.Invoke(this, EventArgs.Empty);
                handled = true;
            }
            else if (id == NextVoiceId)
            {
                _log.Info("Next voice shortcut pressed.");
                NextVoicePressed?.Invoke(this, EventArgs.Empty);
                handled = true;
            }
        }

        return IntPtr.Zero;
    }

    public void Dispose()
    {
        UnregisterAll();
        try
        {
            _sink.RemoveHook(WndProc);
            _sink.Dispose();
        }
        catch (Exception ex)
        {
            _log.Warn("Could not dispose the hotkey sink.", ex);
        }
    }
}
