using UnityEngine;
using UnityEngine.InputSystem;

// Mode démonstration (nouveau Input System de Unity).
//   N = aller à l'événement suivant
//   B = revenir à l'événement précédent
//   R = revenir à l'heure réelle
// Le script lit la liste des événements du TimedSoundScheduler : rien à configurer
// touche par touche. Il saute quelques secondes AVANT le début de l'événement.
public class DemoControls : MonoBehaviour
{
    public TimedSoundScheduler scheduler;

    [Tooltip("Secondes avant le début de l'événement où l'on arrive")]
    public float leadSeconds = 3f;

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || scheduler == null || RealTimeClock.Instance == null) return;

        if (kb.nKey.wasPressedThisFrame) JumpRelative(+1);
        if (kb.bKey.wasPressedThisFrame) JumpRelative(-1);

        if (kb.rKey.wasPressedThisFrame)
        {
            RealTimeClock.Instance.ReturnToRealTime();
            Debug.Log("Démo : retour à l'heure réelle");
        }
    }

    void JumpRelative(int direction)
    {
        if (scheduler.sounds == null || scheduler.sounds.Length == 0) return;

        // Point de référence : le début de l'événement vers lequel on est arrivé
        // (Repeat : juste avant minuit, la référence repasse à 0 au lieu de dépasser 24h)
        float reference = Mathf.Repeat(RealTimeClock.Instance.SecondsOfDay + leadSeconds, 86400f);

        float target = -1f;
        string targetName = "";
        float first = float.MaxValue, last = -1f;
        string firstName = "", lastName = "";

        foreach (var s in scheduler.sounds)
        {
            // On saute les événements dont l'objet est désactivé : ils ne joueraient rien
            if (s.source == null || !s.source.gameObject.activeInHierarchy) continue;

            float start = s.hour * 3600f + s.minute * 60f;

            if (start < first) { first = start; firstName = s.name; }
            if (start > last)  { last = start;  lastName = s.name; }

            if (direction > 0 && start > reference + 1f && (target < 0f || start < target))
            {
                target = start; targetName = s.name;
            }
            if (direction < 0 && start < reference - 1f && start > target)
            {
                target = start; targetName = s.name;
            }
        }

        if (last < 0f) return;   // aucun événement jouable

        // Aucun événement dans cette direction : on boucle (dernier <-> premier)
        if (target < 0f)
        {
            if (direction > 0) { target = first; targetName = firstName; }
            else               { target = last;  targetName = lastName; }
        }

        RealTimeClock.Instance.JumpToTime(Mathf.Repeat(target - leadSeconds, 86400f));
        Debug.Log("Démo : saut vers " + targetName);
    }
}
