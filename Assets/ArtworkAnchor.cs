using UnityEngine;

public class ArtworkAnchor : MonoBehaviour
{
    public GameObject hesperObject;
    public GameObject[] contactPoints;
    public float artworkWidth = 0.3f;  // measure your picture
    public float artworkHeight = 0.4f; // measure your picture

    private Transform rightHand;
    private bool placed = false;

    private GameObject reticle;


    void Start()
    {
        rightHand = FindObjectOfType<OVRCameraRig>().rightControllerAnchor;

        hesperObject.SetActive(false);
        foreach (var point in contactPoints)
            point.SetActive(false);

        // Create a small reticle dot
        reticle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        reticle.transform.localScale = new Vector3(0.02f, 0.02f, 0.02f);
        reticle.GetComponent<Collider>().enabled = false;
        reticle.GetComponent<Renderer>().material.shader = Shader.Find("Unlit/Color");
        reticle.GetComponent<Renderer>().material.color = Color.white;
    }

    void Update()
    {
        if (placed)
        {
            reticle.SetActive(false);
            return;
        }

        // Reticle follows controller aim
        reticle.transform.position = rightHand.position + rightHand.forward * 0.8f;
        reticle.SetActive(true);

        if (OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger,
            OVRInput.Controller.RTouch))
        {
            Vector3 placementPoint = rightHand.position + rightHand.forward * 0.8f;
            Vector3 userPos = FindObjectOfType<OVRCameraRig>().centerEyeAnchor.position;
            Vector3 normal = (userPos - placementPoint).normalized;
            normal.y = 0;
            normal.Normalize();

            PlaceAtArtwork(placementPoint, normal);
        }
    }

    void PlaceAtArtwork(Vector3 center, Vector3 wallNormal)
    {
        // Position this parent object at the artwork center
        transform.position = center;

        // Face away from the wall
        transform.rotation = Quaternion.LookRotation(wallNormal);

        // Position Hesper floating slightly in front of the painting
        hesperObject.transform.position = center + wallNormal * 0.3f;
        hesperObject.SetActive(true);

        // Position contact points relative to artwork center
        // These offsets are in wall-local space:
        // x = left/right along the wall
        // y = up/down
        // z = distance from wall (along normal)
        Vector3 right = Vector3.Cross(Vector3.up, wallNormal).normalized;
        Vector3 up = Vector3.up;
        float offset = 0.05f; // how far in front of the painting

        // Example: three points on different regions of the artwork
        // Adjust these based on your actual picture
        contactPoints[0].transform.position = center
            + right * (artworkWidth * 0.3f)
            + up * (artworkHeight * 0.3f)
            + wallNormal * offset;

        contactPoints[1].transform.position = center
            - right * (artworkWidth * 0.25f)
            - up * (artworkHeight * 0.2f)
            + wallNormal * offset;

        contactPoints[2].transform.position = center
            + right * (artworkWidth * 0.1f)
            - up * (artworkHeight * 0.3f)
            + wallNormal * offset;

        placed = true;
        Debug.Log("Artwork anchored at " + center);
    }
}