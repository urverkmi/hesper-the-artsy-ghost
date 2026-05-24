using UnityEngine;

public class ResetManager : MonoBehaviour
{
    public ProximityManager proximityManager;
    public ArtworkAnchor artworkAnchor;

    void Update()
    {
        // B button on right controller to reset
        if (OVRInput.GetDown(OVRInput.Button.Two, OVRInput.Controller.RTouch))
        {
            Reset();
        }
    }

    public void Reset()
    {
        Debug.Log("Resetting experience");

        // Destroy any active info panels
        var panels = GameObject.FindGameObjectsWithTag("InfoPanel");
        foreach (var panel in panels)
            Destroy(panel);

        if (proximityManager) proximityManager.ResetState();

        var controllerSelect = FindObjectOfType<ControllerSelect>();
        if (controllerSelect) controllerSelect.ClearPanel();

        // Send ArtworkAnchor back to "waiting for QR" so pressing B restarts
        // the full flow: scan QR -> guide image -> approach -> contact points.
        if (artworkAnchor) artworkAnchor.ResetPlacement();
    }
}
