using System;
using Rougelike.Core.Json;

namespace Rougelike.Core.Diagnostics
{
    /// <summary>
    /// What a running game exposes to the local debug endpoint. The server (Unity side)
    /// only moves bytes; the game decides what state/actions/screenshots mean.
    /// </summary>
    public interface IDebugSurface
    {
        /// <summary>JSON snapshot of the current state, for GET /state.</summary>
        string GetStateJson();

        /// <summary>
        /// Execute one named action (e.g. "move", "restart") with JSON arguments and
        /// return a JSON result. Must be safe to call from the debug thread's queue
        /// (the Unity implementation marshals it to the main thread).
        /// </summary>
        string ExecuteAction(string action, JsonObject args);

        /// <summary>Render the current frame offscreen and return PNG bytes.</summary>
        byte[] CapturePng(int width, int height);
    }
}
