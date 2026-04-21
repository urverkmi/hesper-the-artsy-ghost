using UnityEngine;

public class ResetManager : MonoBehaviour
{
    public HesperController hesperController;
    public ProximityManager proximityManager;
    public ArtworkAnchor artworkAnchor;
    public GameObject hesperObject;
    public GameObject[] contactPoints;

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

        // Hide contact points
        foreach (var point in contactPoints)
        {
            point.SetActive(false);
            // Reset color
            var mat = point.GetComponent<Renderer>().material;
            var color = mat.color;
            color.a = 0.3f;
            mat.color = color;
        }

        // Restore Hesper
        hesperObject.GetComponent<Renderer>().enabled = true;
        hesperObject.GetComponent<Collider>().enabled = true;
        hesperObject.transform.localScale = hesperController.GetOriginalScale();

        // Reset Hesper's material
        var hesperMat = hesperObject.GetComponent<Renderer>().material;
        Color c = hesperMat.GetColor("_MainColor");
        c.a = 0.3f;
        hesperMat.SetColor("_MainColor", c);

        hesperController.ResetState();
        proximityManager.ResetState();

        FindObjectOfType<ControllerSelect>().ClearPanel();
    }
}