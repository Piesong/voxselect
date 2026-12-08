using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Threading;
using VoxSelect.Core;

namespace VoxSelect.Services;

/// <summary>
/// Keeps the idle working set in check. WPF and the speech/UIA stacks keep some
/// JIT, COM and renderer pages alive; this service releases idle pages and logs
/// the before/after numbers. It never runs while speech is active and never
/// touches selected text or user data.
/// </summary>
public sealed class MemoryTrimService : IDisposable
{
    private readonly ILogService _log;
    private readonly Func<bool> _canTrim;
    private readonly DispatcherTimer _timer;
    private DispatcherTimer? _startupTimer;
    private readonly object _sync = new();
    private bool _trimming;
    private DateTime _lastTrimUtc = DateTime.MinValue;

    public MemoryTrimService(ILogService log, Func<bool> canTrim)
    {
        _log = log;
        _canTrim = canTrim;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(10) };
        _timer.Tick += (_, _) => TrimIfIdle("periodic");
    }

    public void Start()
    {
        _timer.Start();
        // Trim once after startup settles, but leave the first few seconds for
        // JIT and the initial voice enumeration to finish.
        _startupTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(45) };
        _startupTimer.Tick += (_, _) =>
        {
            _startupTimer?.Stop();
            TrimIfIdle("startup");
        };
        _startupTimer.Start();
    }

    public void TrimIfIdle(string reason)
    {
        if (!_canTrim())
        {
            return;
        }

        Trim(reason, force: false);
    }

    public void TrimNow(string reason)
    {
        if (!_canTrim())
        {
            return;
        }

        Trim(reason, force: true);
    }

    private void Trim(string reason, bool force)
    {
        lock (_sync)
        {
            if (_trimming)
            {
                return;
            }

            if (!force && DateTime.UtcNow - _lastTrimUtc < TimeSpan.FromMinutes(5))
            {
                return;
            }

            _trimming = true;
        }

        var process = Process.GetCurrentProcess();
        var beforeWorkingSet = process.WorkingSet64;
        var beforePrivate = process.PrivateMemorySize64;

        _ = Task.Run(() =>
        {
            try
            {
                GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
                GC.WaitForPendingFinalizers();
                GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
                NativeMethods.EmptyWorkingSet(process.Handle);
            }
            catch (Exception ex)
            {
                _log.Warn("Idle memory trim failed.", ex);
            }
            finally
            {
                process.Refresh();
                var afterWorkingSet = process.WorkingSet64;
                var afterPrivate = process.PrivateMemorySize64;
                _lastTrimUtc = DateTime.UtcNow;
                lock (_sync)
                {
                    _trimming = false;
                }

                _log.Info(
                    $"Memory trim ({reason}): working set {ToMb(beforeWorkingSet)} -> {ToMb(afterWorkingSet)} MB; " +
                    $"private {ToMb(beforePrivate)} -> {ToMb(afterPrivate)} MB.");
                process.Dispose();
            }
        });
    }

    private static string ToMb(long bytes) => Math.Round(bytes / 1024d / 1024d, 1).ToString("0.0");

    public void Dispose()
    {
        _timer.Stop();
        _startupTimer?.Stop();
    }
}
