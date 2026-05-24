using UnityEngine;

public class StartupLog : MonoBehaviour
{
    void Awake()
    {
        Debug.Log("HESPER_STARTUP: App started");
    }
    
    void Start()
    {
        Debug.Log("HESPER_STARTUP: Scene loaded, QRTracker present: " 
            + (FindObjectOfType<QRArtworkTracker>() != null));
    }
}