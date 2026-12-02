using UnityEngine;

/// <summary>
/// Dificultad global del juego. Se guarda en PlayerPrefs para que persista
/// entre escenas.
///
/// Regla acordada:
/// - Si se entra al juego desde el PLAY del menu principal, la dificultad
///   elegida vale para el Nivel 1 y para el Nivel 2.
/// - Si se entra al Nivel 2 desde el catalogo de niveles, ahi se elige otra
///   y se queda solo para ese nivel (se sobreescribe y no toca lo jugado antes
///   del Nivel 1 porque el menu vuelve a fijarla al pulsar Play).
/// </summary>
public static class DifficultyManager
{
    public const string Key = "chal dificultad";

    public enum Level { Facil = 0, Normal = 1, Dificil = 2 }

    /// <summary>Dificultad activa ahora mismo (Normal por defecto).</summary>
    public static Level Current
    {
        get
        {
            int v = PlayerPrefs.GetInt(Key, (int)Level.Normal);
            if (v < 0 || v > 2) v = (int)Level.Normal;
            return (Level)v;
        }
        private set
        {
            PlayerPrefs.SetInt(Key, (int)value);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Fija la dificultad y la deja guardada.</summary>
    public static void Set(Level level) => Current = level;

    public static void SetFromIndex(int index)
    {
        if (index < 0) index = 0;
        if (index > 2) index = 2;
        Current = (Level)index;
    }

    public static int Index => (int)Current;

    public static string Nombre =>
        Current == Level.Facil ? "FACIL" :
        Current == Level.Dificil ? "DIFICIL" : "NORMAL";

    // ---------------------------------------------------------------
    // Efectos sobre el juego
    // ---------------------------------------------------------------

    /// <summary>
    /// Numero inicial de Elenas en el Nivel 1. Todas las dificultades
    /// empiezan con 7 y van subiendo segun se avanza.
    /// </summary>
    public static int ElenasBase()
    {
        return 7;
    }

    /// <summary>
    /// Tope de Elenas segun la dificultad: 7 / 14 / 21.
    /// El progresivo va de la base hasta aqui.
    /// </summary>
    public static int ElenasMax()
    {
        switch (Current)
        {
            case Level.Facil: return 7;
            case Level.Dificil: return 21;
            default: return 14;
        }
    }

    /// <summary>
    /// Factor de dificultad 0.8 / 1.0 / 1.3 aplicado a dano y cantidad.
    /// </summary>
    public static float Factor()
    {
        switch (Current)
        {
            case Level.Facil: return 0.8f;
            case Level.Dificil: return 1.3f;
            default: return 1f;
        }
    }

    /// <summary>Dano extra que reciben los enemigos segun dificultad.</summary>
    public static int DanoEnemigo(int baseDamage)
    {
        return Mathf.Max(1, Mathf.RoundToInt(baseDamage * Factor()));
    }
}
