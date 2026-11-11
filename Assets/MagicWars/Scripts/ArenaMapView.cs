using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Parte estática y editable de una arena: suelo, muros, coberturas, decoración e iluminación. Está guardada como prefab en
    /// <c>Resources/Arenas</c> y la escena <c>MagicArena</c> lleva una instancia del Patio, de modo que el mapa se ve y se edita en Unity
    /// sin pulsar Play. Al jugar se reutiliza la instancia de la escena (o se crea una del prefab si hace falta otra arena); durante la
    /// partida solo se generan magos, hechizos y efectos. Las reglas (obstáculos, puntos de inicio, navegación) siguen en
    /// <see cref="ArenaMaps"/>: mover una cobertura cambia su colisión, pero no los datos de los bots.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArenaMapView : MonoBehaviour
    {
        public ArenaMapId Id;
        [Tooltip("Luz ambiente de esta arena (se aplica al empezar la partida).")]
        public Color Ambient = new Color(.53f, .58f, .68f);
        /// <summary>Verdadero si la creó el juego a partir del prefab (se destruye con la partida); falso si es la de la escena.</summary>
        [System.NonSerialized] public bool Spawned;

        /// <summary>Nombre del prefab de cada arena dentro de Resources/Arenas.</summary>
        public static string PrefabName(ArenaMapId id) => id == ArenaMapId.Claustro ? "Claustro de las Fuentes" : "Patio de las Brasas";
    }
}
