using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Full-screen UI flash. Tints a configured <see cref="Image"/> with a
/// color, ramps alpha up to a peak in a few milliseconds, then fades it
/// out over a configurable window. Used for player-hit impact, crit flashes,
/// pickup glints, anything that needs a "WHAM" visual without a custom
/// post-process pass.
///
/// <para>Setup: drop on the canvas; the canvas needs a full-screen Image
/// child set to <c>raycastTarget=false</c> and stretched to fill. Drag that
/// Image into <see cref="_flashImage"/>. Make sure it sorts ABOVE gameplay
/// canvas content (high <c>sortingOrder</c> or last child).</para>
///
/// <para>Singleton-ish: the most-recently-Awoke instance is stored in
/// <see cref="Instance"/>, so triggering a flash from anywhere is a single
/// static call.</para>
/// </summary>
public class ScreenFlash : MonoBehaviour {
    public static ScreenFlash Instance { get; private set; }

    [SerializeField] private Image _flashImage;
    [Tooltip("Seconds to ramp from 0 → peak. Keep very short (10-30ms) for snappy impact.")]
    [SerializeField] private float _defaultRiseSeconds = 0.015f;
    [Tooltip("Default fade-out seconds after peak. ~80-120ms for hit flashes, shorter for crit blinks.")]
    [SerializeField] private float _defaultFadeSeconds = 0.10f;

    private Coroutine _routine;

    private void Awake() {
        Instance = this;
        if (_flashImage != null) {
            // Start hidden — set to fully transparent.
            var c = _flashImage.color;
            c.a = 0f;
            _flashImage.color = c;
            _flashImage.raycastTarget = false;
        }
    }

    private void OnDestroy() {
        if (Instance == this) Instance = null;
    }

    /// <summary>
    /// Static convenience — flash via the registered instance. No-op when
    /// no Hub/Game scene has a ScreenFlash set up yet.
    /// </summary>
    public static void Flash(Color color, float peakAlpha = 0.7f, float fadeSeconds = -1f, float riseSeconds = -1f) {
        if (Instance != null) Instance.FlashInternal(color, peakAlpha, fadeSeconds, riseSeconds);
    }

    private void FlashInternal(Color color, float peakAlpha, float fadeSeconds, float riseSeconds) {
        if (_flashImage == null) return;
        if (_routine != null) StopCoroutine(_routine);
        var rise = riseSeconds > 0f ? riseSeconds : _defaultRiseSeconds;
        var fade = fadeSeconds > 0f ? fadeSeconds : _defaultFadeSeconds;
        _routine = StartCoroutine(FlashRoutine(color, Mathf.Clamp01(peakAlpha), rise, fade));
    }

    private IEnumerator FlashRoutine(Color color, float peakAlpha, float riseSeconds, float fadeSeconds) {
        // Rise — short and snappy. Uses unscaledDeltaTime so a concurrent
        // HitStop time-slow doesn't drag the flash out.
        var t = 0f;
        while (t < riseSeconds) {
            t += Time.unscaledDeltaTime;
            var a = Mathf.Lerp(0f, peakAlpha, riseSeconds <= 0f ? 1f : t / riseSeconds);
            _flashImage.color = new Color(color.r, color.g, color.b, a);
            yield return null;
        }
        _flashImage.color = new Color(color.r, color.g, color.b, peakAlpha);
        // Fade — longer, the bulk of the visual.
        t = 0f;
        while (t < fadeSeconds) {
            t += Time.unscaledDeltaTime;
            var a = Mathf.Lerp(peakAlpha, 0f, fadeSeconds <= 0f ? 1f : t / fadeSeconds);
            _flashImage.color = new Color(color.r, color.g, color.b, a);
            yield return null;
        }
        _flashImage.color = new Color(color.r, color.g, color.b, 0f);
        _routine = null;
    }
}
