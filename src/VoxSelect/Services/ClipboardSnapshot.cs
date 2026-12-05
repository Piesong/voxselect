using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using VoxSelect.Core;

namespace VoxSelect.Services;

/// <summary>
/// Copies clipboard formats into memory before the app sends Ctrl+C, then restores them.
/// If any format cannot be copied safely, the snapshot is marked incomplete and the caller
/// must not touch the clipboard at all.
/// </summary>
internal sealed class ClipboardSnapshot
{
    private const long MaxBytes = 24 * 1024 * 1024;
    private readonly List<ClipboardEntry> _entries = new();
    private long _bytes;

    public bool IsComplete { get; private set; }
    public int FormatCount => _entries.Count;

    public static ClipboardSnapshot Capture()
    {
        var snapshot = new ClipboardSnapshot();
        try
        {
            var data = Clipboard.GetDataObject();
            if (data == null)
            {
                snapshot.IsComplete = true;
                return snapshot;
            }

            foreach (var format in data.GetFormats(false))
            {
                try
                {
                    var value = data.GetData(format, false);
                    if (value == null)
                    {
                        continue;
                    }

                    var copy = CloneValue(value, ref snapshot._bytes);
                    if (copy == null)
                    {
                        snapshot.IsComplete = false;
                        return snapshot;
                    }

                    if (snapshot._bytes > MaxBytes)
                    {
                        snapshot.IsComplete = false;
                        return snapshot;
                    }

                    snapshot._entries.Add(new ClipboardEntry(format, copy));
                }
                catch
                {
                    snapshot.IsComplete = false;
                    return snapshot;
                }
            }

            snapshot.IsComplete = true;
            return snapshot;
        }
        catch
        {
            snapshot.IsComplete = false;
            return snapshot;
        }
    }

    public bool Restore(ILogService log)
    {
        if (!IsComplete)
        {
            return false;
        }

        try
        {
            if (_entries.Count == 0)
            {
                Clipboard.Clear();
                return true;
            }

            var data = new DataObject();
            foreach (var entry in _entries)
            {
                data.SetData(entry.Format, entry.Value, false);
            }

            Clipboard.SetDataObject(data, true);
            return true;
        }
        catch (Exception ex)
        {
            log.Warn("Could not restore the previous clipboard contents.", ex);
            return false;
        }
    }

    private static object? CloneValue(object value, ref long bytes)
    {
        switch (value)
        {
            case string text:
                bytes += text.Length * 2L;
                return text;
            case string[] strings:
                bytes += strings.Length * 32L;
                return (string[])strings.Clone();
            case byte[] buffer:
                bytes += buffer.Length;
                return (byte[])buffer.Clone();
            case MemoryStream stream:
                var streamCopy = new MemoryStream(stream.ToArray());
                bytes += streamCopy.Length;
                return streamCopy;
            case Stream stream:
                using (var memory = new MemoryStream())
                {
                    stream.CopyTo(memory);
                    bytes += memory.Length;
                    return new MemoryStream(memory.ToArray());
                }
            case BitmapSource bitmap:
                var bitmapCopy = bitmap.Clone();
                bitmapCopy.Freeze();
                bytes += Math.Max(1, bitmapCopy.PixelWidth * bitmapCopy.PixelHeight * 4L);
                return bitmapCopy;
            case Bitmap bitmap:
                var copy = new Bitmap(bitmap);
                bytes += Math.Max(1, copy.Width * copy.Height * 4L);
                return copy;
            case Array array:
                bytes += Math.Max(1, array.Length * 8L);
                return array.Clone();
            default:
                return null;
        }
    }

    private sealed class ClipboardEntry
    {
        public ClipboardEntry(string format, object value)
        {
            Format = format;
            Value = value;
        }

        public string Format { get; }
        public object Value { get; }
    }
}
