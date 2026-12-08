using System.Collections.Generic;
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
    [Tooltip("Nom de l'état d'animation. Vide = état par défaut de l'Animator")]
    public string stateName;

    public float StartSeconds => hour * 3600f + minute * 60f;
}

// Son ET animation sont pilotés par la même horloge :
//  - le son joue pendant sa "fenêtre" (de l'heure de début à la fin du clip),
//    et démarre au bon endroit si on arrive en cours d'événement ;
//  - l'animation est placée à la bonne position selon l'heure (début avant l'événement,
//    fin après).
// Plusieurs événements peuvent partager la même AudioSource / le même Animator
// (ex. la moto qui passe à 13h et à 16h) : l'événement en cours a la priorité.
// Les événements qui chevauchent minuit sont gérés.
public class TimedSoundScheduler : MonoBehaviour
{
    const float Day = 86400f;

    public TimedSound[] sounds;

    [Tooltip("Écart (en secondes) toléré entre le son et l'horloge avant de recaler le son")]
    public float driftTolerance = 0.5f;

    // Sources et animators distincts (un même objet peut servir à plusieurs événements)
    readonly List<AudioSource> sources = new List<AudioSource>();
    readonly List<Animator> animators = new List<Animator>();

    void Start()
    {
        foreach (var s in sounds)
        {
            if ((s.source != null && !s.source.gameObject.activeInHierarchy) ||
                (s.animator != null && !s.animator.gameObject.activeInHierarchy))
            {
                Debug.LogWarning("Événement '" + s.name + "' ignoré : son objet est désactivé dans la scène");
                continue;
            }

            if (s.source != null && !sources.Contains(s.source))
            {
                s.source.playOnAwake = false;
                s.source.loop = false;          // c'est le planning qui décide quand ça joue
                s.source.Stop();
                sources.Add(s.source);
            }

            if (s.animator == null) continue;
            if (!animators.Contains(s.animator))
            {
                s.animator.speed = 0f;          // l'animation n'avance plus toute seule : c'est l'horloge qui la place
                animators.Add(s.animator);
            }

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

        foreach (var src in sources) UpdateSource(src, now);
        foreach (var anim in animators) UpdateAnimator(anim, now);
    }

    // Secondes écoulées depuis le début de l'événement, en tenant compte du passage de minuit
    static float Elapsed(TimedSound s, float now) => Mathf.Repeat(now - s.StartSeconds, Day);

    static bool InWindow(TimedSound s, float now, float length) => Elapsed(s, now) < length;

    void UpdateSource(AudioSource src, float now)
    {
        if (src.clip == null) return;
        float length = src.clip.length;

        TimedSound active = null;
        foreach (var s in sounds)
            if (s.source == src && InWindow(s, now, length)) { active = s; break; }

        if (active == null)
        {
            if (src.isPlaying) src.Stop();
            return;
        }

        float elapsed = Elapsed(active, now);
        float target = Mathf.Min(elapsed, length - 0.05f);

        if (!src.isPlaying)
        {
            // On ne (re)démarre pas dans les 0,1 dernières secondes, pour éviter un bégaiement final
            if (elapsed < length - 0.1f)
            {
                Debug.Log("Démarrage de " + active.name);
                src.time = target;
                src.Play();
            }
        }
        else if (Mathf.Abs(src.time - target) > driftTolerance)
        {
            src.time = target;                  // l'horloge a sauté : on recale le son
        }
    }

    void UpdateAnimator(Animator anim, float now)
    {
        // On choisit l'événement qui commande l'animation :
        //  1. celui en cours, sinon
        //  2. le dernier terminé aujourd'hui (pose de fin), sinon
        //  3. le premier à venir (pose de départ).
        TimedSound chosen = null;
        float t = 0f;
        float bestPast = -1f;

        foreach (var s in sounds)
        {
            if (s.animator != anim) continue;
            float length = (s.source != null && s.source.clip != null) ? s.source.clip.length : 1f;

            if (InWindow(s, now, length))
            {
                chosen = s;
                t = Elapsed(s, now) / length;
                break;
            }

            float start = s.StartSeconds;
            if (start <= now && start > bestPast) { bestPast = start; chosen = s; t = 1f; }
            else if (bestPast < 0f && (chosen == null || start < chosen.StartSeconds)) { chosen = s; t = 0f; }
        }

        if (chosen == null) return;

        int hash = string.IsNullOrEmpty(chosen.stateName) ? 0 : Animator.StringToHash(chosen.stateName);
        anim.Play(hash, 0, Mathf.Clamp01(t));   // hash 0 = état par défaut
        anim.Update(0f);                        // applique la pose immédiatement
    }
}
