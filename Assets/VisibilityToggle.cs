using System.Collections.Generic;
using UnityEngine;

// Hold a controller button (default: A on the right Touch) to hide everything
// visually in the scene. Release to restore. A "peek away" gesture.
//
// Implementation notes:
//   • Uses Renderer.enabled / Collider.enabled rather than SetActive, because
//     deactivating ArtworkAnchor would stop its in-flight coroutines (e.g.,
//     the intro-audio wait that reveals contact points), and they would never
//     resume on release.
//   • Tracks exactly which components we disabled so un-hiding only re-enables
//     those, leaving alone anything user code legitimately turned off.
//   • Skips components on inactive GameObjects: their visibility is already
//     governed by SetActive, and toggling Renderer.enabled on a component
//     whose GameObject is inactive can leave stale state once the GO is
//     re-activated (e.g., contact points failing to appear if visibility was
//     toggled during the intro, before ActivationRoutine SetActive(true)s them).
//   • AnnotationManager-spawned visuals (which are not under the roots) and
//     audio are routed through AnnotationManager.SetVisualsHidden so they
//     pause/resume without losing consumed state.
public class VisibilityToggle : MonoBehaviour
{
    [Header("Input")]
    public OVRInput.Button holdButton = OVRInput.Button.One;        // A on RTouch
    public OVRInput.Controller controller = OVRInput.Controller.RTouch;

    [Header("Targets")]
    [Tooltip("Roots whose Renderers/Colliders are disabled while held. If empty, the ArtworkAnchor in the scene is used.")]
    public GameObject[] roots;

    [Tooltip("Optional. If set, dynamically spawned visuals and audio are also hidden/paused.")]
    public AnnotationManager annotationManager;

    private bool _hidden;
    private readonly List<Renderer> _disabledRenderers = new();
    private readonly List<Collider> _disabledColliders = new();
    private readonly List<Renderer> _scratchR = new();
    private readonly List<Collider> _scratchC = new();

    void Awake()
    {
        if (roots == null || roots.Length == 0)
        {
            var anchor = FindObjectOfType<ArtworkAnchor>();
            if (anchor) roots = new[] { anchor.gameObject };
        }
        if (!annotationManager) annotationManager = FindObjectOfType<AnnotationManager>();
    }

    void Update()
    {
        bool down = OVRInput.Get(holdButton, controller);
        if (down != _hidden) SetHidden(down);
    }

    public void SetHidden(bool hidden)
    {
        if (_hidden == hidden) return;
        _hidden = hidden;

        if (hidden) Hide();
        else Show();

        if (annotationManager) annotationManager.SetVisualsHidden(hidden);
    }

    private void Hide()
    {
        if (roots == null) return;
        foreach (var go in roots)
        {
            if (!go) continue;

            go.GetComponentsInChildren(false, _scratchR);
            foreach (var r in _scratchR)
            {
                if (r && r.enabled) { r.enabled = false; _disabledRenderers.Add(r); }
            }

            go.GetComponentsInChildren(false, _scratchC);
            foreach (var c in _scratchC)
            {
                if (c && c.enabled) { c.enabled = false; _disabledColliders.Add(c); }
            }
        }
    }

    private void Show()
    {
        foreach (var r in _disabledRenderers) if (r) r.enabled = true;
        foreach (var c in _disabledColliders) if (c) c.enabled = true;
        _disabledRenderers.Clear();
        _disabledColliders.Clear();
    }
}
