using UnityEngine;

public class QuadController : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        var cfg = AudioSettings.GetConfiguration();
        cfg.speakerMode = AudioSpeakerMode.Quad;

        Debug.Log("mode : " + AudioSettings.speakerMode);
        Debug.Log("capacite : " + AudioSettings.driverCapabilities);

    }
}
