using System;
using System.Collections.Generic;
using System.Linq;
using System.Speech.Synthesis;
using VoxSelect.Core;

namespace VoxSelect.Services;

public sealed class TtsStateChangedEventArgs : EventArgs
{
    public TtsStateChangedEventArgs(bool isSpeaking, string? error)
    {
        IsSpeaking = isSpeaking;
        Error = error;
    }

    public bool IsSpeaking { get; }
    public string? Error { get; }
}

public interface ITtsService : IDisposable
{
    event EventHandler<TtsStateChangedEventArgs>? StateChanged;
    bool IsSpeaking { get; }
    IReadOnlyList<VoiceOption> GetVoices();
    VoiceOption? SelectedVoice { get; }
    bool SelectVoice(string name);
    void Configure(ReadingProfile profile);
    bool Speak(string text);
    void Stop();
}

/// <summary>
/// Windows SAPI 5 via System.Speech (part of .NET Framework). No third-party runtime dependency.
/// One Prompt is queued per utterance; chunks keep long selections responsive and avoid SSML size limits.
/// </summary>
public sealed class SapiTtsService : ITtsService
{
    private readonly ILogService _log;
    private readonly SpeechSynthesizer _synth;
    private readonly object _sync = new();
    private Prompt? _activePrompt;
    private bool _isSpeaking;
    private int _pitch;
    private bool _disposed;
    private bool _audioAvailable = true;

    public SapiTtsService(ILogService log)
    {
        _log = log;
        _synth = new SpeechSynthesizer();
        try
        {
            _synth.SetOutputToDefaultAudioDevice();
        }
        catch (Exception ex)
        {
            _audioAvailable = false;
            _log.Error("No usable default audio output was found.", ex);
        }
        _synth.SpeakCompleted += OnSpeakCompleted;
        _synth.SpeakStarted += OnSpeakStarted;
    }

    public event EventHandler<TtsStateChangedEventArgs>? StateChanged;

    public bool IsSpeaking => _isSpeaking;
    public VoiceOption? SelectedVoice { get; private set; }

    public IReadOnlyList<VoiceOption> GetVoices()
    {
        try
        {
            return _synth.GetInstalledVoices()
                .Where(v => v.Enabled)
                .Select(v =>
                {
                    var info = v.VoiceInfo;
                    var display = string.IsNullOrWhiteSpace(info.Description) ? info.Name : info.Description;
                    return new VoiceOption(info.Name, display, info.Culture.Name, info.Gender.ToString());
                })
                .OrderBy(v => v.CultureName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(v => v.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
        catch (Exception ex)
        {
            _log.Error("Could not enumerate SAPI voices.", ex);
            return Array.Empty<VoiceOption>();
        }
    }

    public bool SelectVoice(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        try
        {
            _synth.SelectVoice(name);
            SelectedVoice = GetVoices().FirstOrDefault(v =>
                string.Equals(v.Name, name, StringComparison.OrdinalIgnoreCase));
            return true;
        }
        catch (Exception ex)
        {
            _log.Warn("Could not select the requested voice.", ex);
            return false;
        }
    }

    public void Configure(ReadingProfile profile)
    {
        if (profile == null)
        {
            return;
        }

        _synth.Rate = Math.Max(-10, Math.Min(10, profile.Rate));
        _synth.Volume = Math.Max(0, Math.Min(100, profile.Volume));
        _pitch = Math.Max(-10, Math.Min(10, profile.Pitch));
    }

    public bool Speak(string text)
    {
        if (_disposed || !_audioAvailable)
        {
            if (!_audioAvailable)
            {
                _log.Warn("Speech was requested but no audio output is available.");
            }
            return false;
        }

        var chunks = SsmlBuilder.ChunkText(text);
        if (chunks.Count == 0)
        {
            return false;
        }

        StopInternal();
        var cultureName = SsmlBuilder.NormalizeCulture(SelectedVoice?.CultureName);
        PromptBuilder builder;
        try
        {
            builder = new PromptBuilder(new System.Globalization.CultureInfo(cultureName));
        }
        catch (Exception ex)
        {
            _log.Warn("Could not create the prompt builder with the voice culture.", ex);
            builder = new PromptBuilder();
        }

        foreach (var chunk in chunks)
        {
            if (_pitch == 0)
            {
                builder.AppendText(chunk);
                continue;
            }

            try
            {
                builder.AppendSsmlMarkup(SsmlBuilder.BuildMarkup(chunk, _pitch));
            }
            catch (Exception ex)
            {
                _log.Warn("SSML append failed; using plain text for this chunk.", ex);
                builder.AppendText(chunk);
            }
        }

        Prompt prompt;
        try
        {
            prompt = new Prompt(builder);
        }
        catch (Exception ex)
        {
            _log.Error("Could not build the speech prompt.", ex);
            RaiseState(false, "Speech synthesis could not start.");
            return false;
        }

        lock (_sync)
        {
            _activePrompt = prompt;
            _isSpeaking = true;
        }

        try
        {
            _synth.SpeakAsync(prompt);
        }
        catch (Exception ex)
        {
            _log.Error("Speech synthesis failed.", ex);
            lock (_sync)
            {
                _activePrompt = null;
                _isSpeaking = false;
            }
            RaiseState(false, "Speech synthesis could not start.");
            return false;
        }

        RaiseState(true, null);
        _log.Info($"Queued speech; length={text.Length}; chunks={chunks.Count}.");
        return true;
    }

    public void Stop()
    {
        if (_disposed)
        {
            return;
        }

        StopInternal();
        RaiseState(false, null);
    }

    private void StopInternal()
    {
        lock (_sync)
        {
            _activePrompt = null;
            _isSpeaking = false;
        }

        try
        {
            _synth.SpeakAsyncCancelAll();
        }
        catch (Exception ex)
        {
            _log.Warn("Could not cancel speech.", ex);
        }
    }

    private void OnSpeakStarted(object? sender, SpeakStartedEventArgs e) => RaiseState(true, null);

    private void OnSpeakCompleted(object? sender, SpeakCompletedEventArgs e)
    {
        lock (_sync)
        {
            if (e.Prompt == null || !ReferenceEquals(e.Prompt, _activePrompt))
            {
                return;
            }

            _activePrompt = null;
            _isSpeaking = false;
        }

        if (e.Error != null)
        {
            _log.Warn("SAPI reported a speech error.", e.Error);
        }
        else
        {
            _log.Info($"Speech completed; cancelled={e.Cancelled}.");
        }

        RaiseState(false, e.Error?.Message);
    }

    private void RaiseState(bool isSpeaking, string? error)
    {
        lock (_sync)
        {
            _isSpeaking = isSpeaking;
        }

        StateChanged?.Invoke(this, new TtsStateChangedEventArgs(isSpeaking, error));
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
            _activePrompt = null;
            _synth.SpeakAsyncCancelAll();
            _synth.SpeakCompleted -= OnSpeakCompleted;
            _synth.SpeakStarted -= OnSpeakStarted;
            _synth.Dispose();
        }
        catch
        {
            // Ignore shutdown errors.
        }
    }
}
