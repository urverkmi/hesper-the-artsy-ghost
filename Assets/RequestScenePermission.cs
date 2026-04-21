using UnityEngine;
using UnityEngine.Android;

public class RequestScenePermission : MonoBehaviour
{
    void Start()
    {
        string scenePermission = "com.oculus.permission.USE_SCENE";
        
        if (!Permission.HasUserAuthorizedPermission(scenePermission))
        {
            Debug.Log("Requesting Scene permission...");
            Permission.RequestUserPermission(scenePermission);
        }
        else
        {
            Debug.Log("Scene permission already granted");
        }
    }
}