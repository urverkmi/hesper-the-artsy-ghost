using UnityEngine;
using Meta.XR;

#if ZXING_ENABLED
[RequireComponent(typeof(PassthroughCameraAccess))]
[RequireComponent(typeof(QrCodeScanner))]
[RequireComponent(typeof(EnvironmentRaycastManager))]
#endif
public class QRArtworkTracker : MonoBehaviour
{
    // Offsets from the QR code center to the painting center, in the QR's
    // local wall plane. See HesperConfig for what the signs mean.
    public float paintingOffsetRight = HesperConfig.PaintingOffsetRight;
    public float paintingOffsetUp    = HesperConfig.PaintingOffsetUp;

    // The QR code must be seen continuously for this long before we "lock in"
    // a pose. Keeps us from snapping to a noisy first-frame detection.
    public float stableDetectionSeconds = HesperConfig.StableDetectionSeconds;

    // Optional: only accept a QR code whose payload text matches this.
    // Leave empty to accept any QR code.
    public string expectedPayload = "hesper";

    // When true, spawn a translucent blue wireframe rectangle at the computed
    // painting pose so you can eyeball-verify alignment with the physical
    // painting. Auto-destroys after debugMarkerDurationSeconds.
    public bool showDebugMarker = true;
    public float debugMarkerDurationSeconds = 5f;

    public bool IsDetected { get; private set; }
    public bool IsSearching { get; private set; } = true;
    public string LastPayload { get; private set; }

#if ZXING_ENABLED
    private QrCodeScanner _scanner;
    private EnvironmentRaycastManager _raycast;

    private Pose _paintingPose;
    private Vector3 _wallNormal;
    private bool _hasLockedPose;

    private string _stableKey;

    private float _firstDetectionTime;
    private float _lastMatchTime;

    private float _lastHeartbeatLogTime;

    // How long we can go without a match before giving up stability.
    private const float LostGraceSeconds = 0.35f;

    private void Awake()
    {
        _scanner = GetComponent<QrCodeScanner>();
        _raycast = GetComponent<EnvironmentRaycastManager>();
        Debug.Log($"[QRArtworkTracker] Awake. scanner={(_scanner != null)} raycast={(_raycast != null)} " +
                  $"expectedPayload='{expectedPayload}' offsetRight={paintingOffsetRight} offsetUp={paintingOffsetUp}");

        // EnvironmentRaycastManager uses the Quest 3 depth API. It needs
        // Depth API support and Scene/Depth permissions to produce hits.
        Debug.Log($"[QRArtworkTracker] EnvironmentRaycastManager.IsSupported = {EnvironmentRaycastManager.IsSupported}");
    }

    private void Start()
    {
        Debug.Log("[QRArtworkTracker] Start: searching for QR code via Passthrough Camera API.");
    }

    private async void Update()
    {
        if (_hasLockedPose) return;

        // Heartbeat every ~2s so you can tell from logs that Update is running
        // even when nothing is being detected.
        if (Time.time - _lastHeartbeatLogTime > 2f)
        {
            _lastHeartbeatLogTime = Time.time;
            Debug.Log("[QRArtworkTracker] ...still searching (no QR locked yet).");
        }


        var results = await _scanner.ScanFrameAsync();
        if (this == null) return; // destroyed during the await

        // null = scanner was busy (previous scan still in-flight). Don't touch
        // detection state — we have no new information this frame.
        if (results == null) return;

        // Fresh scan, nothing visible.
        if (results.Length == 0)
        {
            if (IsDetected && Time.unscaledTime - _lastMatchTime >= LostGraceSeconds)
            {
                Debug.Log("[QRArtworkTracker] Lost QR (grace expired), back to searching.");
                ResetStability();
            }
            return;
        }

        // Find the first result matching the expected payload (if any).
        QrCodeResult match = null;
        foreach (var r in results)
        {
            if (string.IsNullOrEmpty(expectedPayload) || r.text == expectedPayload)
            {
                match = r;
                break;
            }
        }

        if (match == null)
        {
            if (IsDetected && Time.unscaledTime - _lastMatchTime >= LostGraceSeconds)
            {
                Debug.Log($"[QRArtworkTracker] Saw {results.Length} QR(s) but none matched expectedPayload='{expectedPayload}' (grace expired).");
                ResetStability();
            }
            else if (!IsDetected)
            {
                Debug.Log($"[QRArtworkTracker] Saw {results.Length} QR(s) but none matched expectedPayload='{expectedPayload}'.");
            }
            return;
        }

        _lastMatchTime = Time.unscaledTime;

        if (!IsDetected)
        {
            Debug.Log($"[QRArtworkTracker] First detection: payload='{match.text}'. Stabilizing for {stableDetectionSeconds}s...");
            _firstDetectionTime = Time.unscaledTime;
        }

        IsDetected = true;
        IsSearching = false;
        LastPayload = match.text;

        if (_stableKey != match.text)
        {
            _stableKey = match.text;
            _firstDetectionTime = Time.unscaledTime;
        }

        // Stability measured in wall-clock time since first detection, so it
        // doesn't matter how often ScanFrameAsync actually returns a hit.
        var stableElapsed = Time.unscaledTime - _firstDetectionTime;
        Debug.Log($"StableElapsed={stableElapsed:F2}s (need {stableDetectionSeconds}s) results={results.Length}");

        if (stableElapsed < stableDetectionSeconds) return;

        if (TryComputePaintingPose(match, out var pose, out var normal))
        {
            _paintingPose = pose;
            _wallNormal = normal;
            _hasLockedPose = true;
            Debug.Log($"[QRArtworkTracker] LOCKED painting pose at pos={pose.position} normal={normal} (payload: {match.text})");

            if (showDebugMarker) SpawnDebugMarker(pose);
        }
        else
        {
            Debug.LogWarning("[QRArtworkTracker] Stable QR detected but environment raycast failed — is the Scene model loaded and USE_SCENE permission granted?");
        }
    }

