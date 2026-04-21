using UnityEngine;

public class ProximityManager : MonoBehaviour
{
    public float activateDistance = 1.2f;
    
    private Transform headset;
    private HesperController hesperController;
    private bool activated = false;

    void Start()
    {
        headset = FindObjectOfType<OVRCameraRig>().centerEyeAnchor;
        hesperController = GetComponent<HesperController>();
    }

    void Update()
    {
        if (activated) return;

        float dist = Vector3.Distance(headset.position, transform.position);

        if (dist <= activateDistance)
        {
            activated = true;
            hesperController.StartCondensing();
        }
    }

    public void ResetState()
    {
        activated = false;
    }
}