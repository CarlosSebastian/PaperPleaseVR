using System;
using System.IO;
using UnityEngine;

public static class StatsManager
{
    private static string LogFilePath => Path.Combine(Application.persistentDataPath, "puntuaciones_log.txt");
    private static string SummaryFilePath => Path.Combine(Application.persistentDataPath, "resumen_partidas.txt");

    private static int _matchId = 0;
    private static int _correctCount = 0;
    private static int _incorrectCount = 0;
    private static string _startDateStr = "";
    private static bool _sessionActive = false;

    public static bool IsSessionActive => _sessionActive;

    /// <summary>
    /// Inicia una nueva sesión de juego, incrementando el ID de partida y limpiando puntuaciones_log.txt.
    /// </summary>
    public static void StartNewSession()
    {
        // 1. Cargar e incrementar ID de partida
        _matchId = PlayerPrefs.GetInt("Stats_MatchId", 0) + 1;
        PlayerPrefs.SetInt("Stats_MatchId", _matchId);
        PlayerPrefs.Save();

        // 2. Reiniciar contadores
        _correctCount = 0;
        _incorrectCount = 0;
        _startDateStr = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
        _sessionActive = true;

        // 3. Limpiar y recrear puntuaciones_log.txt (modo sobrescribir: append = false)
        try
        {
            using (StreamWriter writer = new StreamWriter(LogFilePath, false))
            {
                writer.WriteLine("=========================================================================================");
                writer.WriteLine(string.Format("REGISTRO DE DETALLES - PARTIDA #{0} (Iniciada: {1})", _matchId, _startDateStr));
                writer.WriteLine("=========================================================================================");
                writer.WriteLine(string.Format("{0,-20} | {1,-25} | {2,-10} | {3,-15} | {4}", "Fecha/Hora", "NPC", "Resultado", "Tiempo Demorado", "Ticket Emitido"));
                writer.WriteLine("-----------------------------------------------------------------------------------------");
            }
            Debug.Log(string.Format("[StatsManager] Nueva partida #{0} iniciada. Archivo puntuaciones_log.txt reiniciado.", _matchId));
        }
        catch (Exception ex)
        {
            Debug.LogError("[StatsManager] Error al reiniciar puntuaciones_log.txt: " + ex.Message);
        }
    }

    /// <summary>
    /// Guarda el registro individual de la decisión de un NPC en puntuaciones_log.txt y actualiza los contadores.
    /// </summary>
    public static void LogRecord(string npcName, bool isCorrect, float timeTaken, int ticketNumber, string reason)
    {
        if (!_sessionActive)
        {
            // Si por alguna razón no se llamó a StartNewSession primero (ej. testeo rápido en editor), la iniciamos ahora
            StartNewSession();
        }

        if (isCorrect) _correctCount++;
        else _incorrectCount++;

        try
        {
            using (StreamWriter writer = new StreamWriter(LogFilePath, true))
            {
                string timestamp = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
                string resultStr = isCorrect ? "BIEN" : "MAL";
                string timeStr = string.Format("{0:F2}s", timeTaken);
                
                string ticketStr = "Ninguno";
                if (ticketNumber > 0)
                {
                    ticketStr = string.Format("Ticket #{0} ({1})", ticketNumber, reason);
                }

                writer.WriteLine(string.Format("{0,-20} | {1,-25} | {2,-10} | {3,-15} | {4}", timestamp, npcName, resultStr, timeStr, ticketStr));
            }

            string consoleMessage = string.Format("[StatsManager] Registro guardado: NPC={0}, Resultado={1}, Tiempo={2:F2}s", npcName, isCorrect ? "BIEN" : "MAL", timeTaken);
            if (ticketNumber > 0)
            {
                consoleMessage += string.Format(", Ticket #{0}: {1}", ticketNumber, reason);
            }
            Debug.Log(consoleMessage);
        }
        catch (Exception ex)
        {
            Debug.LogError("[StatsManager] Error al escribir en el registro de puntuaciones: " + ex.Message);
        }
    }

    /// <summary>
    /// Finaliza la sesión actual y guarda un resumen final en resumen_partidas.txt.
    /// </summary>
    public static void EndSession(string finalStatus, string maxDayReached = "1")
    {
        if (!_sessionActive) return; // Evitar guardado duplicado
        _sessionActive = false;

        try
        {
            bool fileExists = File.Exists(SummaryFilePath);

            using (StreamWriter writer = new StreamWriter(SummaryFilePath, true))
            {
                if (!fileExists)
                {
                    writer.WriteLine("=========================================================================================");
                    writer.WriteLine("RESUMEN GENERAL DE PARTIDAS - PROYECTO IHC");
                    writer.WriteLine("=========================================================================================");
                    writer.WriteLine(string.Format("{0,-10} | {1,-20} | {2,-15} | {3,-20} | {4,-18} | {5}", "Partida", "Fecha de Inicio", "Día Máx.", "Decisiones Correctas", "Decisiones Incorr.", "Estado Final"));
                    writer.WriteLine("-----------------------------------------------------------------------------------------");
                }

                writer.WriteLine(string.Format("{0,-10} | {1,-20} | {2,-15} | {3,-20} | {4,-18} | {5}", 
                    "#" + _matchId, 
                    _startDateStr, 
                    "Día " + maxDayReached, 
                    _correctCount, 
                    _incorrectCount, 
                    finalStatus));
            }
            Debug.Log(string.Format("[StatsManager] Resumen de partida #{0} guardado en resumen_partidas.txt.", _matchId));
        }
        catch (Exception ex)
        {
            Debug.LogError("[StatsManager] Error al guardar resumen de partida: " + ex.Message);
        }
    }
}
