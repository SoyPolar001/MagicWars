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
}
