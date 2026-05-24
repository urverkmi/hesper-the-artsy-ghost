using System.Collections;
using UnityEngine;

public class ArtworkAnchor : MonoBehaviour
{
    public GameObject guideImage;       // Quad/Plane with the static image to show beside the painting
    public GameObject guideButton;      // GuideButton GameObject revealed on approach; user clicks it to show contact points
    public GameObject[] contactPoints;
    public float artworkWidth = 0.25f;  // 25 cm
    public float artworkHeight = 0.29f; // 29 cm

    [Header("Intro")]
    [Tooltip("Optional narration that plays the moment the user clicks 'View Hesper's Guide'. " +
             "Contact points only become visible after this clip finishes. Leave empty to skip.")]
    public AudioClip introAudioClip;

    [Tooltip("Plays the intro audio. Auto-found at runtime if left empty.")]
    public AnnotationManager annotationManager;

    // Where the guide image sits relative to the painting center, in the wall's
    // local frame. x = right along the wall, y = up, z = away from the wall.
    public Vector3 guideImageWallOffset = new Vector3(0.40f, 0f, 0f);

    // Where the guide button sits when shown after approach. Default: just
    // below the painting, slightly forward off the wall so it doesn't z-fight.
    public Vector3 guideButtonWallOffset = new Vector3(0.0f, -0.25f, 0.05f);

    public QRArtworkTracker qrTracker;

    private bool placed = false;
    private bool userApproached = false;
    private bool guideButtonConsumed = false;

    private Coroutine _activationRoutine;

    public bool IsPlaced => placed;

    void Start()
    {
        if (guideImage) guideImage.SetActive(false);
        if (guideButton) guideButton.SetActive(false);
        foreach (var point in contactPoints)
            point.SetActive(false);

        if (!qrTracker) qrTracker = FindObjectOfType<QRArtworkTracker>();
        Debug.Log($"[ArtworkAnchor] Start. qrTracker bound = {qrTracker != null}. Waiting for QR lock to place artwork.");
    }

    void Update()
    {
        if (placed || !qrTracker) return;

        if (qrTracker.GetPaintingPose(out var pose, out var wallNormal))
        {
            PlaceAtArtwork(pose.position, wallNormal);
        }
    }

    void PlaceAtArtwork(Vector3 center, Vector3 wallNormal)
    {
        // Position this parent object at the artwork center.
        transform.position = center;
        transform.rotation = Quaternion.LookRotation(wallNormal);

        // Wall-local axes.
        Vector3 right = Vector3.Cross(Vector3.up, wallNormal).normalized;
        Vector3 up = Vector3.up;

        // Position the static guide image to the side of the painting, facing
        // outward like the painting does.
        if (guideImage)
        {
            guideImage.transform.position = center
                + right * guideImageWallOffset.x
                + up    * guideImageWallOffset.y
                + wallNormal * guideImageWallOffset.z;
            guideImage.transform.rotation = Quaternion.LookRotation(wallNormal);
            guideImage.SetActive(true);
        }

        // Pre-position the guide button so it's ready when the user approaches.
        if (guideButton)
        {
            guideButton.transform.position = center
                + right * guideButtonWallOffset.x
                + up    * guideButtonWallOffset.y
                + wallNormal * guideButtonWallOffset.z;
            guideButton.transform.rotation = Quaternion.LookRotation(wallNormal);
            guideButton.SetActive(false); // shown later, in OnUserApproached
        }

        // Contact points are expected to be children of this ArtworkAnchor in
        // the scene hierarchy. Their local positions (set in the editor) are
        // preserved here — children automatically follow the anchor's runtime
        // pose. To override and drive positions from code, replace this block
        // with explicit transform.position writes (see git history).

        placed = true;
        Debug.Log("[ArtworkAnchor] Placed. Guide image visible; contact points hidden until user approaches.");
    }

