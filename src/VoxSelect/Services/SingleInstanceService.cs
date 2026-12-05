using System;
using System.Threading;
using VoxSelect.Core;

namespace VoxSelect.Services;

/// <summary>
/// A named mutex prevents duplicate tray icons. A named auto-reset event wakes the existing
/// instance so a second launch can bring the settings window to the foreground.
/// </summary>
public sealed class SingleInstanceService : IDisposable
{
    private readonly Mutex _mutex;
    private readonly bool _ownsMutex;
    private readonly EventWaitHandle _activationEvent;
    private readonly CancellationTokenSource _shutdown = new();
    private Thread? _waitThread;
    private bool _disposed;

    public SingleInstanceService(string applicationId)
    {
        _mutex = new Mutex(true, @"Local\" + applicationId, out var createdNew);
        _ownsMutex = createdNew;
        _activationEvent = new EventWaitHandle(
            false,
            EventResetMode.AutoReset,
            @"Local\" + applicationId + ".Activate");
    }

    public bool IsFirstInstance => _ownsMutex;
    public event EventHandler? ActivationRequested;

    public void Listen()
    {
        if (!_ownsMutex || _waitThread != null)
        {
            return;
        }

        _waitThread = new Thread(WaitForActivation)
        {
            IsBackground = true,
            Name = "VoxSelect activation listener"
        };
        _waitThread.Start();
    }

    public void SignalExistingInstance()
    {
        try
        {
            _activationEvent.Set();
        }
        catch (Exception)
        {
            // The existing process may be shutting down; nothing else to do.
        }
    }

    private void WaitForActivation()
    {
        var handles = new WaitHandle[] { _activationEvent, _shutdown.Token.WaitHandle };
        while (!_shutdown.IsCancellationRequested)
        {
            var index = WaitHandle.WaitAny(handles);
            if (index == 0)
            {
                ActivationRequested?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                break;
            }
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        try
        {
            _shutdown.Cancel();
            _activationEvent.Set();
            _waitThread?.Join(1000);
        }
        catch
        {
            // Ignore shutdown races.
        }

        _activationEvent.Dispose();
        _shutdown.Dispose();
        if (_ownsMutex)
        {
            try
            {
                _mutex.ReleaseMutex();
            }
            catch
            {
                // Ignore.
            }
        }

        _mutex.Dispose();
    }
}
