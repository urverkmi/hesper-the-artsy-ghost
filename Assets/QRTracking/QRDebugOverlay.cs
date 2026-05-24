using UnityEngine;

// Tiny IMGUI overlay that reports QR tracker state. Place on any GameObject in
// the scene (no UI Canvas needed). Appears as a HUD because it renders on the
// headset's eye buffer via OnGUI.
public class QRDebugOverlay : MonoBehaviour
{
    public QRArtworkTracker tracker;
    public Vector2 screenPosition = new Vector2(24f, 24f);
    public int fontSize = 28;

    private GUIStyle _style;

    private void OnGUI()
    {
        if (!tracker) return;

        if (_style == null)
        {
            _style = new GUIStyle(GUI.skin.label)
            {
                fontSize = fontSize,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
        }

        string label;
        if (tracker.GetPaintingPose(out _))
        {
            label = $"QR: locked ({tracker.LastPayload})";
            _style.normal.textColor = Color.green;
        }
        else if (tracker.IsDetected)
        {
            label = $"QR: detected ({tracker.LastPayload}) — stabilizing...";
            _style.normal.textColor = Color.yellow;
        }
        else
        {
            label = "QR: searching...";
            _style.normal.textColor = Color.white;
        }

        var rect = new Rect(screenPosition.x, screenPosition.y, 900f, 48f);
        // Drop shadow for readability over passthrough.
        var shadowStyle = new GUIStyle(_style) { normal = { textColor = new Color(0, 0, 0, 0.8f) } };
        GUI.Label(new Rect(rect.x + 2, rect.y + 2, rect.width, rect.height), label, shadowStyle);
        GUI.Label(rect, label, _style);
    }
}
