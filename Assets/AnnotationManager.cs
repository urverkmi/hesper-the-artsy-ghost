using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Drives a single guided "segment" per contact-point click:
//   1. Hide all other points (so the user focuses on the segment in progress)
//   2. Spawn the visual (placement-specific quad)
//   3. Play the audio
//   4. Fade visual after `visualHoldSeconds` for `visualFadeSeconds`
//   5. When audio finishes, re-show all points EXCEPT consumed ones
//
// Each step is its own method so the order can be changed easily — see
// PlaySegmentRoutine().
public class AnnotationManager : MonoBehaviour
{
    public ArtworkAnchor artworkAnchor;

    [Header("Layout offsets")]
    [Tooltip("Forward offset (along wall normal) for spawned image quads, so they don't z-fight with the painting.")]
    public float forwardOffset = 0.01f;

    [Tooltip("Gap between painting edge and the BesidePainting visual.")]
    public float besideGap = 0.10f;

    [Header("Defaults (used if ContactPoint leaves them at 0)")]
    public float defaultVisualHoldSeconds = 5f;
    public float defaultVisualFadeSeconds = 0.5f;

    public bool IsBusy => _activeRoutine != null;

    // ---- internal state ----
    private AudioSource _audio;
    private Coroutine _activeRoutine;
    private GameObject _activeVisual;
    private GameObject _previewVisual;
    private ContactPoint _previewPoint;
    private readonly HashSet<ContactPoint> _consumed = new();

    void Awake()
    {
        if (!artworkAnchor) artworkAnchor = FindObjectOfType<ArtworkAnchor>();

        _audio = GetComponent<AudioSource>();
        if (!_audio) _audio = gameObject.AddComponent<AudioSource>();
        _audio.playOnAwake = false;
        _audio.spatialBlend = 1f; // 3D — emanates from this transform
    }

    // ============================================================
    // Public API — called by ControllerSelect on a successful click
    // ============================================================

    public void Show(ContactPoint point)
    {
        if (!point) return;
        if (IsBusy)
        {
            Debug.Log("[AnnotationManager] Ignored click — segment already playing.");
            return;
        }
        if (IsConsumed(point))
        {
            Debug.Log($"[AnnotationManager] Point '{point.infoText}' already consumed; ignoring.");
            return;
        }
        HidePreview();
        _activeRoutine = StartCoroutine(PlaySegmentRoutine(point));
    }

    // Spawns a teaser overlay over the painting while the user is hovering a
    // contact point. Cheap-and-stateful: no-op if the same point is already
    // previewed; tears down any prior preview if a different point arrives.
    public void ShowPreview(ContactPoint point)
    {
        if (!point || !point.previewVisual || !artworkAnchor) return;
        if (IsBusy || IsConsumed(point)) return;
        if (_previewPoint == point && _previewVisual) return;
        HidePreview();
        _previewPoint = point;
        _previewVisual = MakeOverlayQuad(point.previewVisual);
    }

    public void HidePreview()
    {
        if (_previewVisual) { Destroy(_previewVisual); _previewVisual = null; }
        _previewPoint = null;
    }

    public bool IsConsumed(ContactPoint point) => _consumed.Contains(point);

    // Hides/restores dynamically-spawned visuals and pauses/resumes audio
    // without touching consumed state — used by VisibilityToggle's long-press
    // "toggle off" so the user can resume in place.
    public void SetVisualsHidden(bool hidden)
    {
        if (_activeVisual) _activeVisual.SetActive(!hidden);
        if (_previewVisual) _previewVisual.SetActive(!hidden);
        if (_audio)
        {
            if (hidden) _audio.Pause();
            else if (_audio.clip) _audio.UnPause();
        }
    }

    // Plays an arbitrary clip (e.g. an intro narration triggered by ArtworkAnchor)
    // and yields until it finishes. Reuses the same AudioSource as segments so
    // a Reset / ClearAll cleanly stops it too.
    public IEnumerator PlayClipAndWait(AudioClip clip)
    {
        if (!clip || !_audio) yield break;
        if (artworkAnchor) transform.position = artworkAnchor.transform.position;
        _audio.Stop();
        _audio.clip = clip;
        _audio.Play();
        yield return new WaitForSeconds(clip.length);
    }

    // Called from ControllerSelect.ClearPanel(), which ResetManager invokes.
    public void ClearAll()
    {
        if (_activeRoutine != null) { StopCoroutine(_activeRoutine); _activeRoutine = null; }

        if (_activeVisual) { Destroy(_activeVisual); _activeVisual = null; }

        HidePreview();

        if (_audio && _audio.isPlaying) _audio.Stop();

        _consumed.Clear();

        // Legacy cleanup — older flow tagged panels.
        foreach (var panel in GameObject.FindGameObjectsWithTag("InfoPanel"))
            Destroy(panel);

        // Restore visibility of any points that were hidden mid-segment.
        if (artworkAnchor) artworkAnchor.SetContactPointsActive(true, _consumed);

        Debug.Log("[AnnotationManager] ClearAll — state reset.");
    }

    // ============================================================
    // The pipeline — reorder these calls to change the experience.
    // ============================================================

