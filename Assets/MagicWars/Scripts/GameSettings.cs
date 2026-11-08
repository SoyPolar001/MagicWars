using System;
using UnityEngine;

namespace MagicWars
{
    /// <summary>Dificultad del rival controlado por la computadora. Solo cambia cómo decide; no sus reglas.</summary>
    public enum AIDifficulty { Facil, Normal, Dificil }

    /// <summary>
    /// Ajustes del jugador que se cambian dentro del juego (menú de modos y pausa): volumen general,
    /// temblor de cámara y dificultad del rival. Se guardan en cuanto cambian (PlayerPrefs; en Windows,
    /// en el registro, clave <c>HKCU\Software\DefaultCompany\Magic Wars</c>) y se vuelven a cargar al abrir el juego.
    /// </summary>
    public static class GameSettings
    {
        public const float DefaultVolume = 1f, DefaultShake = 1f, Step = .1f;
        public const AIDifficulty DefaultDifficulty = AIDifficulty.Normal;
        const string DefaultProfile = "MagicWars.";

        /// <summary>Volumen general (0 a 1). Se aplica a toda la mezcla mediante <see cref="AudioListener.volume"/>.</summary>
        public static float Volume { get; private set; } = DefaultVolume;
        /// <summary>Intensidad del temblor de cámara (0 = sin temblor, 1 = original).</summary>
        public static float Shake { get; private set; } = DefaultShake;
        public static AIDifficulty Difficulty { get; private set; } = DefaultDifficulty;

        /// <summary>Prefijo de las claves guardadas. Las pruebas usan otro para no tocar tus ajustes.</summary>
        public static string Profile { get; private set; } = DefaultProfile;
        /// <summary>Veces que se han escrito en disco (para las pruebas).</summary>
        public static int Saves { get; private set; }
        public static bool LoadedFromDisk { get; private set; }
        public static event Action Changed;

        static bool loaded, hooked, unsaved;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            loaded = false;
            Profile = DefaultProfile;
            Volume = DefaultVolume;
            Shake = DefaultShake;
            Difficulty = DefaultDifficulty;
            Saves = 0;
            LoadedFromDisk = false;
            Changed = null;
            if (hooked) Application.quitting -= SaveIfPending;
            unsaved = false;
            hooked = false;
        }

        /// <summary>Carga los ajustes guardados la primera vez que hacen falta.</summary>
        public static void EnsureLoaded()
        {
            if (loaded) return;
            // -magicwars-prefs nombre: perfil aparte (lo usan las pruebas del ejecutable).
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-magicwars-prefs");
            if (i >= 0 && i + 1 < args.Length) Profile = DefaultProfile + args[i + 1] + ".";
            Load();
        }

        /// <summary>Cambia a otro perfil de guardado y lo carga (pruebas). Null vuelve al perfil normal.</summary>
        public static void UseProfile(string name)
        {
            Profile = string.IsNullOrEmpty(name) ? DefaultProfile : DefaultProfile + name + ".";
            Load();
        }

        public static void Load()
        {
            LoadedFromDisk = PlayerPrefs.HasKey(Profile + "Volumen");
            Volume = Snap(PlayerPrefs.GetFloat(Profile + "Volumen", DefaultVolume));
            Shake = Snap(PlayerPrefs.GetFloat(Profile + "TemblorCamara", DefaultShake));
            int d = PlayerPrefs.GetInt(Profile + "DificultadRival", (int)DefaultDifficulty);
            Difficulty = d < 0 || d > 2 ? DefaultDifficulty : (AIDifficulty)d;
            loaded = true;
            // Red de seguridad: al cerrar se guarda solo si algo quedó sin guardar (cada cambio ya se guarda al momento).
            if (!hooked && Application.isPlaying) { Application.quitting += SaveIfPending; hooked = true; }
            unsaved = false;
            Apply();
        }

        public static void SetVolume(float value) { EnsureLoaded(); Volume = Snap(value); Commit(); }
        public static void SetShake(float value) { EnsureLoaded(); Shake = Snap(value); Commit(); }
        public static void SetDifficulty(AIDifficulty value) { EnsureLoaded(); Difficulty = value; Commit(); }

        /// <summary>Vuelve a los valores originales y los guarda.</summary>
        public static void RestoreDefaults()
        {
            Volume = DefaultVolume;
            Shake = DefaultShake;
            Difficulty = DefaultDifficulty;
            loaded = true;
            Commit();
        }

        public static bool AreDefaults => Mathf.Approximately(Volume, DefaultVolume) && Mathf.Approximately(Shake, DefaultShake) && Difficulty == DefaultDifficulty;

        static void SaveIfPending() { if (unsaved) Save(); }

        public static void Save()
        {
            if (!loaded) return;
            PlayerPrefs.SetFloat(Profile + "Volumen", Volume);
            PlayerPrefs.SetFloat(Profile + "TemblorCamara", Shake);
            PlayerPrefs.SetInt(Profile + "DificultadRival", (int)Difficulty);
            PlayerPrefs.Save();
            Saves++;
            unsaved = false;
        }

        /// <summary>Borra lo guardado en el perfil actual (solo lo usan las pruebas, con su propio perfil).</summary>
        public static void DeleteSaved()
        {
            PlayerPrefs.DeleteKey(Profile + "Volumen");
            PlayerPrefs.DeleteKey(Profile + "TemblorCamara");
            PlayerPrefs.DeleteKey(Profile + "DificultadRival");
            PlayerPrefs.Save();
            unsaved = false;
        }

        static void Commit()
        {
            unsaved = true;
            Apply();
            Save();
            Changed?.Invoke();
        }

        static void Apply()
        {
            if (Application.isPlaying) AudioListener.volume = Volume;
        }

        /// <summary>Redondea a pasos del 10 % y limita entre 0 y 1.</summary>
        public static float Snap(float value) => Mathf.Clamp01(Mathf.Round(value / Step) * Step);

        public static string Percent(float value) => Mathf.RoundToInt(value * 100) + " %";

        public static string Name(AIDifficulty difficulty) =>
            difficulty == AIDifficulty.Facil ? "Fácil" : difficulty == AIDifficulty.Dificil ? "Difícil" : "Normal";

        public static string Describe(AIDifficulty difficulty) =>
            difficulty == AIDifficulty.Facil ? "Ataca menos, avisa durante más tiempo, apunta peor y casi no esquiva"
            : difficulty == AIDifficulty.Dificil ? "Ataca más a menudo, avisa menos, apunta mejor y esquiva más"
            : "El rival de siempre";
    }
}
