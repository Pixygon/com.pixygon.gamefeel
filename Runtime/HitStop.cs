using System.Collections;
using UnityEngine;

/// <summary>
/// Briefly slows Time.timeScale to add weight to heavy hits / climactic
/// moments. The classic "hit-stop" / "hit-pause" / "impact freeze" game-feel
/// trick — universally improves how heavy attacks read.
///
/// <para>Usage from anywhere:</para>
/// <code>
/// HitStop.Apply(durationSeconds: 0.08f, slowedScale: 0.05f);
/// </code>
///
/// <para>Subsequent calls during an active hit-stop are coalesced into the
/// most-aggressive request — a tiny tap followed by a big hit doesn't get
/// shortened by the tap.</para>
///
/// <para>The runner is a hidden DontDestroyOnLoad GameObject that's lazily
/// spawned the first time <see cref="Apply"/> is invoked. Survives scene
/// loads so a hit-stop that crosses a load boundary still restores
/// timeScale correctly.</para>
/// </summary>
public static class HitStop {
    private class Runner : MonoBehaviour {
        public Coroutine _routine;
        public float _activeEndTime;
        public float _activeSlowedScale;
        public float _scaleBeforeStop = 1f;
    }

    private static Runner _runner;

    private static Runner GetOrCreateRunner() {
        if (_runner != null) return _runner;
        var go = new GameObject("[HitStop]");
        Object.DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.HideInHierarchy;
        _runner = go.AddComponent<Runner>();
        return _runner;
    }

    /// <summary>
    /// Slow Time.timeScale to <paramref name="slowedScale"/> for
    /// <paramref name="durationSeconds"/> real-time seconds, then restore.
    /// Concurrent calls extend rather than truncate.
    /// </summary>
    public static void Apply(float durationSeconds, float slowedScale = 0.05f) {
        if (durationSeconds <= 0f) return;
        slowedScale = Mathf.Clamp(slowedScale, 0f, 1f);
        var r = GetOrCreateRunner();
        var newEnd = Time.unscaledTime + durationSeconds;
        // If an active hit-stop is already running, keep the longer end-time
        // and the slower scale. Both bias toward "more impact".
        if (r._routine != null) {
            if (newEnd > r._activeEndTime) r._activeEndTime = newEnd;
            if (slowedScale < r._activeSlowedScale) {
                r._activeSlowedScale = slowedScale;
                Time.timeScale = slowedScale;
            }
            return;
        }
        r._scaleBeforeStop = Time.timeScale;
        r._activeEndTime = newEnd;
        r._activeSlowedScale = slowedScale;
        Time.timeScale = slowedScale;
        r._routine = r.StartCoroutine(RestoreAfter(r));
    }

    private static IEnumerator RestoreAfter(Runner r) {
        while (Time.unscaledTime < r._activeEndTime) yield return null;
        Time.timeScale = r._scaleBeforeStop;
        r._routine = null;
    }

    /// <summary>
    /// Force-end any in-flight hit-stop without restoring its captured
    /// pre-stop scale. Caller is responsible for setting Time.timeScale
    /// afterward — used by the death-cam coroutine which wants explicit
    /// control over timeScale and shouldn't have a stale HitStop restore
    /// stomping on its own value.
    /// </summary>
    public static void Cancel() {
        if (_runner == null) return;
        if (_runner._routine != null) {
            _runner.StopCoroutine(_runner._routine);
            _runner._routine = null;
        }
        _runner._activeEndTime = 0f;
        _runner._activeSlowedScale = 1f;
        _runner._scaleBeforeStop = 1f;
    }
}
