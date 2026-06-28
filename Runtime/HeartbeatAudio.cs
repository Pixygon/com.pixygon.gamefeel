using UnityEngine;

/// <summary>
/// Low-HP audio cue. Plays an AudioSource loop (a heartbeat sample) at
/// adjustable volume based on player HP — silent above the danger
/// threshold, fades in below it, peaks at HP 0+1.
///
/// <para>Pairs naturally with <see cref="LowHpVignette"/> for synced
/// audio+visual danger feedback. They poll player HP independently so
/// neither depends on the other being present.</para>
///
/// <para>Setup: drop on a persistent boot-scene GameObject (or the
/// Camera). Add an AudioSource with a heartbeat loop clip, set
/// <c>playOnAwake = true</c>, <c>loop = true</c>, <c>volume = 0</c>. Drag
/// the AudioSource into <see cref="_source"/>. This component then fades
/// the source's volume in/out based on HP.</para>
///
/// <para>Since the AudioSource is always playing (just at zero volume when
/// not in danger), there's no "track restart on entering danger" glitch.
/// The trade-off is one always-active voice in the audio mixer — fine for
/// a single instance.</para>
/// </summary>
public class HeartbeatAudio : MonoBehaviour {
    [SerializeField] private AudioSource _source;
    [Tooltip("HP at or below which the heartbeat fades in to full volume. Default 1.")]
    [SerializeField] private int _dangerHpThreshold = 1;
    [Tooltip("Maximum volume the source reaches at peak danger. The source's own volume should be set to this in the inspector; we just lerp the source's volume between 0 and this.")]
    [Range(0f, 1f)]
    [SerializeField] private float _peakVolume = 0.65f;
    [Tooltip("Seconds for volume to ramp from 0 to peak (or peak to 0). Faster makes it more reactive but more jarring on transitions.")]
    [SerializeField] private float _fadeSeconds = 0.4f;

    private float _currentVolume;

    private void Start() {
        if (_source != null) {
            _source.loop = true;
            _source.volume = 0f;
            if (!_source.isPlaying) _source.Play();
            _currentVolume = 0f;
        }
    }

    private void Update() {
        if (_source == null) return;
        // Danger read through the game seam. Outside a populated scene this stays false, so the
        // volume sits pinned at 0.
        var inDanger = GameFeelContext.IsPlayerBelowHp(_dangerHpThreshold);
        var target = inDanger ? _peakVolume : 0f;
        var step = _fadeSeconds > 0f ? (Time.unscaledDeltaTime * _peakVolume / _fadeSeconds) : _peakVolume;
        _currentVolume = Mathf.MoveTowards(_currentVolume, target, step);
        _source.volume = _currentVolume;
    }
}
