using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Collider))]
public class GazeDwellTarget : MonoBehaviour
{
    [Header("Dwell Settings")]
    [Tooltip("Seconds the user must gaze to reach 'ready' state.")]
    public float dwellThreshold = 1.5f;

    [Tooltip("How fast the timer decays when gaze leaves the target (seconds per second).")]
    public float decayRate = 1.0f;

    [Header("References")]
    [Tooltip("Drag OVRCameraRig > TrackingSpace > CenterEyeAnchor here, or leave null to find at runtime.")]
    public Transform centerEyeAnchor;

    [Tooltip("The circular Image whose fillAmount shows dwell progress.")]
    public Image dwellProgressImage;

    [Header("Visual Feedback")]
    public Color idleColor   = new Color(1f, 1f, 1f, 0.35f);
    public Color readyColor  = new Color(0.4f, 0.9f, 1f, 0.75f);

    // ── State ──────────────────────────────────────────────────────────────
    float         _dwellTimer   = 0f;
    bool          _isReady      = false;
    Renderer      _renderer;
    MaterialPropertyBlock _propBlock;

    // Raised when the dwell threshold is first reached.
    // Wire up your content-reveal logic here or subscribe from another script.
    public System.Action OnDwellReady;

    // ── Lifecycle ──────────────────────────────────────────────────────────

    void Awake()
    {
        _renderer  = GetComponent<Renderer>();
        _propBlock = new MaterialPropertyBlock();

        // Auto-find the center eye anchor if not assigned in the Inspector
        if (centerEyeAnchor == null)
        {
            var rig = FindObjectOfType<OVRCameraRig>();
            if (rig != null)
                centerEyeAnchor = rig.centerEyeAnchor;
            else
                Debug.LogWarning("[GazeDwellTarget] OVRCameraRig not found. Assign centerEyeAnchor manually.", this);
        }

        if (dwellProgressImage != null)
            dwellProgressImage.fillAmount = 0f;

        ApplyColor(idleColor);
    }

    void Update()
    {
        if (centerEyeAnchor == null) return;

        bool gazeHit = CastGazeRay();

        // ── Timer update ──────────────────────────────────────────────────
        if (gazeHit)
        {
            _dwellTimer = Mathf.Min(_dwellTimer + Time.deltaTime, dwellThreshold);
        }
        else
        {
            _dwellTimer = Mathf.Max(_dwellTimer - decayRate * Time.deltaTime, 0f);
        }

        // ── Progress UI ───────────────────────────────────────────────────
        float progress = _dwellTimer / dwellThreshold;
        if (dwellProgressImage != null)
            dwellProgressImage.fillAmount = progress;

        // ── Ready state transition ────────────────────────────────────────
        bool nowReady = _dwellTimer >= dwellThreshold;
        if (nowReady && !_isReady)
        {
            _isReady = true;
            ApplyColor(readyColor);
            OnDwellReady?.Invoke();
            Debug.Log("[GazeDwellTarget] Ready — waiting for confirmation gesture.", this);
        }
        else if (!nowReady && _isReady)
        {
            // Gaze left before confirmation; reset
            _isReady = false;
            ApplyColor(idleColor);
        }
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    bool CastGazeRay()
    {
        Ray ray = new Ray(centerEyeAnchor.position, centerEyeAnchor.forward);
        // Only test against this object's own collider to avoid false hits
        return Physics.Raycast(ray, out RaycastHit hit, 10f) && hit.collider.gameObject == gameObject;
    }

    void ApplyColor(Color color)
    {
        if (_renderer == null) return;
        _renderer.GetPropertyBlock(_propBlock);
        _propBlock.SetColor("_Color", color); // Built-in render pipeline property
        _renderer.SetPropertyBlock(_propBlock);
    }

    /// <summary>
    /// Call from a gesture-detection script once the user confirms.
    /// Resets the dwell state so the hotspot can be triggered again.
    /// </summary>
    public void Confirm()
    {
        Debug.Log("[GazeDwellTarget] Confirmed!", this);
        _dwellTimer = 0f;
        _isReady    = false;
        ApplyColor(idleColor);
        if (dwellProgressImage != null)
            dwellProgressImage.fillAmount = 0f;
    }

    /// <summary>Returns true if the dwell threshold has been reached and the target is awaiting gesture confirmation.</summary>
    public bool IsReady => _isReady;
}
