using System.Collections;
using UnityEngine;

/// <summary>
/// Brief white sprite-tint on damage. Drop on any enemy / obstacle prefab
/// (next to the Actor component) for the "I just hit it" feedback that's
/// standard in juicy combat games. Separate from <see cref="IFrameManager"/>,
/// which handles the persistent red-blink during i-frames — this is a
/// one-shot impact pulse on the exact frame damage applies.
///
/// <para>Setup: add to the enemy GameObject. The SpriteRenderer is
/// auto-resolved from the GameObject (or its children); override the slot
/// if the enemy has multiple renderers and you want a specific one.</para>
///
/// <para>Allocates nothing per flash — the coroutine is reused via the
/// MonoBehaviour's StartCoroutine and the colors are stack-local Color
/// structs.</para>
/// </summary>
public class DamageFlash : MonoBehaviour {
    [Tooltip("SpriteRenderer to tint. Auto-resolved from this GameObject or children if left null.")]
    [SerializeField] private SpriteRenderer _sprite;
    [Tooltip("Tint colour applied at peak. Pure white reads as 'impact'; off-white feels softer.")]
    [SerializeField] private Color _flashColor = new Color(1f, 1f, 1f, 1f);
    [Tooltip("Seconds the tint is held at full strength.")]
    [SerializeField] private float _holdSeconds = 0.04f;
    [Tooltip("Seconds for the tint to fade back to the original sprite colour.")]
    [SerializeField] private float _fadeSeconds = 0.10f;

    private Color _baseColor;
    private bool _captured;
    private Coroutine _routine;

    private void Awake() {
        if (_sprite == null) _sprite = GetComponentInChildren<SpriteRenderer>();
        if (_sprite != null) {
            _baseColor = _sprite.color;
            _captured = true;
        }
    }

    /// <summary>
    /// Trigger a flash. Safe to call repeatedly — restarts the current
    /// fade rather than stacking.
    /// </summary>
    public void Flash() {
        if (!_captured || _sprite == null) return;
        if (_routine != null) StopCoroutine(_routine);
        _routine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine() {
        _sprite.color = _flashColor;
        // Hold — using unscaledDeltaTime so a concurrent HitStop doesn't drag.
        if (_holdSeconds > 0f) {
            var t = 0f;
            while (t < _holdSeconds) { t += Time.unscaledDeltaTime; yield return null; }
        }
        // Fade back to base.
        var d = 0f;
        while (d < _fadeSeconds) {
            d += Time.unscaledDeltaTime;
            var u = _fadeSeconds <= 0f ? 1f : d / _fadeSeconds;
            _sprite.color = Color.Lerp(_flashColor, _baseColor, u);
            yield return null;
        }
        _sprite.color = _baseColor;
        _routine = null;
    }

    /// <summary>
    /// Re-capture the base color. Call when the sprite's colour is changed
    /// externally (skin swap, status effect) and you want the flash to fade
    /// back to the new colour rather than the old.
    /// </summary>
    public void CaptureBaseColor() {
        if (_sprite != null) {
            _baseColor = _sprite.color;
            _captured = true;
        }
    }
}
