using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Briefly pulses post-process effects on a URP <see cref="VolumeProfile"/>:
/// chromatic aberration (digital "glitch" feel), vignette darkening, and
/// optional lens distortion. Restores each parameter to its original value
/// when the pulse ends.
///
/// <para>Used by the player-hit feedback for the "screen reacts to impact"
/// micro-moment, and by the danger overlay (in a slightly different
/// always-on mode) when the player is low HP.</para>
///
/// <para>Cheap — only the URP override values change per frame; there's
/// no shader recompilation. Coroutine uses unscaled time so a concurrent
/// HitStop time-slow doesn't stretch the pulse.</para>
/// </summary>
public class PostProcessPulse : MonoBehaviour {
    public static PostProcessPulse Instance { get; private set; }

    [Tooltip("The URP VolumeProfile that the game's Global Volume uses. Player.cs already serializes a reference under _postprocProbe — point at the same asset here.")]
    [SerializeField] private VolumeProfile _profile;

    [Header("Chromatic aberration")]
    [SerializeField] private float _chromaPeakIntensity = 0.65f;
    [Header("Vignette darken")]
    [Tooltip("Added on top of the vignette's baseline value at peak — keep low so the screen doesn't crush to black. 0.15 = subtle darkening you barely notice; 0.6+ goes pure black against the typical 0.5 baseline.")]
    [SerializeField] private float _vignettePeakIntensity = 0.15f;

    private ChromaticAberration _chroma;
    private Vignette _vignette;

    private Coroutine _routine;
    private float _vignetteOriginal;

    private void Awake() {
        Instance = this;
        if (_profile != null) {
            _profile.TryGet(out _chroma);
            _profile.TryGet(out _vignette);
        }
        if (_vignette != null) _vignetteOriginal = _vignette.intensity.value;
    }

    private void OnDestroy() {
        if (Instance == this) Instance = null;
        // Restore any in-progress pulse so a scene unload doesn't leave the
        // profile in a pulsed state for the next scene.
        if (_chroma != null) _chroma.intensity.value = 0f;
        if (_vignette != null) _vignette.intensity.value = _vignetteOriginal;
    }

    /// <summary>
    /// Pulse both chromatic aberration and vignette to their configured
    /// peaks, hold for <paramref name="holdSeconds"/>, then decay over
    /// <paramref name="decaySeconds"/>. Restarting cancels any in-flight pulse.
    /// </summary>
    public static void Pulse(float holdSeconds = 0.06f, float decaySeconds = 0.18f) {
        if (Instance != null) Instance.PulseInternal(holdSeconds, decaySeconds);
    }

    private void PulseInternal(float holdSeconds, float decaySeconds) {
        if (_chroma == null && _vignette == null) return;
        if (_routine != null) StopCoroutine(_routine);
        _routine = StartCoroutine(PulseRoutine(holdSeconds, decaySeconds));
    }

    private IEnumerator PulseRoutine(float holdSeconds, float decaySeconds) {
        // Instant rise — visual "punch" happens on the impact frame.
        if (_chroma != null) _chroma.intensity.value = _chromaPeakIntensity;
        if (_vignette != null) _vignette.intensity.value = Mathf.Clamp01(_vignetteOriginal + _vignettePeakIntensity);

        if (holdSeconds > 0f) {
            var t = 0f;
            while (t < holdSeconds) { t += Time.unscaledDeltaTime; yield return null; }
        }

        // Decay back to baseline.
        var d = 0f;
        while (d < decaySeconds) {
            d += Time.unscaledDeltaTime;
            var u = decaySeconds <= 0f ? 1f : d / decaySeconds;
            if (_chroma != null) _chroma.intensity.value = Mathf.Lerp(_chromaPeakIntensity, 0f, u);
            if (_vignette != null) _vignette.intensity.value = Mathf.Lerp(_vignetteOriginal + _vignettePeakIntensity, _vignetteOriginal, u);
            yield return null;
        }
        if (_chroma != null) _chroma.intensity.value = 0f;
        if (_vignette != null) _vignette.intensity.value = _vignetteOriginal;
        _routine = null;
    }

    /// <summary>
    /// Read-only: the vignette baseline this component captured at startup.
    /// Other systems (e.g. low-HP danger overlay) can read it to know what
    /// "normal" looks like and pulse relative to it.
    /// </summary>
    public float VignetteBaseline => _vignetteOriginal;
}
