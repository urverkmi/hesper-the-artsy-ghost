using UnityEngine;
using System.Collections.Generic;

public class WispEffect : MonoBehaviour
{
    public GameObject wispPrefab;
    public Transform[] targets;
    public float travelDuration = 1.5f;
    public int wispsPerTarget = 4;

    private List<WispData> activeWisps = new List<WispData>();
    private float timer;
    private bool isPlaying = false;

    private struct WispData
    {
        public GameObject obj;
        public Vector3 startPos;
        public Transform target;
        public float delay;
        public float arcHeight;
        public Vector3 arcDirection;
        public float speedVariation;
    }

    public void Launch(Vector3 origin)
    {
        activeWisps.Clear();

        for (int t = 0; t < targets.Length; t++)
        {
            for (int i = 0; i < wispsPerTarget; i++)
            {
                // Spread start positions across Hesper's volume
                Vector3 startPos = origin + Random.insideUnitSphere * 0.12f;

                var wisp = Instantiate(wispPrefab, startPos, Quaternion.identity);
                var ps = wisp.GetComponent<ParticleSystem>();
                if (ps != null) ps.Play();

                // Randomize the arc for each wisp
                Vector3 randomArc = new Vector3(
                    Random.Range(-1f, 1f),
                    Random.Range(-0.5f, 1f),
                    Random.Range(-1f, 1f)
                ).normalized;

                activeWisps.Add(new WispData
                {
                    obj = wisp,
                    startPos = startPos,
                    target = targets[t],
                    delay = Random.Range(0f, 0.3f),
                    arcHeight = Random.Range(0.05f, 0.2f),
                    arcDirection = randomArc,
                    speedVariation = Random.Range(0.8f, 1.2f)
                });
            }
        }

        timer = 0f;
        isPlaying = true;
    }

    void Update()
    {
        if (!isPlaying) return;

        timer += Time.deltaTime;

        bool allDone = true;

        for (int i = 0; i < activeWisps.Count; i++)
        {
            var wisp = activeWisps[i];
            if (wisp.obj == null) continue;

            // Each wisp starts at a slightly different time
            float localTime = timer - wisp.delay;
            if (localTime < 0f)
            {
                allDone = false;
                continue;
            }

            float localDuration = travelDuration * wisp.speedVariation;
            float t = Mathf.Clamp01(localTime / localDuration);

            // Ease out — fast start, gentle arrival
            float easedT = 1f - Mathf.Pow(1f - t, 3f);

            // Lerp toward target with unique arc
            Vector3 straight = Vector3.Lerp(wisp.startPos, 
                wisp.target.position, easedT);
            float arc = Mathf.Sin(easedT * Mathf.PI) * wisp.arcHeight;
            Vector3 arcOffset = wisp.arcDirection * arc;

            wisp.obj.transform.position = straight + arcOffset;

            if (t >= 1f)
            {
                Destroy(wisp.obj, 0.5f);
            }
            else
            {
                allDone = false;
            }
        }

        if (allDone)
        {
            isPlaying = false;
        }
    }
}