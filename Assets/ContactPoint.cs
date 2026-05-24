using UnityEngine;

// Where the visual annotation is placed relative to the painting.
public enum VisualPlacement
{
    None,                // no visual; audio-only segment
    OverlayOnPainting,   // image quad covers the painting (uses the blue-box rect)
    BesidePainting,      // image quad sits to the right of the painting at the same size
}

public class ContactPoint : MonoBehaviour
{
    [TextArea]
    public string infoText; // useful for debug/logging

    [Header("Visual")]
    public VisualPlacement visualPlacement = VisualPlacement.OverlayOnPainting;
    public Texture2D visual;

    [Tooltip("Optional teaser image shown over the painting while the user is hovering this contact point. Removed on hover-exit; replaced by `visual` when pressed.")]
    public Texture2D previewVisual;

    [Tooltip("Seconds the visual stays at full opacity before fading. Set <=0 to skip the visual entirely.")]
    public float visualHoldSeconds = 5f;

    [Tooltip("Fade duration after the hold time.")]
    public float visualFadeSeconds = 0.5f;

    [Header("Audio")]
    public AudioClip audioClip;

    [Tooltip("If > 0, override the audio length used to gate when contact points return. Otherwise audioClip.length is used.")]
    public float audioDurationOverride = -1f;

    private Material mat;
    private Color baseColor;
    private bool hovered;
    private bool selected;

    void Start()
    {
        // Renderer might live on this GO (sphere case) or on a child (Background
        // child of a button-shaped contact point).
        var rend = GetComponent<Renderer>();
        if (!rend) rend = GetComponentInChildren<Renderer>(true);
        if (rend)
        {
            mat = rend.material;
            baseColor = mat.color;
        }
    }

    public void SetHovered(bool state)
    {
        hovered = state;
    }

    public void SetSelected()
    {
        selected = true;
        if (mat) mat.color = new Color(0, 1, 0, 0.8f);
    }

    void LateUpdate()
    {
        if (mat && !selected)
        {
            mat.color = hovered ? new Color(1, 1, 1, 0.6f) : baseColor;
        }
        hovered = false;
    }
}
