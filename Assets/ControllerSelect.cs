using UnityEngine;
using TMPro;

public class ControllerSelect : MonoBehaviour
{
    public GameObject infoPanelPrefab;
    
    private GameObject activePanel;
    private Transform rightHand;

    private LineRenderer lineRenderer;


    void Start()
    {
        var rig = FindObjectOfType<OVRCameraRig>();
        rightHand = rig.rightControllerAnchor;
        lineRenderer = rightHand.GetComponentInChildren<LineRenderer>();
    }

    void Update()
    {
        Debug.DrawRay(rightHand.position, rightHand.forward * 3f, Color.red);

        // Draw ray from right controller
        Ray ray = new Ray(rightHand.position, rightHand.forward);

        // Update ray visual
        if (lineRenderer != null) {
            lineRenderer.SetPosition(0, rightHand.position);
        }

        // Highlight on hover
        if (Physics.Raycast(ray, out RaycastHit hit, 10f))
        {
            lineRenderer.SetPosition(1, hit.point);


            // for testing hesper animation
            // var presence = hit.collider.GetComponent<HesperController>();
            // if (presence != null)
            // {
            //     if (OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger, 
            //         OVRInput.Controller.RTouch)
            //         || Input.GetKeyDown(KeyCode.Space))
            //     {
            //         Debug.Log("Activating experience");
            //         presence.StartCondensing();
            //     }
            // }

            var point = hit.collider.GetComponent<ContactPoint>();
            if (point != null)
            {
                point.SetHovered(true);

                // Select contact point on trigger press
                if (OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger, 
                    OVRInput.Controller.RTouch)
                    || Input.GetKeyDown(KeyCode.Space))
                {
                    point.SetSelected();
                    ShowInfo(point);
                    Debug.Log("Selected: " + point.infoText);
                }
            }
        } else
        {
            // No hit — extend ray 3 meters forward
            lineRenderer.SetPosition(1, rightHand.position + rightHand.forward * 3f);
        }
    }

    public void ClearPanel()
    {
        if (activePanel != null)
            Destroy(activePanel);
        activePanel = null;
    }

    void ShowInfo(ContactPoint point)
    {
        // Dismiss existing panel
        if (activePanel != null)
            Destroy(activePanel);

        // Spawn panel to the right of the artwork
        Vector3 panelPos = point.transform.position + new Vector3(0.4f, 0, 0);
        activePanel = Instantiate(infoPanelPrefab, panelPos, 
            Quaternion.identity);
        
        // Face the camera
        var cam = FindObjectOfType<OVRCameraRig>().centerEyeAnchor;
        activePanel.transform.LookAt(cam);
        activePanel.transform.Rotate(0, 180, 0); // flip so text isn't mirrored

        // Set content
        activePanel.GetComponentInChildren<TextMeshProUGUI>().text = 
            point.infoText;
        activePanel.tag = "InfoPanel";
    }
}