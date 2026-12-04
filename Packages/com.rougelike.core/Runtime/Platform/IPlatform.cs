using System;

namespace Rougelike.Core.Platform
{
    /// <summary>
    /// Everything the shared layer needs from the host: where saves go, whether this
    /// run is automated, how to quit. Platform specifics (Steam, mobile, console) hide
    /// behind implementations of this interface; gameplay code never sees platform macros.
    /// </summary>
    public interface IPlatform
    {
        /// <summary>Absolute directory that holds this run's save slots.</summary>
        string SavesRoot { get; }

        /// <summary>True for automated runs: isolated saves, muted audio, no focus stealing.</summary>
        bool IsTestMode { get; }

        /// <summary>True when running inside the Unity Editor (informational only; not for branching gameplay).</summary>
        bool IsEditor { get; }

        DateTime UtcNow { get; }

        void Quit(int exitCode);

        /// <summary>Stable description for debug endpoints: process id, build version, save root.</summary>
        string Describe();
    }
}
