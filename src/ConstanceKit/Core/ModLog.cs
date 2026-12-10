using BepInEx.Logging;

namespace ConstanceKit.Core;

/// <summary>
/// A per-mod logger wrapping a BepInEx <see cref="ManualLogSource"/>. Gives each mod a consistent,
/// prefixed logging surface without forcing it to touch BepInEx logging directly.
/// </summary>
public sealed class ModLog
{
    /// <summary>Creates a logger that writes to <paramref name="source"/> under <paramref name="modId"/>.</summary>
    /// <param name="modId">The mod id shown as the log prefix.</param>
    /// <param name="source">The BepInEx log source to write to.</param>
    public ModLog(string modId, ManualLogSource source)
    {
        ModId = modId;
        Source = source;
    }

    /// <summary>The mod id this logger belongs to.</summary>
    public string ModId { get; }

    /// <summary>The underlying BepInEx log source.</summary>
    public ManualLogSource Source { get; }

    /// <summary>Creates a logger with a dedicated BepInEx log source named after <paramref name="modId"/>.</summary>
    public static ModLog For(string modId) => new(modId, Logger.CreateLogSource(modId));

    /// <summary>Logs <paramref name="message"/> at debug level.</summary>
    public void Debug(object message) => Source.LogDebug(Format(message));

    /// <summary>Logs <paramref name="message"/> at info level.</summary>
    public void Info(object message) => Source.LogInfo(Format(message));

    /// <summary>Logs <paramref name="message"/> at warning level.</summary>
    public void Warning(object message) => Source.LogWarning(Format(message));

    /// <summary>Logs <paramref name="message"/> at error level.</summary>
    public void Error(object message) => Source.LogError(Format(message));

    /// <summary>Logs <paramref name="message"/> at fatal level.</summary>
    public void Fatal(object message) => Source.LogFatal(Format(message));

    private static string Format(object message) => message?.ToString() ?? string.Empty;
}
