using UnityEngine;

public class ProximityManager : MonoBehaviour
{
    [Tooltip("Distance at which the user is considered 'near' the painting (button shows).")]
    public float activateDistance = 1.2f;

    [Tooltip("Extra distance past activateDistance before we consider the user 'far' again. " +
             "Hysteresis prevents flicker when standing right at the boundary.")]
    public float deactivateMargin = 0.15f;

    public ArtworkAnchor artworkAnchor;

    private Transform headset;
    private bool isNear = false;
    private bool everApproached = false;

    private float _lastHeartbeatTime;

    void Start()
    {
        headset = FindObjectOfType<OVRCameraRig>().centerEyeAnchor;
        if (!artworkAnchor) artworkAnchor = FindObjectOfType<ArtworkAnchor>();
        Debug.Log($"[ProximityManager] Start. headset={(headset != null)} artworkAnchor={(artworkAnchor != null)} activateDistance={activateDistance}m");
    }

    void Update()
    {
        if (!artworkAnchor) return;

        if (!artworkAnchor.IsPlaced)
        {
            // Heartbeat every 3s while waiting on QR placement.
            if (Time.time - _lastHeartbeatTime > 3f)
            {
                _lastHeartbeatTime = Time.time;
                Debug.Log("[ProximityManager] Waiting — ArtworkAnchor not yet placed (no QR lock).");
            }
            return;
        }

        float dist = Vector3.Distance(headset.position, artworkAnchor.transform.position);

        if (Time.time - _lastHeartbeatTime > 1.5f)
        {
            _lastHeartbeatTime = Time.time;
            Debug.Log($"[ProximityManager] dist={dist:F2}m  threshold={activateDistance}m  headset={headset.position}  anchor={artworkAnchor.transform.position}");
        }

        // Asymmetric thresholds for hysteresis:
        //   if currently far, we go near at  dist <= activateDistance
        //   if currently near, we go far  at dist  > activateDistance + margin
        bool wantNear = isNear
            ? dist <= activateDistance + deactivateMargin
            : dist <= activateDistance;

        if (wantNear == isNear) return;
        isNear = wantNear;

        Debug.Log($"[ProximityManager] {(isNear ? "ENTERED" : "LEFT")} near zone at dist={dist:F2}m (everApproached={everApproached})");

        if (isNear)
        {
            if (!everApproached)
            {
                everApproached = true;
                artworkAnchor.OnUserApproached(); // first-approach side effects (hides guide image)
            }
            artworkAnchor.SetGuideButtonVisible(true);
        }
        else
        {
            artworkAnchor.SetGuideButtonVisible(false);
        }
    }

    public void ResetState()
    {
        isNear = false;
        everApproached = false;
    }
}
