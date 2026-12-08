using System;
using UnityEngine;

// Fournit l'heure de la journée, en secondes depuis minuit.
// Mode normal : lit l'horloge de l'ordinateur.
// Mode test / démonstration : part d'une heure choisie (ou saute à une heure) et avance à vitesse normale.
[DefaultExecutionOrder(-100)]   // l'heure est mise à jour avant que les autres scripts la lisent
public class RealTimeClock : MonoBehaviour
{
    [Header("Mode test")]
    public bool useSimulatedTime = false;
    [Range(0, 23)] public int simulatedStartHour = 17;
    [Range(0, 59)] public int simulatedStartMinute = 59;
    [Range(0, 59)] public int simulatedStartSecond = 30;

    public static RealTimeClock Instance { get; private set; }

    // Secondes écoulées depuis minuit (0 à 86400)
    public float SecondsOfDay { get; private set; }

    // Déclenché quand l'horloge repasse minuit : la boucle se réinitialise
    public event Action OnMidnight;

    // Heure simulée = heure de départ + temps réel écoulé depuis ce départ.
    // (On n'additionne pas Time.deltaTime : il est plafonné quand l'application rame
    //  ou passe en arrière-plan, et l'heure simulée prendrait du retard.)
    double simulatedAnchor;      // heure simulée au moment du départ (secondes depuis minuit)
    double realAnchor;           // temps réel au moment du départ

    void Awake()
    {
        Instance = this;
        Application.runInBackground = true;   // installation 24h : ne jamais se mettre en pause
        SetSimulated(simulatedStartHour * 3600.0 + simulatedStartMinute * 60.0 + simulatedStartSecond);
        SecondsOfDay = ReadSeconds();
    }

    void Update()
    {
        float now = ReadSeconds();
        if (now < SecondsOfDay) OnMidnight?.Invoke();
        SecondsOfDay = now;
    }

    // Saute à une heure donnée (en secondes depuis minuit) et continue de là
    public void JumpToTime(float seconds)
    {
        useSimulatedTime = true;
        SetSimulated(seconds);
        SecondsOfDay = ReadSeconds();   // évite un faux "minuit" au prochain Update
    }

    void SetSimulated(double seconds)
    {
        simulatedAnchor = seconds;
        realAnchor = Time.realtimeSinceStartupAsDouble;
    }

    // Revient à l'horloge de l'ordinateur
    public void ReturnToRealTime()
    {
        useSimulatedTime = false;
        SecondsOfDay = ReadSeconds();
    }

    float ReadSeconds()
    {
        if (useSimulatedTime)
        {
            double t = simulatedAnchor + (Time.realtimeSinceStartupAsDouble - realAnchor);
            return (float)(((t % 86400.0) + 86400.0) % 86400.0);
        }
        return (float)DateTime.Now.TimeOfDay.TotalSeconds;
    }
}
