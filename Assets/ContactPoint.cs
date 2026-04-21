using UnityEngine;

public enum AnnotationType
{
    None,
    HighlightRegion,
    CompositionOverlay,
    ReferenceImage
}

public class ContactPoint : MonoBehaviour
{
    [TextArea]
    public string infoText;
    
    public AnnotationType annotationType;
    public GameObject annotationPrefab;

    private Material mat;
    private Color baseColor;
    private bool hovered;

    void Start()
    {
        mat = GetComponent<Renderer>().material;
        baseColor = mat.color;
    }

    public void SetHovered(bool state)
    {
        hovered = state;
        mat.color = hovered
            ? new Color(1, 1, 1, 0.6f)
            : baseColor;
    }

    public void SetSelected()
    {
        mat.color = new Color(0, 1, 0, 0.8f);
    }

    void LateUpdate()
    {
        if (hovered) SetHovered(false);
    }
}