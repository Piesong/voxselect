using System;

namespace VoxSelect.Core;

public interface ILogService
{
    string LogDirectory { get; }
    void Info(string message);
    void Warn(string message, Exception? exception = null);
    void Error(string message, Exception? exception = null);
    void Flush();
}
