using System;
using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Ajustes del rival controlado por la computadora. El archivo
    /// <c>Assets/MagicWars/Resources/DuelAISettings.asset</c> se puede editar en el Inspector,
    /// incluso durante el juego, y los cambios se conservan.
    /// Estos valores solo cambian cómo decide el rival: vida, daño y recargas son las mismas reglas para ambos magos.
    /// </summary>
    [CreateAssetMenu(menuName = "Magic Wars/Ajustes del rival", fileName = "DuelAISettings")]
    public sealed class DuelAISettings : ScriptableObject
    {
        [Header("Movimiento")]
        [Tooltip("Fracción de la velocidad máxima de un mago (1 = igual de rápido que tú). Nunca supera la velocidad común.")]
        [Range(.3f, 1f)] public float Velocidad = .85f;
        [Tooltip("Distancia a la que intenta mantenerse de ti (metros).")]
        [Range(3f, 12f)] public float DistanciaPreferida = 6f;

        [Header("Ataque")]
        [Tooltip("Segundos entre ataques (de media). La recarga de la bola de fuego (0,38 s) sigue aplicándose.")]
        [Range(.4f, 4f)] public float IntervaloDeAtaque = 1.2f;
        [Tooltip("Duración del aviso antes de disparar: la línea violeta y el ascua del bastón que crece.")]
        [Range(.15f, 1f)] public float AvisoDeDisparo = .4f;
        [Tooltip("Error máximo de puntería en grados. 0 = puntería exacta hacia donde te vio.")]
        [Range(0f, 30f)] public float ErrorDePunteria = 8f;
        [Tooltip("Retraso con el que percibe tu posición y tus disparos (segundos). No adivina tus movimientos futuros.")]
        [Range(0f, .6f)] public float TiempoDeReaccion = .25f;

        [Header("Defensa y sello")]
        [Tooltip("Probabilidad de esquivar una bola de fuego que va hacia él (si tiene la esquiva lista).")]
        [Range(0f, 1f)] public float ProbabilidadDeEsquiva = .35f;
        [Tooltip("Si puede usar el sello de brasas.")]
        public bool UsarSello = true;
        [Tooltip("Probabilidad de lanzar el sello cada vez que lo tiene listo y estás a su alcance (se prueba cada 1,5 s).")]
        [Range(0f, 1f)] public float ProbabilidadDeSello = .35f;

        [Header("Dificultad (los valores de arriba son el nivel Normal)")]
        [Tooltip("Multiplicadores del nivel Fácil sobre los valores de arriba.")]
        public DifficultyScale Facil = DifficultyScale.Easy();
        [Tooltip("Multiplicadores del nivel Difícil sobre los valores de arriba.")]
        public DifficultyScale Dificil = DifficultyScale.Hard();

        /// <summary>
        /// Valores con los que juega el rival en la dificultad indicada. Normal = los de arriba tal cual.
        /// Fácil y Difícil los multiplican y los limitan a los mismos rangos del Inspector
        /// (la velocidad nunca supera la de un mago). Vida, daño y recargas no dependen de esto.
        /// </summary>
        public DuelAITuning For(AIDifficulty difficulty)
        {
            var t = new DuelAITuning
            {
                Difficulty = difficulty,
                Velocidad = Velocidad,
                DistanciaPreferida = DistanciaPreferida,
                IntervaloDeAtaque = IntervaloDeAtaque,
                AvisoDeDisparo = AvisoDeDisparo,
                ErrorDePunteria = ErrorDePunteria,
                TiempoDeReaccion = TiempoDeReaccion,
                ProbabilidadDeEsquiva = ProbabilidadDeEsquiva,
                UsarSello = UsarSello,
                ProbabilidadDeSello = ProbabilidadDeSello,
            };
            var k = difficulty == AIDifficulty.Facil ? Facil : difficulty == AIDifficulty.Dificil ? Dificil : null;
            if (k == null) return t;
            t.Velocidad = Mathf.Clamp(Velocidad * k.Velocidad, .3f, 1f);
            t.IntervaloDeAtaque = Mathf.Clamp(IntervaloDeAtaque * k.IntervaloDeAtaque, .4f, 4f);
            t.AvisoDeDisparo = Mathf.Clamp(AvisoDeDisparo * k.AvisoDeDisparo, .15f, 1f);
            t.ErrorDePunteria = Mathf.Clamp(ErrorDePunteria * k.ErrorDePunteria, 0f, 30f);
            t.TiempoDeReaccion = Mathf.Clamp(TiempoDeReaccion * k.TiempoDeReaccion, 0f, .6f);
            t.ProbabilidadDeEsquiva = Mathf.Clamp01(ProbabilidadDeEsquiva * k.ProbabilidadDeEsquiva);
            t.ProbabilidadDeSello = Mathf.Clamp01(ProbabilidadDeSello * k.ProbabilidadDeSello);
            return t;
        }

        static DuelAISettings cached;

        /// <summary>Carga el archivo de ajustes; si no existe, usa valores por defecto.</summary>
        public static DuelAISettings Load()
        {
            if (cached) return cached;
            cached = Resources.Load<DuelAISettings>("DuelAISettings");
            if (!cached) { cached = CreateInstance<DuelAISettings>(); cached.name = "Ajustes del rival (por defecto)"; }
            return cached;
        }
    }

    /// <summary>Multiplicadores de una dificultad sobre los valores del nivel Normal (1 = sin cambio).</summary>
    [Serializable]
    public sealed class DifficultyScale
    {
        [Tooltip("Velocidad de movimiento (se limita a la de un mago).")] public float Velocidad = 1;
        [Tooltip("Tiempo entre ataques: más de 1 = ataca menos.")] public float IntervaloDeAtaque = 1;
        [Tooltip("Duración del aviso antes de disparar: más de 1 = avisa durante más tiempo.")] public float AvisoDeDisparo = 1;
        [Tooltip("Error de puntería: más de 1 = falla más.")] public float ErrorDePunteria = 1;
        [Tooltip("Retraso al percibirte: más de 1 = reacciona más tarde.")] public float TiempoDeReaccion = 1;
        [Tooltip("Probabilidad de esquivar.")] public float ProbabilidadDeEsquiva = 1;
        [Tooltip("Probabilidad de lanzar el sello.")] public float ProbabilidadDeSello = 1;

        public static DifficultyScale Easy() => new DifficultyScale
        {
            Velocidad = .85f, IntervaloDeAtaque = 1.6f, AvisoDeDisparo = 1.5f, ErrorDePunteria = 2f,
            TiempoDeReaccion = 1.6f, ProbabilidadDeEsquiva = .4f, ProbabilidadDeSello = .5f,
        };

        public static DifficultyScale Hard() => new DifficultyScale
        {
            Velocidad = 1.12f, IntervaloDeAtaque = .7f, AvisoDeDisparo = .75f, ErrorDePunteria = .5f,
            TiempoDeReaccion = .6f, ProbabilidadDeEsquiva = 1.8f, ProbabilidadDeSello = 1.5f,
        };
    }

    /// <summary>Valores efectivos con los que decide el rival en una dificultad concreta.</summary>
    public struct DuelAITuning
    {
        public AIDifficulty Difficulty;
        public float Velocidad, DistanciaPreferida, IntervaloDeAtaque, AvisoDeDisparo, ErrorDePunteria, TiempoDeReaccion, ProbabilidadDeEsquiva, ProbabilidadDeSello;
        public bool UsarSello;
    }
}
