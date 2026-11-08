using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Habilidades propias de un elemento (disparo principal y hechizo secundario). El mago (<see cref="Wizard"/>)
    /// aplica las reglas comunes —recargas, combate activo, vida, esquiva— y le pide a su kit que lance el hechizo.
    /// Los valores salen de <see cref="ElementSettings"/>, editable en el Inspector.
    /// </summary>
    public abstract class SpellKit : MonoBehaviour
    {
        [Tooltip("Valores de los hechizos. Si se deja vacío se carga Resources/ElementSettings.")]
        public ElementSettings Settings;

        public ElementSettings Values => Settings ? Settings : (Settings = ElementSettings.Current);

        public abstract Element Element { get; }
        public abstract string PrimaryName { get; }
        public abstract string SecondaryName { get; }
        /// <summary>Descripción corta para la interfaz (selección de clase y pausa).</summary>
        public abstract string PrimaryInfo { get; }
        public abstract string SecondaryInfo { get; }
        public abstract float PrimaryCooldown { get; }
        public abstract float SecondaryCooldown { get; }
        /// <summary>Distancia máxima a la que se coloca el hechizo secundario.</summary>
        public abstract float SecondaryRange { get; }
        /// <summary>Distancia mínima a la que se coloca el hechizo secundario.</summary>
        public virtual float SecondaryMinRange => 0;
        /// <summary>Color de las tarjetas de habilidad.</summary>
        public abstract Color Accent { get; }

        /// <summary>Lanza el disparo principal desde <paramref name="origin"/> (centro del mago, a la altura del disparo).</summary>
        public abstract void CastPrimary(Wizard wizard, Vector3 origin, Vector3 direction);
        /// <summary>Lanza el hechizo secundario en <paramref name="point"/>. Devuelve falso si no se puede colocar ahí.</summary>
        public abstract bool CastSecondary(Wizard wizard, Vector3 point);

        /// <summary>Guías en el suelo para la persona que juega (área del sello, silueta del muro...).</summary>
        public virtual void BuildIndicators(Wizard wizard, Transform parent) { }
        public virtual void UpdateIndicators(Wizard wizard, bool show) { }
        public virtual void HideIndicators() { }
        /// <summary>Efecto ambiental del elemento (se llama cada fotograma mientras el mago vive).</summary>
        public virtual void Ambient(Wizard wizard, float dt) { }

        protected static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
