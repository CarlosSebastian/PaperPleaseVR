using UnityEngine;

public static class FPSUnlocker
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        // Create a persistent GameObject to run the refresh rate coroutine
        GameObject go = new GameObject("FPSUnlockerObject");
        Object.DontDestroyOnLoad(go);
        go.AddComponent<FPSUnlockerRunner>();
    }
}

public class FPSUnlockerRunner : MonoBehaviour
{
    private void Start()
    {
        // Uncap application target frame rate to 90 FPS
        Application.targetFrameRate = 90;
        Debug.Log("[FPSUnlocker] Application.targetFrameRate set to " + Application.targetFrameRate);

        StartCoroutine(SetQuestRefreshRate());
    }

    private System.Collections.IEnumerator SetQuestRefreshRate()
    {
        // Wait a few seconds for VR Display to be fully ready
        yield return new WaitForSeconds(2.0f);

        // Try Meta Quest display frequency API
        try
        {
            if (OVRManager.display != null)
            {
                float[] freqs = OVRManager.display.displayFrequenciesAvailable;
                if (freqs != null && freqs.Length > 0)
                {
                    float targetFreq = 90.0f; // Default target
                    
                    // Check if 90Hz or 120Hz is supported
                    foreach (float f in freqs)
                    {
                        if (Mathf.Approximately(f, 90.0f))
                        {
                            targetFreq = 90.0f;
                        }
                        else if (Mathf.Approximately(f, 120.0f))
                        {
                            targetFreq = 120.0f;
                        }
                    }
                    
                    OVRManager.display.displayFrequency = targetFreq;
                    Debug.Log("[FPSUnlocker] Requested OVR display frequency: " + targetFreq + "Hz");
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[FPSUnlocker] OVRManager display frequency request failed: " + e.Message);
        }
    }
}
