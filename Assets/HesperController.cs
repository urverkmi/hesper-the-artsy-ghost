using UnityEngine;

public class HesperController : MonoBehaviour
{
    public Transform[] contactPoints;
    public float condenseDuration = 2f;
    
    private Vector3 originalScale;
    private Vector3 originalPosition;
    private Material mat;
    private bool isCondensing = false;
    private float condenseTimer = 0f;


    void Start()
    {
        originalScale = transform.localScale;
        originalPosition = transform.localPosition;
        mat = GetComponent<Renderer>().material;
    }

    public Vector3 GetOriginalScale()
    {
        return originalScale;
    }

    public void ResetState()
    {
        isCondensing = false;
        condenseTimer = 0f;
        transform.localScale = originalScale;
        transform.localPosition = originalPosition;
    }

    public void StartCondensing()
    {
        Debug.Log("StartCondensing called");
        isCondensing = true;
        condenseTimer = 0f;
        
        // Launch wisps from Hesper's current position
        var wispEffect = GetComponent<WispEffect>();
        Debug.Log("WispEffect found: " + (wispEffect != null));

        if (wispEffect != null)
        {
            wispEffect.Launch(transform.position);
        }
    }

    private System.Collections.IEnumerator FadeInPoints()
    {
        float fadeDuration = 0.5f;
        float elapsed = 0f;
        
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(0f, 0.4f, elapsed / fadeDuration);
            
            foreach (var point in contactPoints)
            {
                var mat = point.GetComponent<Renderer>().material;
                var color = mat.color;
                color.a = alpha;
                mat.color = color;
            }
            yield return null;
        }
    }

    void Update()
    {

        if (!isCondensing) return;
    
        Debug.Log("isCondensing is true, frame: " + Time.frameCount);
        
        if (!isCondensing) {
            // Gentle floating motion
            float yOffset = Mathf.Sin(Time.time * 0.5f) * 0.02f;
            float xOffset = Mathf.Cos(Time.time * 0.3f) * 0.01f;
            transform.localPosition = originalPosition + new Vector3(xOffset, yOffset, 0);
        }

        if (isCondensing)
        {
            Debug.Log("Condensing: " + condenseTimer + " / " + condenseDuration);
        }

        condenseTimer += Time.deltaTime;
        float t = Mathf.Clamp01(condenseTimer / condenseDuration);
        
        // Ease in-out curve for smoother animation
        float easedT = t * t * (3f - 2f * t);

        // Shrink the blob
        transform.localScale = Vector3.Lerp(originalScale, Vector3.zero, easedT);
        
        // Fade out the blob
        Color c = mat.GetColor("_MainColor");
        c.a = Mathf.Lerp(0.3f, 0f, easedT);
        mat.SetColor("_MainColor", c);

        // When done, disable blob and enable contact points
        if (t >= 1f)
        {
            GetComponent<Renderer>().enabled = false;
            GetComponent<Collider>().enabled = false;
            foreach (var point in contactPoints)
            {
                point.gameObject.SetActive(true);
                // Start transparent and fade in
                var mat = point.GetComponent<Renderer>().material;
                var color = mat.color;
                color.a = 0f;
                mat.color = color;
            }
            StartCoroutine(FadeInPoints());
        }
    }
}