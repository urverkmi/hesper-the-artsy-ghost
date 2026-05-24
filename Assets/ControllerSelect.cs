using UnityEngine;
using TMPro;

public class ControllerSelect : MonoBehaviour
{
    public GameObject infoPanelPrefab;
    public AnnotationManager annotationManager;

    private Transform rightHand;
    private LineRenderer lineRenderer;
    private ContactPoint _hoveredPoint;


    void Start()
    {
        var rig = FindObjectOfType<OVRCameraRig>();
        rightHand = rig.rightControllerAnchor;
        lineRenderer = rightHand.GetComponentInChildren<LineRenderer>();

        if (!annotationManager) annotationManager = FindObjectOfType<AnnotationManager>();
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

        ContactPoint frameHoverPoint = null;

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

            // Walk up the hierarchy: the collider may sit on a Background child
            // while the script lives on the parent (rectangle-shaped buttons,
            // composite layouts, etc.). GetComponentInParent handles both cases.
            var point = hit.collider.GetComponentInParent<ContactPoint>();
            if (point != null)
            {
                bool busyOrConsumed = annotationManager &&
                    (annotationManager.IsBusy || annotationManager.IsConsumed(point));

                if (!busyOrConsumed)
                {
                    point.SetHovered(true);
                    frameHoverPoint = point;
                }

                // Select contact point on trigger press
                if (!busyOrConsumed && (OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger,
                    OVRInput.Controller.RTouch)
                    || Input.GetKeyDown(KeyCode.Space)))
                {
                    point.SetSelected();
                    if (annotationManager) annotationManager.Show(point);
                    else ShowInfo(point); // fallback if no AnnotationManager wired
                    Debug.Log($"Selected ({point.visualPlacement}): {point.infoText}");
                    frameHoverPoint = null; // segment owns the overlay now
                }
            }

            var guideButton = hit.collider.GetComponentInParent<GuideButton>();
            if (guideButton != null)
            {
                guideButton.SetHovered(true);

                if (OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger,
                    OVRInput.Controller.RTouch)
                    || Input.GetKeyDown(KeyCode.Space))
                {
                    guideButton.OnSelected();
                }
            }
        } else
        {
            // No hit — extend ray 3 meters forward
            lineRenderer.SetPosition(1, rightHand.position + rightHand.forward * 3f);
        }

        if (frameHoverPoint != _hoveredPoint)
        {
            if (annotationManager)
            {
                if (frameHoverPoint) annotationManager.ShowPreview(frameHoverPoint);
                else annotationManager.HidePreview();
            }
            _hoveredPoint = frameHoverPoint;
        }
    }

    public void ClearPanel()
    {
        if (annotationManager) annotationManager.ClearAll();
        // legacy cleanup in case anything is still tagged InfoPanel
        foreach (var panel in GameObject.FindGameObjectsWithTag("InfoPanel"))
            Destroy(panel);
    }

    void ShowInfo(ContactPoint point)
    {
        // Spawn panel to the right of the artwork
        Vector3 panelPos = point.transform.position + new Vector3(0.4f, 0, 0);
        var panel = Instantiate(infoPanelPrefab, panelPos, Quaternion.identity);

        // Face the camera
        var cam = FindObjectOfType<OVRCameraRig>().centerEyeAnchor;
        panel.transform.LookAt(cam);
        panel.transform.Rotate(0, 180, 0); // flip so text isn't mirrored

        // Set content
        panel.GetComponentInChildren<TextMeshProUGUI>().text = point.infoText;
        panel.tag = "InfoPanel";
    }
}