using UnityEngine;

/// <summary>
/// "You got hit" orchestrator. One Trigger() call from
/// <see cref="PlayerHealth.TakeDamage"/> fires the full impact ensemble:
///
/// <list type="bullet">
/// <item><b>Screen flash</b> — short, snappy white-tinted-red flash.</item>
/// <item><b>Hit-stop</b> — Time.timeScale drops briefly so the impact lands.</item>
/// <item><b>Camera punch</b> — sharp instant-attack shake.</item>
/// <item><b>Rumble</b> — heavy gamepad rumble.</item>
/// <item><b>Post-process pulse</b> — chromatic aberration + vignette spike.</item>
/// </list>
///
/// <para>All settings are inspector-tunable. Defaults aim at the
/// "very clear, but short" target — total visible window ~250ms.</para>
///
/// <para>The component lives on the Player GameObject (any actor that can be
/// hit). Lookups for ScreenFlash / PostProcessPulse / CameraController are
/// static singletons so no inspector wiring is required beyond placing them
/// in the scene.</para>
/// </summary>
public class PlayerHitFeedback : MonoBehaviour {
    [Header("Flash")]
    [SerializeField] private Color _flashColor = new Color(1f, 0.15f, 0.15f, 1f);
    [Range(0f, 1f)]
    [SerializeField] private float _flashPeakAlpha = 0.75f;
    [SerializeField] private float _flashRiseSeconds = 0.015f;
    [SerializeField] private float _flashFadeSeconds = 0.13f;

    [Header("Hit-stop")]
    [Tooltip("Slowed time.timeScale during the hit-stop window. Lower = heavier impact.")]
    [Range(0.01f, 1f)]
    [SerializeField] private float _hitStopScale = 0.08f;
    [SerializeField] private float _hitStopSeconds = 0.16f;

    [Header("Camera punch")]
    [SerializeField] private float _shakeDuration = 0.4f;
    [SerializeField] private float _shakeIntensity = 5.5f;

    [Header("Rumble")]
    [SerializeField] private float _rumbleDuration = 0.35f;
    [Range(0f, 1f)]
    [SerializeField] private float _rumbleIntensity = 1f;

    [Header("Post-process")]
    [SerializeField] private bool _enablePostProcess = true;
    [SerializeField] private float _postProcessHoldSeconds = 0.05f;
    [SerializeField] private float _postProcessDecaySeconds = 0.2f;

    /// <summary>
    /// Fire the full impact ensemble. Safe to call when the player is dead
    /// or paused — individual sub-effects guard themselves.
    /// </summary>
    public void Trigger() {
        ScreenFlash.Flash(_flashColor, _flashPeakAlpha, _flashFadeSeconds, _flashRiseSeconds);
        HitStop.Apply(_hitStopSeconds, _hitStopScale);
        GameFeelContext.CameraPunch?.Invoke(_shakeDuration, _shakeIntensity);
        GameFeelContext.Rumble?.Invoke(_rumbleDuration, _rumbleIntensity);
        if (_enablePostProcess) {
            PostProcessPulse.Pulse(_postProcessHoldSeconds, _postProcessDecaySeconds);
        }
    }
}
