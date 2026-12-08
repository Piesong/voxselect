using System;
using System.Threading.Tasks;
using VoxSelect.Core;
using Windows.ApplicationModel;
using Windows.Foundation;

namespace VoxSelect.Services;

/// <summary>
/// Store/MSIX startup uses the packaged windows.startupTask extension. HKCU Run
/// is ignored for packaged apps, which is why the Store build previously did not
/// appear in Task Manager → Startup apps.
/// </summary>
public sealed class PackagedStartupService : IStartupService
{
    public const string TaskId = "VoxSelectStartup";

    private readonly ILogService _log;

    public PackagedStartupService(ILogService log)
    {
        _log = log;
    }

    public static bool IsPackaged
    {
        get
        {
            try
            {
                var length = 0;
                var result = NativeMethods.GetCurrentPackageFullName(ref length, null);
                return result != 15700; // APPMODEL_ERROR_NO_PACKAGE
            }
            catch
            {
                return false;
            }
        }
    }

    public bool IsEnabled(string executablePath)
    {
        try
        {
            var state = GetTask().State;
            return state == StartupTaskState.Enabled;
        }
        catch (Exception ex)
        {
            _log.Warn("Could not read the packaged startup task state.", ex);
            return false;
        }
    }

    public bool SetEnabled(bool enabled, string executablePath, out string error)
    {
        error = string.Empty;
        try
        {
            var task = GetTask();
            if (enabled)
            {
                var state = RunAsync(task.RequestEnableAsync);
                if (state == StartupTaskState.DisabledByUser)
                {
                    error = "Windows disabled this startup task. Enable VoxSelect in Task Manager > Startup apps.";
                    return false;
                }

                if (state != StartupTaskState.Enabled)
                {
                    error = "Windows did not enable the startup task.";
                    return false;
                }
            }
            else
            {
                task.Disable();
            }

            return true;
        }
        catch (Exception ex)
        {
            _log.Warn("Could not change the packaged startup task.", ex);
            error = ex.Message;
            return false;
        }
    }

    private static StartupTask GetTask() =>
        RunAsync(() => StartupTask.GetAsync(TaskId));

    private static T RunAsync<T>(Func<IAsyncOperation<T>> operation)
    {
        // WinRT async operations must not be waited on from the WPF dispatcher.
        return Task.Run(() => operation().AsTask()).GetAwaiter().GetResult();
    }
}
