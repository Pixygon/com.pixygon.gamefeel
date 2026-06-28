using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Persistent red vignette overlay that fades in when the player is low HP
/// and slowly pulses to read as "danger". Off entirely above the danger
/// threshold; gradually ramps in below it; pulses sinusoidally when active.
///
/// <para>Reads the player's HP via the singleton chain each frame (cheap
/// — two property accesses). Writes to the same URP <see cref="VolumeProfile"/>
/// the other game-feel pulses use; lives alongside <see cref="PostProcessPulse"/>
/// on the boot-scene GameObject.</para>
///
/// <para>Baseline darkness — the per-frame minimum the vignette should never
/// fall below — is read live from <see cref="Stats.Darkness"/>, not from the
/// vignette's authored asset value. This matters because
/// <see cref="PlayerSkillActivator.DoSkillUpdate"/> rewrites the URP
/// vignette intensity to <see cref="Stats.Darkness"/> on every skill pick,
/// so darkness-increasing skills accumulate and a Start-time capture
/// becomes stale fast. Using <see cref="Stats.Darkness"/> as the baseline
/// guarantees the danger overlay only ever *adds* on top of the current
/// darkness — never replaces it with something lighter.</para>
///
/// <para>Coexistence with <see cref="PostProcessPulse"/>: the hit-flash
/// pulse writes a transient peak on top of the same intensity channel.
/// This component runs every frame in Update, the pulse coroutine also
/// writes every frame; execution order decides who wins per-frame, but the
/// red flash also drives ScreenFlash (a separate UI overlay) so the impact
/// reads even when this component's write lands last.</para>
/// </summary>
public class LowHpVignette : MonoBehaviour {
    [Tooltip("URP VolumeProfile to drive. Same one used by PostProcessPulse and Player's Stats.Darkness reads.")]
    [SerializeField] private VolumeProfile _profile;

    [Header("Activation")]
    [Tooltip("Vignette danger overlay activates when player HP <= this value. Defaults to 1 (final hit before death).")]
    [SerializeField] private int _dangerHpThreshold = 1;

    [Header("Look")]
    [Tooltip("Color the vignette tints to when danger is active. Pure red is harsh; a slightly desaturated crimson reads better.")]
    [SerializeField] private Color _dangerColor = new Color(0.85f, 0.1f, 0.1f, 1f);
    [Tooltip("Minimum vignette intensity the danger overlay imposes when fully active, regardless of how low Stats.Darkness has been driven by skill picks. Without this floor, a player who took visibility-boost skills sees a near-bright screen at 1 HP. 0.55 matches the default Stats.Darkness baseline; tweak to taste.")]
    [Range(0f, 1f)]
    [SerializeField] private float _dangerMinIntensity = 0.55f;
    [Tooltip("Peak vignette intensity added on top of the baseline when at the most-pulsed point.")]
    [Range(0f, 1f)]
    [SerializeField] private float _peakAdditionalIntensity = 0.45f;
    [Tooltip("Pulse rate in Hz. 0.8 = one full pulse every 1.25 seconds, reads as a heartbeat.")]
    [SerializeField] private float _pulseHz = 0.8f;
    [Tooltip("How fast the effect ramps on/off when entering/leaving danger HP. Seconds for full transition.")]
    [SerializeField] private float _rampSeconds = 0.5f;

    private Vignette _vignette;
    private Color _originalColor;
    private float _originalIntensity;
    private float _activeLerp; // 0 = off, 1 = full danger
    private bool _captured;
    private bool _originalActive;

    private void Start() {
        if (_profile != null && _profile.TryGet(out _vignette)) {
            _originalColor = _vignette.color.value;
            _originalIntensity = _vignette.intensity.value;
            _originalActive = _vignette.active;
            _captured = true;
        }
    }

    private void OnDestroy() {
        // Restore the baseline on teardown so the next scene doesn't inherit
        // our temporary color.
        if (_captured && _vignette != null) {
            _vignette.color.value = _originalColor;
            _vignette.intensity.value = _originalIntensity;
            _vignette.active = _originalActive;
        }
    }

    private void Update() {
        if (!_captured) return;
        // Co-op: the vignette is screen-centred, so on an off-centre split camera
        // it darkens players out. Disable the whole override (bloom etc. stay on),
        // and restore it for single-player / on teardown.
        if (GameFeelContext.IsCoop()) {
            if (_vignette.active) _vignette.active = false;
            return;
        }
        if (!_vignette.active && _originalActive) _vignette.active = true;
        // Danger read through the game seam. Null-safe — outside a populated scene this just leaves the
        // danger lerp pinned to zero.
        var inDanger = GameFeelContext.IsPlayerBelowHp(_dangerHpThreshold);

        // Smooth ramp in/out so the effect doesn't flicker on HP changes.
        var target = inDanger ? 1f : 0f;
        var step = _rampSeconds > 0f ? Time.unscaledDeltaTime / _rampSeconds : 1f;
        _activeLerp = Mathf.MoveTowards(_activeLerp, target, step);

        // Per-frame baseline. Stats.Darkness is what PlayerSkillActivator
        // writes to the URP vignette on every skill pick — using it here as
        // the baseline guarantees we never replace a player-earned darker
        // vignette with a lighter one. Falls back to the Start-time capture
        // when Stats isn't available (e.g. before the player exists, or
        // outside the Game scene where this lives on the boot object).
        var baselineIntensity = GameFeelContext.BaselineVignette(_originalIntensity);

        if (_activeLerp <= 0f) {
            // Fully inactive — sit at the live baseline so we don't fight
            // DoSkillUpdate's writes; restore the captured color.
            _vignette.color.value = _originalColor;
            _vignette.intensity.value = baselineIntensity;
            return;
        }

        // Danger floor — the minimum darkness we impose while in danger,
        // ramped in by _activeLerp so it fades in/out cleanly. This is the
        // bug fix that makes the screen actually stay dark at 1 HP even
        // when Stats.Darkness has been reduced by visibility-boost skills.
        // Without it, a player who took those skills then dropped to 1 HP
        // saw the whole field — the opposite of "danger".
        var dangerFloor = _dangerMinIntensity * _activeLerp;
        var effectiveBaseline = Mathf.Max(baselineIntensity, dangerFloor);

        // Pulse: 0..1..0 over the configured period. 0.5 + 0.5*sin form so the
        // pulse never goes below baseline — only adds on top.
        var pulsePhase = Mathf.Sin(Time.unscaledTime * _pulseHz * Mathf.PI * 2f) * 0.5f + 0.5f;
        var added = _peakAdditionalIntensity * pulsePhase * _activeLerp;

        // Color lerps from baseline toward danger; intensity is the
        // effective baseline (live Stats.Darkness raised to the danger floor)
        // plus the pulse on top.
        _vignette.color.value = Color.Lerp(_originalColor, _dangerColor, _activeLerp);
        _vignette.intensity.value = Mathf.Clamp01(effectiveBaseline + added);
    }
}
