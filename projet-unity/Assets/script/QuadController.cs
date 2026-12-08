using UnityEngine;

// Force la sortie audio en quadriphonie (avant-gauche, avant-droite, arrière-gauche, arrière-droite).
// S'exécute avant tous les autres scripts : réinitialiser l'audio coupe les sons en cours.
[DefaultExecutionOrder(-1000)]
public class QuadController : MonoBehaviour
{
    void Awake()
    {
        var cfg = AudioSettings.GetConfiguration();
        if (cfg.speakerMode != AudioSpeakerMode.Quad)
        {
            cfg.speakerMode = AudioSpeakerMode.Quad;
            if (!AudioSettings.Reset(cfg))
                Debug.LogError("Impossible de passer la sortie audio en quadriphonie");
        }

        Debug.Log("Mode : " + AudioSettings.speakerMode + " / carte son : " + AudioSettings.driverCapabilities);

        var caps = AudioSettings.driverCapabilities;
        if (caps == AudioSpeakerMode.Mono || caps == AudioSpeakerMode.Stereo || caps == AudioSpeakerMode.Prologic)
        {
            Debug.LogWarning("La carte son ne déclare que " + caps +
                             " : les canaux arrière seront repliés sur l'avant. Brancher une interface 4 sorties ou plus.");
        }
    }
}
