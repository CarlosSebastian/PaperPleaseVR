using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// DayLimitClock — Reloj analógico con límite de día para Unity VR (Meta/Oculus)
///
/// SETUP:
///   1. Arrastra este script al GameObject raíz del Clock Free asset.
///   2. Asigna los Transforms de las manecillas en el Inspector.
///   3. Configura la hora límite (deadlineHour / deadlineMinute).
///   4. Opcionalmente asigna un AudioSource con tu sonido de alarma.
///   5. Llama StartClock() (desde GameStarter) para arrancar el reloj.
/// </summary>
public class DayLimitClock : MonoBehaviour
{
    [Header("Manecillas del reloj")]
    public Transform hourHand;
    public Transform minuteHand;
    public Transform secondHand;

    [Header("Tiempo de juego")]
    [Range(0, 23)] public int startHour = 8;
    [Range(0, 59)] public int startMinute = 0;
    // ───────────────────────────────────────────────────────────────
    // timeScale: cuántos segundos de juego pasan por segundo real.
    // VALORES DE REFERENCIA (jornada 8:00 → 15:00 = 25200 s de juego):
    //    100   -> 4 min 12 seg  (JUEGO REAL, valor actual)
    //    5040  -> 5 segundos    (PRUEBA: ver alarma/fundido rápido)
    //    840   -> 30 segundos   (PRUEBA media)
    //    12    -> 35 minutos    (jornada larga original)
    // ───────────────────────────────────────────────────────────────
    [Min(0.1f)] public float timeScale = 12f;

    [Header("Límite de día")]
    [Range(0, 23)] public int deadlineHour = 15;
    [Range(0, 59)] public int deadlineMinute = 0;
    [Min(1)] public int warningMinutesBefore = 10;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip warningSound;
    public AudioClip alarmSound;
    public bool loopAlarm = true;

    [Header("Efectos visuales (opcional)")]
    public Renderer clockRenderer;
    public Color normalColor = Color.white;
    public Color warningColor = new Color(1f, 0.6f, 0f);
    public Color alarmColor = Color.red;
    public float pulsarSpeed = 2f;

    [Header("Eventos")]
    public UnityEvent onWarning;
    public UnityEvent onDeadlineReached;

    // Estado interno
    private float _currentGameSeconds;
    private float _deadlineSeconds;
    private float _warningSeconds;
    private bool _isRunning = false;

    private enum ClockState { Normal, Warning, Alarm }
    private ClockState _state = ClockState.Normal;

    private bool _warningSoundPlayed = false;
    private bool _alarmSoundPlayed   = false;

    private static readonly int _colorPropID = Shader.PropertyToID("_Color");
    private MaterialPropertyBlock _mpb;

    public int CurrentHour   => Mathf.FloorToInt(_currentGameSeconds / 3600f) % 24;
    public int CurrentMinute => Mathf.FloorToInt((_currentGameSeconds % 3600f) / 60f);
    public int CurrentSecond => Mathf.FloorToInt(_currentGameSeconds % 60f);
    public bool IsDeadlineReached => _state == ClockState.Alarm;
    public bool IsRunning => _isRunning;

    private void OnValidate()
    {
        if (!Application.isPlaying)
        {
            _currentGameSeconds = startHour * 3600f + startMinute * 60f;
            RotateHands();
        }
    }

    private void Awake()
    {
        _mpb = new MaterialPropertyBlock();
        _currentGameSeconds = startHour * 3600f + startMinute * 60f;
        _deadlineSeconds = deadlineHour * 3600f + deadlineMinute * 60f;
        _warningSeconds = _deadlineSeconds - warningMinutesBefore * 60f;
        if (_deadlineSeconds <= _currentGameSeconds)
            Debug.LogWarning("[DayLimitClock] La hora límite es igual o anterior a la hora de inicio.");
        RotateHands();
    }

    private void Update()
    {
        if (!_isRunning) return;

        if (_state == ClockState.Alarm && !loopAlarm) return;

        _currentGameSeconds += Time.deltaTime * timeScale;
        RotateHands();
        UpdateState();
        UpdateVisuals();
    }

    private void RotateHands()
    {
        float startSeconds = startHour * 3600f + startMinute * 60f;
        float elapsedRealSeconds = (_currentGameSeconds - startSeconds) / timeScale;
        float minuteAngle = (startMinute * 6f) + (elapsedRealSeconds * 6f);
        float hourAngle = (startHour * 30f) + (elapsedRealSeconds * 0.1f);
        float secondAngle = elapsedRealSeconds * 360f;
        if (hourHand   != null) hourHand.localRotation   = Quaternion.Euler(0f, 0f, hourAngle);
        if (minuteHand != null) minuteHand.localRotation = Quaternion.Euler(0f, 0f, minuteAngle);
        if (secondHand != null) secondHand.localRotation = Quaternion.Euler(0f, 0f, secondAngle);
    }

    private void UpdateState()
    {
        if (_state == ClockState.Alarm) return;
        bool deadlineReached = _currentGameSeconds >= _deadlineSeconds;
        bool inWarningZone   = _currentGameSeconds >= _warningSeconds;
        if (deadlineReached)
        {
            _state = ClockState.Alarm;
            TriggerAlarm();
        }
        else if (inWarningZone && _state == ClockState.Normal)
        {
            _state = ClockState.Warning;
            TriggerWarning();
        }
    }

