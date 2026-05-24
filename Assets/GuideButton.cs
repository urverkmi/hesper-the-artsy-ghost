using UnityEngine;

// Selectable button for the controller-ray flow. Mirrors ContactPoint's
// hover/select pattern so ControllerSelect can drive it with the same code
// path. When clicked, asks ArtworkAnchor to reveal the contact points.
//
// Layout-agnostic: works whether this script lives on the empty parent or on
// the Background child. Renderer is found via GetComponentInChildren so the
// hover highlight always resolves to the visible cube.
[RequireComponent(typeof(Collider))]
public class GuideButton : MonoBehaviour
{
    public ArtworkAnchor artworkAnchor;

    [Tooltip("Color the button background turns while the controller ray is over it.")]
    public Color hoverColor = new Color(1f, 0.86f, 0.4f, 1f); // warm amber by default

    [Tooltip("Optional: explicitly point at the Renderer whose color should change on hover. " +
             "If left empty, the script grabs the first MeshRenderer it finds on this GO or its children.")]
    public MeshRenderer targetRenderer;

    private Material mat;
    private Color baseColor;
    private bool hovered;
    private bool consumed;

    void Start()
    {
        if (!targetRenderer)
        {
            targetRenderer = GetComponent<MeshRenderer>();
            if (!targetRenderer) targetRenderer = GetComponentInChildren<MeshRenderer>(true);
        }

        if (targetRenderer)
        {
            mat = targetRenderer.material;
            baseColor = mat.color;
            Debug.Log($"[GuideButton] Bound renderer on '{targetRenderer.gameObject.name}'. Shader='{mat.shader.name}', baseColor={baseColor}.");
            if (!mat.HasProperty("_Color"))
            {
                Debug.LogWarning($"[GuideButton] Shader '{mat.shader.name}' has no '_Color' property — material.color writes will be ignored. " +
                                 "Switch the material's shader to 'Unlit/Color', 'Sprites/Default', or 'Standard' for hover to work.");
            }
        }
        else
        {
            Debug.LogWarning("[GuideButton] No MeshRenderer found on this object or its children — hover highlight will be disabled.");
        }

        if (!artworkAnchor) artworkAnchor = FindObjectOfType<ArtworkAnchor>();
    }

    // Hover color is applied in LateUpdate (after Update, before Render) so it
    // actually survives long enough to be drawn for one frame. ControllerSelect
    // re-asserts SetHovered(true) every frame the ray is on the button.
    public void SetHovered(bool state)
    {
        hovered = state;
    }

    public void OnSelected()
    {
        if (consumed) return;
        consumed = true;
        if (artworkAnchor) artworkAnchor.ActivateContactPoints();
        Debug.Log("[GuideButton] Selected: contact points activated.");
        // Visibility of the button is controlled by ArtworkAnchor — we don't
        // SetActive(false) here, otherwise we may toggle the wrong node and
        // leave the rest of the button stuck in an inconsistent state.
    }

    public void ResetButton()
    {
        consumed = false;
        if (mat) mat.color = baseColor;
    }

    void LateUpdate()
    {
        if (mat) mat.color = hovered ? hoverColor : baseColor;
        hovered = false; // ControllerSelect must re-set on next frame's Update if still hovering
    }
}