    private IEnumerator PlaySegmentRoutine(ContactPoint point)
    {
        Debug.Log($"[AnnotationManager] Begin segment: '{point.infoText}' placement={point.visualPlacement} audio={(point.audioClip ? point.audioClip.name : "(none)")}");

        OnSegmentBegin(point);

        _activeVisual = SpawnVisualFor(point);
        if (_activeVisual)
        {
            float hold;
            if (point.visualHoldSeconds > 0)
            {
                // Explicit per-point override always wins.
                hold = point.visualHoldSeconds;
            }
            else if (point.visualPlacement == VisualPlacement.BesidePainting && point.audioClip)
            {
                // Comparison views (inspired-artwork beside the painting) stay
                // up for the entire audio duration so the user can compare
                // while the narration plays.
                hold = point.audioDurationOverride > 0
                    ? point.audioDurationOverride
                    : point.audioClip.length;
            }
            else
            {
                hold = defaultVisualHoldSeconds;
            }

            float fade = point.visualFadeSeconds > 0 ? point.visualFadeSeconds : defaultVisualFadeSeconds;
            StartCoroutine(FadeAndDestroy(_activeVisual, hold, fade));
        }

        yield return PlayAudioAndWait(point);

        OnSegmentEnd(point);
        _activeRoutine = null;
    }

    // ---- step methods ----

    private void OnSegmentBegin(ContactPoint point)
    {
        _consumed.Add(point);
        if (artworkAnchor) artworkAnchor.SetContactPointsActive(false, _consumed);
    }

    private void OnSegmentEnd(ContactPoint point)
    {
        // Visual continues fading on its own coroutine; we just restore points.
        if (artworkAnchor) artworkAnchor.SetContactPointsActive(true, _consumed);
        _activeVisual = null;
    }

    private IEnumerator PlayAudioAndWait(ContactPoint point)
    {
        if (!point.audioClip || !_audio) yield break;

        if (artworkAnchor) transform.position = artworkAnchor.transform.position;

        _audio.Stop();
        _audio.clip = point.audioClip;
        _audio.Play();

        float duration = point.audioDurationOverride > 0
            ? point.audioDurationOverride
            : point.audioClip.length;
        yield return new WaitForSeconds(duration);
    }

    private IEnumerator FadeAndDestroy(GameObject go, float holdSeconds, float fadeSeconds)
    {
        if (!go) yield break;
        yield return new WaitForSeconds(holdSeconds);

        if (!go) yield break;
        var rend = go.GetComponent<Renderer>();
        if (rend && rend.material)
        {
            var startColor = rend.material.color;
            float t = 0f;
            while (t < fadeSeconds && go)
            {
                t += Time.deltaTime;
                var c = startColor;
                c.a = Mathf.Lerp(startColor.a, 0f, Mathf.Clamp01(t / fadeSeconds));
                rend.material.color = c;
                yield return null;
            }
        }
        if (go) Destroy(go);
    }

    // ============================================================
    // Visual spawning — add new VisualPlacement cases here.
    // ============================================================

    private GameObject SpawnVisualFor(ContactPoint point)
    {
        if (!point.visual || point.visualPlacement == VisualPlacement.None || !artworkAnchor) return null;

        switch (point.visualPlacement)
        {
            case VisualPlacement.OverlayOnPainting: return MakeOverlayQuad(point.visual);
            case VisualPlacement.BesidePainting:    return MakeBesideQuad(point.visual);
            default:                                return null;
        }
    }

    private GameObject MakeOverlayQuad(Texture2D tex)
    {
        var quad = MakeQuad("OverlayVisual", tex);
        var t = artworkAnchor.transform;
        Vector3 wallNormal = t.forward;
        quad.transform.position = t.position + wallNormal * forwardOffset;
        quad.transform.rotation = Quaternion.LookRotation(wallNormal);
        quad.transform.localScale = new Vector3(artworkAnchor.artworkWidth, artworkAnchor.artworkHeight, 1f);
        return quad;
    }

    private GameObject MakeBesideQuad(Texture2D tex)
    {
        var quad = MakeQuad("BesideVisual", tex);
        var t = artworkAnchor.transform;
        Vector3 wallNormal = t.forward;
        Vector3 wallRight = Vector3.Cross(Vector3.up, wallNormal).normalized;

        // Center the new quad one painting-width + gap to the right.
        float sideOffset = artworkAnchor.artworkWidth + besideGap;
        quad.transform.position = t.position + wallRight * sideOffset + wallNormal * forwardOffset;
        quad.transform.rotation = Quaternion.LookRotation(wallNormal);
        quad.transform.localScale = new Vector3(artworkAnchor.artworkWidth, artworkAnchor.artworkHeight, 1f);
        return quad;
    }

    private static GameObject MakeQuad(string name, Texture2D tex)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        Destroy(go.GetComponent<Collider>());

        // Sprites/Default supports texture + tintable alpha for the fade step.
        var shader = Shader.Find("Sprites/Default");
        if (!shader) shader = Shader.Find("Unlit/Transparent");
        var m = new Material(shader);
        m.mainTexture = tex;
        m.color = Color.white; // full alpha; FadeAndDestroy modulates this
        go.GetComponent<Renderer>().material = m;
        return go;
    }
}