    private void TriggerWarning()
    {
        if (!_warningSoundPlayed && audioSource != null && warningSound != null)
        {
            audioSource.PlayOneShot(warningSound);
            _warningSoundPlayed = true;
        }
        onWarning?.Invoke();
        Debug.Log($"[DayLimitClock] Advertencia: faltan {warningMinutesBefore} minutos para el límite.");
    }

    private void TriggerAlarm()
    {
        if (!_alarmSoundPlayed && audioSource != null && alarmSound != null)
        {
            if (loopAlarm)
            {
                audioSource.clip = alarmSound;
                audioSource.loop = true;
                audioSource.Play();
            }
            else audioSource.PlayOneShot(alarmSound);
            _alarmSoundPlayed = true;
        }
        onDeadlineReached?.Invoke();
        Debug.Log($"[DayLimitClock] Límite de día alcanzado! {deadlineHour:D2}:{deadlineMinute:D2}");
    }

    private void UpdateVisuals()
    {
        if (clockRenderer == null) return;
        Color targetColor = _state switch
        {
            ClockState.Warning => warningColor,
            ClockState.Alarm   => Color.Lerp(alarmColor, normalColor, Mathf.PingPong(Time.time * pulsarSpeed, 1f)),
            _                  => normalColor,
        };
        clockRenderer.GetPropertyBlock(_mpb);
        _mpb.SetColor(_colorPropID, targetColor);
        clockRenderer.SetPropertyBlock(_mpb);
    }

    /// <summary>Arranca el reloj. Llamar una sola vez desde GameStarter al presionar StartButton.</summary>
    public void StartClock()
    {
        if (_isRunning) return;
        _isRunning = true;
        Debug.Log("[DayLimitClock] Reloj iniciado.");
    }

    public void StopAlarm()
    {
        if (audioSource != null && audioSource.isPlaying)
            audioSource.Stop();
    }

    public void ResetClock()
    {
        StopAlarm();
        _currentGameSeconds = startHour * 3600f + startMinute * 60f;
        _state = ClockState.Normal;
        _isRunning = false;
        _warningSoundPlayed = false;
        _alarmSoundPlayed   = false;

        // Repintar la caratula a color normal de inmediato.
        // (Update() no corre con _isRunning=false, asi que el color rojo
        //  quedaria congelado si no lo forzamos aqui.)
        if (clockRenderer != null)
        {
            clockRenderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(_colorPropID, normalColor);
            clockRenderer.SetPropertyBlock(_mpb);
        }
        RotateHands();
    }

    public void SetTime(int hour, int minute, int second = 0)
    {
        _currentGameSeconds = hour * 3600f + minute * 60f + second;
    }

    public float GetSecondsUntilDeadline()
    {
        return _deadlineSeconds - _currentGameSeconds;
    }

    // ─────────────────────────────────────────────────────────────
    //  ATAJOS DE TESTEO (clic derecho en el componente → menú)
    //  No afectan el juego real; solo facilitan probar la transición.
    // ─────────────────────────────────────────────────────────────

    /// <summary>Salta a 5 segundos de juego antes del deadline y arranca el reloj.
    /// Sirve para ver la alarma + fundido sin esperar la jornada completa.</summary>
    [ContextMenu("TEST: Saltar al deadline (5s antes)")]
    public void TEST_JumpToDeadline()
    {
        int targetTotal = deadlineHour * 3600 + deadlineMinute * 60 - 5;
        if (targetTotal < 0) targetTotal = 0;
        int h = (targetTotal / 3600) % 24;
        int m = (targetTotal % 3600) / 60;
        int s = targetTotal % 60;
        SetTime(h, m, s);
        StartClock();
        Debug.Log($"[DayLimitClock] TEST: saltando a {h:00}:{m:00}:{s:00} — el deadline llegará en ~5s de juego.");
    }

    /// <summary>Dispara el deadline AHORA mismo, instantáneo.</summary>
    [ContextMenu("TEST: Forzar deadline ya")]
    public void TEST_ForceDeadlineNow()
    {
        SetTime(deadlineHour, deadlineMinute, 0);
        if (!_isRunning) StartClock();
        Debug.Log("[DayLimitClock] TEST: deadline forzado al instante.");
    }

#if UNITY_EDITOR
    private void OnGUI()
    {
        if (!Application.isPlaying) return;
        GUILayout.BeginArea(new Rect(10, 10, 280, 140));
        GUI.backgroundColor = _state == ClockState.Alarm ? Color.red :
                              _state == ClockState.Warning ? new Color(1f, 0.6f, 0f) : Color.black;
        GUILayout.BeginVertical("box");
        GUILayout.Label($"Hora de juego: {CurrentHour:D2}:{CurrentMinute:D2}:{CurrentSecond:D2}");
        GUILayout.Label($"Limite: {deadlineHour:D2}:{deadlineMinute:D2}");
        GUILayout.Label(_isRunning ? "Corriendo" : "Esperando StartButton...");
        float remaining = GetSecondsUntilDeadline();
        if (remaining > 0)
            GUILayout.Label($"Faltan: {Mathf.FloorToInt(remaining/60f)}m {Mathf.FloorToInt(remaining%60f)}s");
        else
            GUILayout.Label("LIMITE ALCANZADO!");
        GUILayout.Label($"Estado: {_state}  |  TimeScale: x{timeScale}");
        GUILayout.EndVertical();
        GUILayout.EndArea();
    }
#endif
}