    private void SpawnDebugMarker(Pose pose)
    {
        // Match the painting's physical dimensions so the outline lines up with
        // the actual frame on the wall.
        float w = 0.25f, h = 0.29f;
        var anchor = FindObjectOfType<ArtworkAnchor>();
        if (anchor != null)
        {
            w = anchor.artworkWidth;
            h = anchor.artworkHeight;
        }

        var go = new GameObject("QRArtworkDebugMarker");
        go.transform.SetPositionAndRotation(pose.position, pose.rotation);

        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.positionCount = 4;
        lr.widthMultiplier = 0.004f;
        lr.numCornerVertices = 2;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;

        // Sprites/Default supports vertex colors + alpha in the Built-in RP,
        // which the Hesper project uses.
        var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
        lr.material = new Material(shader);

        var color = new Color(0.3f, 0.6f, 1f, 0.65f); // translucent blue
        lr.startColor = color;
        lr.endColor = color;

        // Pose rotation is LookRotation(normal, up), so locally the painting
        // plane is XY and the wall normal is +Z.
        float hw = w * 0.5f;
        float hh = h * 0.5f;
        lr.SetPosition(0, new Vector3(-hw, -hh, 0f));
        lr.SetPosition(1, new Vector3( hw, -hh, 0f));
        lr.SetPosition(2, new Vector3( hw,  hh, 0f));
        lr.SetPosition(3, new Vector3(-hw,  hh, 0f));

        Destroy(go, debugMarkerDurationSeconds);
    }

    private void ResetStability()
    {
        IsDetected = false;
        IsSearching = !_hasLockedPose;
        _stableKey = null;
        _firstDetectionTime = 0f;
        _lastMatchTime = 0f;
    }

    public bool GetPaintingPose(out Pose pose, out Vector3 wallNormal)
    {
        pose = _paintingPose;
        wallNormal = _wallNormal;
        return _hasLockedPose;
    }

    public bool GetPaintingPose(out Pose pose)
    {
        pose = _paintingPose;
        return _hasLockedPose;
    }

    public void ResetTracking()
    {
        _hasLockedPose = false;
        _paintingPose = default;
        _wallNormal = default;
        LastPayload = null;
        ResetStability();
        Debug.Log("[QRArtworkTracker] ResetTracking — scanning again.");
    }

