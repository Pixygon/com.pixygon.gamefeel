using UnityEngine;

/// <summary>
/// Plays one of several authored audio clips on actor death — drop on the
/// enemy prefab and populate <see cref="_clips"/> with 2-4 variants of a
/// death sound. Each death picks a random one (avoiding immediate
/// repeats), so a horde fight doesn't hammer the same scream over and over.
///
/// <para>The AudioSource is auto-resolved from this GameObject if not
/// assigned. Pooled actors keep their AudioSource alive — when an enemy is
/// recycled, the source is just disabled along with the GameObject, then
/// re-enabled on pool get, so there's no per-spawn allocation.</para>
///
/// <para>Unity's audio engine virtualises beyond the project's Real Voice
/// Count (32), so even at horde scale only the closest few death screams
/// actually render — the rest are silently culled. Audio cost is bounded.</para>
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class DeathScream : MonoBehaviour {
    [Tooltip("Possible death sounds. One is picked at random per death.")]
    [SerializeField] private AudioClip[] _clips;
    [Range(0f, 1f)]
    [SerializeField] private float _volume = 1f;
    [Tooltip("Random pitch variance applied per play. 0 = always plays at pitch 1, 0.15 = pitch 0.85..1.15.")]
    [Range(0f, 0.5f)]
    [SerializeField] private float _pitchJitter = 0.08f;
    [SerializeField] private AudioSource _source;

    private int _lastIndex = -1;

    private void Awake() {
        if (_source == null) _source = GetComponent<AudioSource>();
    }

    /// <summary>
    /// Called from <see cref="Actor.Die"/>. Picks a random clip (avoiding
    /// the same one twice in a row when at least 2 are configured) and
    /// plays it as a one-shot.
    /// </summary>
    public void Play() {
        if (_clips == null || _clips.Length == 0 || _source == null) return;
        int idx;
        if (_clips.Length == 1) {
            idx = 0;
        } else {
            // Pick a random index that isn't the previous one — eliminates
            // accidental immediate repeats which read as "broken sound".
            idx = Random.Range(0, _clips.Length - 1);
            if (idx >= _lastIndex) idx++;
        }
        _lastIndex = idx;
        var clip = _clips[idx];
        if (clip == null) return;
        _source.pitch = _pitchJitter > 0f ? 1f + Random.Range(-_pitchJitter, _pitchJitter) : 1f;
        _source.PlayOneShot(clip, _volume);
    }
}
