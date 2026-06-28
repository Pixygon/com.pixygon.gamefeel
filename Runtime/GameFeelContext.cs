using System;
using UnityEngine;

/// <summary>
/// The seam between the reusable game-feel drivers and a specific game. Drivers in this package read
/// game state (is a player in danger? co-op? a baseline vignette) and reach back into game systems
/// (camera punch, rumble) only through these delegates — never by referencing the game's own types.
///
/// The consuming game fills these in once at boot (e.g. in its GameManager.Awake). All have safe
/// no-op defaults, so a driver outside a populated scene simply does nothing.
/// </summary>
public static class GameFeelContext {
    /// <summary>True when the tracked player is alive and at/below <paramref name="threshold"/> HP.
    /// Each driver keeps its own threshold and passes it in.</summary>
    public static Func<int, bool> IsPlayerBelowHp = _ => false;

    /// <summary>Live baseline vignette intensity (e.g. a darkness stat). Returns the supplied
    /// <paramref name="fallback"/> when no player/stat is available.</summary>
    public static Func<float, float> BaselineVignette = fallback => fallback;

    /// <summary>Co-op active — screen-centred drivers (vignette) disable themselves when true.</summary>
    public static Func<bool> IsCoop = () => false;

    /// <summary>Game camera punch: (duration, intensity). Null = no-op.</summary>
    public static Action<float, float> CameraPunch;

    /// <summary>Gamepad rumble: (duration, intensity). Null = no-op.</summary>
    public static Action<float, float> Rumble;
}