    private bool TryComputePaintingPose(QrCodeResult result, out Pose pose, out Vector3 wallNormal)
    {
        pose = default;
        wallNormal = default;

        if (result?.corners == null || result.corners.Length < 3)
        {
            Debug.LogWarning($"[QRArtworkTracker] Not enough QR corners to compute pose " +
                             $"(got {(result?.corners?.Length ?? 0)}, need >=3).");
            return false;
        }

        // ZXing ResultPoints for a QR code:
        //   [0] bottom-left finder
        //   [1] top-left finder
        //   [2] top-right finder
        //   [3] bottom-right alignment pattern (only present in QR v2+)
        // When the alignment pattern is missing we synthesize the 4th corner
        // from the finder-pattern L: BR = TR + (BL - TL).
        var uvs = new Vector2[4];
        uvs[0] = new Vector2(result.corners[0].x, result.corners[0].y);
        uvs[1] = new Vector2(result.corners[1].x, result.corners[1].y);
        uvs[2] = new Vector2(result.corners[2].x, result.corners[2].y);
        if (result.corners.Length >= 4)
        {
            uvs[3] = new Vector2(result.corners[3].x, result.corners[3].y);
        }
        else
        {
            uvs[3] = uvs[2] + (uvs[0] - uvs[1]);
            Debug.Log("[QRArtworkTracker] Only 3 QR corners; synthesized 4th from finder-pattern L.");
        }

        var centerUV = (uvs[0] + uvs[1] + uvs[2] + uvs[3]) * 0.25f;
        var centerRay = BuildWorldRay(result, centerUV);

        // Raycast the wall at the QR center to find distance + surface normal.
        if (!_raycast.Raycast(centerRay, out var centerHit))
        {
            // Diagnostic: tell us why the raycast failed.
            Debug.LogWarning(
                $"[QRArtworkTracker] Env raycast failed. ray.origin={centerRay.origin} " +
                $"ray.dir={centerRay.direction} centerUV={centerUV} " +
                $"IsSupported={EnvironmentRaycastManager.IsSupported}");

            // Sanity probe: does ANY env raycast succeed right now? If this
            // also fails, the Depth API isn't serving us hits (permission,
            // OVRManager settings, or unsupported device). If it hits, the
            // Depth API is alive but not seeing surface at the QR's direction.
            var forward = result.cameraPose.rotation * Vector3.forward;
            var forwardRay = new Ray(result.cameraPose.position, forward);
            var probeHit = _raycast.Raycast(forwardRay, out var fwdHit);
            Debug.LogWarning(
                $"[QRArtworkTracker] Probe: forward ray from camera {(probeHit ? $"HIT at {fwdHit.point} (dist={Vector3.Distance(forwardRay.origin, fwdHit.point):F2}m)" : "MISSED — depth API likely not producing hits")}");

            return false;
        }

        var plane = new Plane(centerHit.normal, centerHit.point);
        var centerDistance = Vector3.Distance(centerRay.origin, centerHit.point);

        // Project each corner onto the wall plane.
        var worldCorners = new Vector3[4];
        for (var i = 0; i < 4; i++)
        {
            var ray = BuildWorldRay(result, uvs[i]);
            worldCorners[i] = plane.Raycast(ray, out var d)
                ? ray.GetPoint(d)
                : ray.GetPoint(centerDistance);
        }

        var qrCenter = (worldCorners[0] + worldCorners[1] + worldCorners[2] + worldCorners[3]) * 0.25f;

        // QR local axes, matching QuestCameraKit's convention (QrCodeDisplayManager).
        var up    = (worldCorners[1] - worldCorners[0]).normalized;
        var right = (worldCorners[2] - worldCorners[1]).normalized;
        var normal = -Vector3.Cross(up, right).normalized;

        // Apply the QR -> painting offset in the QR's local plane.
        var paintingCenter = qrCenter
                             + right * paintingOffsetRight
                             + up    * paintingOffsetUp;

        // Rotation so forward = wall normal, up = along the painting's up.
        var rotation = Quaternion.LookRotation(normal, up);

        pose = new Pose(paintingCenter, rotation);
        wallNormal = normal;
        return true;
    }

    private static Ray BuildWorldRay(QrCodeResult result, Vector2 uv)
    {
        var viewport = new Vector2(Mathf.Clamp01(uv.x), Mathf.Clamp01(uv.y));
        var intrinsics = result.Intrinsics;
        var sensorResolution = (Vector2)intrinsics.SensorResolution;
        var currentResolution = (Vector2)result.captureResolution;
        if (currentResolution == Vector2.zero) currentResolution = sensorResolution;

        var crop = ComputeSensorCrop(sensorResolution, currentResolution);
        var sensorPoint = new Vector2(
            crop.x + crop.width  * viewport.x,
            crop.y + crop.height * viewport.y);

        var localDir = new Vector3(
            (sensorPoint.x - intrinsics.PrincipalPoint.x) / intrinsics.FocalLength.x,
            (sensorPoint.y - intrinsics.PrincipalPoint.y) / intrinsics.FocalLength.y,
            1f).normalized;

        var worldDir = result.cameraPose.rotation * localDir;
        return new Ray(result.cameraPose.position, worldDir);
    }

    private static Rect ComputeSensorCrop(Vector2 sensorResolution, Vector2 currentResolution)
    {
        if (sensorResolution == Vector2.zero)
        {
            return new Rect(0, 0, currentResolution.x, currentResolution.y);
        }

        var scale = new Vector2(
            currentResolution.x / sensorResolution.x,
            currentResolution.y / sensorResolution.y);
        var maxScale = Mathf.Max(scale.x, scale.y);
        if (maxScale <= 0) maxScale = 1f;
        scale /= maxScale;

        return new Rect(
            sensorResolution.x * (1f - scale.x) * 0.5f,
            sensorResolution.y * (1f - scale.y) * 0.5f,
            sensorResolution.x * scale.x,
            sensorResolution.y * scale.y);
    }
#else
    // ZXing DLL not present. Tracker is a no-op so the rest of the app compiles.
    public bool GetPaintingPose(out Pose pose, out Vector3 wallNormal)
    {
        pose = default;
        wallNormal = default;
        return false;
    }

    public bool GetPaintingPose(out Pose pose)
    {
        pose = default;
        return false;
    }

    public void ResetTracking() { }
#endif
}