    // Called by ProximityManager when the headset gets close enough to the
    // painting. Hides the static image and shows the guide button. The user
    // can then linger and study the painting, and click the button when
    // they're ready to see contact points.
    public void OnUserApproached()
    {
        if (!placed || userApproached) return;
        userApproached = true;

        if (guideImage) guideImage.SetActive(false);
        if (guideButton) guideButton.SetActive(true);

        Debug.Log("[ArtworkAnchor] User approached: hiding guide image, showing guide button.");
    }

    // Called by GuideButton when the user clicks "Activate Hesper's guide".
    // Plays the optional intro narration first, then reveals the contact points
    // once the audio finishes. Contact points stay hidden during the intro so
    // the user can't click them prematurely.
    public void ActivateContactPoints()
    {
        if (guideButton) guideButton.SetActive(false);
        guideButtonConsumed = true;

        if (_activationRoutine != null) StopCoroutine(_activationRoutine);
        _activationRoutine = StartCoroutine(ActivationRoutine());
    }

    private IEnumerator ActivationRoutine()
    {
        if (introAudioClip)
        {
            if (!annotationManager) annotationManager = FindObjectOfType<AnnotationManager>();
            if (annotationManager)
            {
                Debug.Log($"[ArtworkAnchor] Playing intro audio '{introAudioClip.name}' ({introAudioClip.length:F1}s) before activating contact points.");
                yield return annotationManager.PlayClipAndWait(introAudioClip);
            }
            else
            {
                Debug.LogWarning("[ArtworkAnchor] introAudioClip set but no AnnotationManager found — skipping intro.");
            }
        }

        foreach (var point in contactPoints)
            if (point) point.SetActive(true);
        Debug.Log("[ArtworkAnchor] Contact points activated.");
        _activationRoutine = null;
    }

    // Called by ProximityManager when the user crosses the near/far threshold,
    // so the button can hide when they step away and reappear when they come
    // back — unless they already clicked it (guideButtonConsumed), in which
    // case the button stays gone until ResetPlacement.
    public void SetGuideButtonVisible(bool show)
    {
        if (!placed || !userApproached || guideButtonConsumed)
        {
            Debug.Log($"[ArtworkAnchor] SetGuideButtonVisible({show}) ignored: placed={placed} userApproached={userApproached} guideButtonConsumed={guideButtonConsumed}");
            return;
        }
        if (guideButton)
        {
            guideButton.SetActive(show);
            Debug.Log($"[ArtworkAnchor] guideButton set active={show}.");
        }
        else
        {
            Debug.LogWarning("[ArtworkAnchor] SetGuideButtonVisible called but guideButton reference is null!");
        }
    }

    // Used by AnnotationManager to hide all points during a segment, then
    // restore them afterward (skipping any already consumed). 'exclude' is a
    // set of ContactPoint scripts to leave hidden when restoring.
    public void SetContactPointsActive(bool active, System.Collections.Generic.HashSet<ContactPoint> exclude = null)
    {
        foreach (var go in contactPoints)
        {
            if (!go) continue;
            if (active && exclude != null)
            {
                var cp = go.GetComponent<ContactPoint>();
                if (cp != null && exclude.Contains(cp)) { go.SetActive(false); continue; }
            }
            go.SetActive(active);
        }
    }

    public void ResetPlacement()
    {
        placed = false;
        userApproached = false;
        guideButtonConsumed = false;

        if (_activationRoutine != null)
        {
            StopCoroutine(_activationRoutine);
            _activationRoutine = null;
        }

        if (guideImage) guideImage.SetActive(false);
        if (guideButton)
        {
            // Script may live on the parent OR on a child (Background) — find
            // it either way so reset state lands on the right component.
            var gb = guideButton.GetComponentInChildren<GuideButton>(true);
            if (gb) gb.ResetButton();
            guideButton.SetActive(false);
        }
        foreach (var point in contactPoints)
            point.SetActive(false);
        if (qrTracker) qrTracker.ResetTracking();
        Debug.Log("[ArtworkAnchor] ResetPlacement — waiting for QR lock again.");
    }
}
