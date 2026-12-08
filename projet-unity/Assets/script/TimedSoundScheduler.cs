using UnityEngine;

[System.Serializable]
public class TimedSound
{
    public string name;
    public AudioSource source;          // porte le clip et la position dans l'espace
    [Range(0, 23)] public int hour;
    [Range(0, 59)] public int minute;

    [Header("Animation (optionnel)")]
    public Animator animator;           // l'Animator de la source sonore
    public string stateName;            // nom exact de l'état d'animation dans l'Animator
}

// Son ET animation sont pilotés par la même horloge :
//  - le son joue pendant sa "fenêtre" (de l'heure de début à la fin du clip),
//    et démarre au bon endroit si on arrive en cours d'événement ;
//  - l'animation est placée à la bonne position selon l'heure (début avant l'événement,
//    fin après).
// Résultat : aucun décalage, même quand l'horloge saute (mode démonstration).
public class TimedSoundScheduler : MonoBehaviour
{
    public TimedSound[] sounds;

    [Tooltip("Écart (en secondes) toléré entre le son et l'horloge avant de recaler le son")]
    public float driftTolerance = 0.5f;

    void Start()
    {
        foreach (var s in sounds)
        {
            if (s.source != null) s.source.Stop();
            if (s.animator == null) continue;

            // L'animation n'avance plus toute seule : c'est l'horloge qui la place
            s.animator.speed = 0f;

            if (!string.IsNullOrEmpty(s.stateName) &&
                !s.animator.HasState(0, Animator.StringToHash(s.stateName)))
            {
                Debug.LogWarning("État d'animation introuvable pour " + s.name + " : " + s.stateName);
            }
        }
    }

    void Update()
    {
        if (RealTimeClock.Instance == null) return;
        float now = RealTimeClock.Instance.SecondsOfDay;

        foreach (var s in sounds)
        {
            if (s.source == null || s.source.clip == null) continue;

            float start = s.hour * 3600f + s.minute * 60f;
            float length = s.source.clip.length;
            float elapsed = now - start;                     // secondes écoulées depuis le début de l'événement
            bool inWindow = elapsed >= 0f && elapsed < length;

            // --- Animation : position selon l'heure ---
            if (s.animator != null && !string.IsNullOrEmpty(s.stateName))
            {
                float t = Mathf.Clamp01(elapsed / length);   // 0 avant l'événement, 1 après
                s.animator.Play(s.stateName, 0, t);
                s.animator.Update(0f);                       // applique la pose immédiatement
            }

            // --- Son : joue pendant la fenêtre, recalé sur l'horloge ---
            if (inWindow)
            {
                float target = Mathf.Min(elapsed, length - 0.05f);

                if (!s.source.isPlaying)
                {
                    // On ne (re)démarre pas dans les 0,1 dernières secondes, pour éviter un bégaiement final
                    if (elapsed < length - 0.1f)
                    {
                        Debug.Log("Démarrage de " + s.name);
                        s.source.time = target;
                        s.source.Play();
                    }
                }
                else if (Mathf.Abs(s.source.time - target) > driftTolerance)
                {
                    s.source.time = target;                  // l'horloge a sauté : on recale le son
                }
            }
            else if (s.source.isPlaying)
            {
                s.source.Stop();
            }
        }
    }
}
