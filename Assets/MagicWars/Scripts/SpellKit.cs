using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Habilidades de una clase: tres hechizos propios, de los que el jugador equipa dos (botón principal y secundario).
    /// El mago (<see cref="Wizard"/>) aplica las reglas comunes —recargas, combate activo, vida, esquiva— y le pide a su kit que lance
    /// el hechizo del botón pulsado. Los valores salen de <see cref="ElementSettings"/>, editable en el Inspector.
    /// </summary>
    public abstract class SpellKit : MonoBehaviour
    {
        [Tooltip("Valores de los hechizos. Si se deja vacío se carga Resources/ElementSettings.")]
        public ElementSettings Settings;
        [Tooltip("Pareja equipada (0 a 5, ver SpellBook.Pairs); -1 = la predeterminada de la clase.")]
        public int Pair = -1;

        public ElementSettings Values => Settings ? Settings : (Settings = ElementSettings.Current);

        public abstract Element Element { get; }
        /// <summary>Color de las tarjetas de habilidad.</summary>
        public abstract Color Accent { get; }

        public int PairIndex => Pair < 0 || Pair >= SpellBook.Pairs.Length ? SpellBook.DefaultPair(Element) : Pair;
        /// <summary>Hechizo del botón principal (0) o secundario (1).</summary>
        public SpellId SlotSpell(int slot) => SpellBook.SlotSpell(Element, PairIndex, slot);
        public SpellInfo SlotInfo(int slot) => SpellBook.Get(SlotSpell(slot));
        public bool Equipped(SpellId id) => SlotSpell(0) == id || SlotSpell(1) == id;
        /// <summary>Botón que lleva el hechizo (0 o 1), o -1 si no está equipado.</summary>
        public int SlotOf(SpellId id) => SlotSpell(0) == id ? 0 : SlotSpell(1) == id ? 1 : -1;

        public string PrimaryName => SlotInfo(0).Name;
        public string SecondaryName => SlotInfo(1).Name;
        /// <summary>Descripción corta para la interfaz (selección de clase y pausa).</summary>
        public string PrimaryInfo => SlotInfo(0).Info();
        public string SecondaryInfo => SlotInfo(1).Info();
        public float PrimaryCooldown => SlotInfo(0).Cooldown();
        public float SecondaryCooldown => SlotInfo(1).Cooldown();

        /// <summary>Hechizo equipado que se lanza al suelo (el del secundario si los dos lo son); nulo si ninguno.</summary>
        public SpellInfo GroundSpell => SlotInfo(1).Aim == SpellAim.Ground ? SlotInfo(1) : SlotInfo(0).Aim == SpellAim.Ground ? SlotInfo(0) : null;
        /// <summary>
        /// Alcance del punto del suelo (el mago limita su puntero a él). Si los dos hechizos equipados van al suelo se usa el mayor
        /// y cada uno limita el suyo al lanzarse. Sin hechizos de suelo, 6 m (solo para la guía).
        /// </summary>
        public float SecondaryRange
        {
            get
            {
                float r = 0;
                for (int s = 0; s < 2; s++) if (SlotInfo(s).Aim == SpellAim.Ground) r = Mathf.Max(r, SlotInfo(s).Range());
                return r > 0 ? r : 6;
            }
        }
        /// <summary>Distancia mínima a la que se coloca el hechizo de suelo (solo el muro de hielo la tiene).</summary>
        public float SecondaryMinRange => GroundSpell != null ? GroundSpell.MinRange() : 0;

        /// <summary>Recarga pendiente del botón en el que va el hechizo (o 0 si no está equipado).</summary>
        public static float WaitFor(Wizard wizard, SpellId id)
        {
            int slot = wizard.Kit ? wizard.Kit.SlotOf(id) : -1;
            return slot == 0 ? wizard.PrimaryWait : slot == 1 ? wizard.SecondaryWait : 0;
        }

        /// <summary>Lanza el hechizo de un botón. Devuelve falso si no se pudo (por ejemplo, un charco sobre la fuente): no gasta la recarga.</summary>
        public bool CastSlot(int slot, Wizard wizard, Vector3 origin, Vector3 direction, Vector3 point)
        {
            var info = SlotInfo(slot);
            if (info.Aim == SpellAim.Ground) point = ClampPoint(wizard, point, info);
            return Cast(info.Id, wizard, origin, direction, point);
        }

        /// <summary>Compatibilidad: botón principal en la dirección indicada.</summary>
        public void CastPrimary(Wizard wizard, Vector3 origin, Vector3 direction) => CastSlot(0, wizard, origin, direction, wizard.TargetPoint);
        /// <summary>Compatibilidad: botón secundario en el punto indicado.</summary>
        public bool CastSecondary(Wizard wizard, Vector3 point) =>
            CastSlot(1, wizard, wizard.transform.position + Vector3.up * ArenaWorld.ShotHeight, wizard.AimDirection, point);

        /// <summary>Limita un punto del suelo al alcance (y la distancia mínima) de ese hechizo.</summary>
        protected static Vector3 ClampPoint(Wizard wizard, Vector3 point, SpellInfo info)
        {
            Vector3 from = new Vector3(wizard.transform.position.x, 0, wizard.transform.position.z);
            Vector3 d = new Vector3(point.x, 0, point.z) - from;
            float range = info.Range(), min = info.MinRange();
            if (range <= 0) return new Vector3(point.x, 0, point.z);
            float len = Mathf.Clamp(d.magnitude, min, range);
            Vector3 dir = d.sqrMagnitude > .0001f ? d.normalized : wizard.AimDirection;
            return from + dir * len;
        }

        /// <summary>Situaciones preparadas de las pruebas: lanza cualquier hechizo de la clase (aunque no esté equipado) sin gastar recargas.</summary>
        public bool CastForTest(SpellId id, Wizard wizard, Vector3 point) =>
            Cast(id, wizard, wizard.transform.position + Vector3.up * ArenaWorld.ShotHeight, wizard.AimDirection, point);

        /// <summary>Lanza un hechizo concreto de la clase.</summary>
        protected abstract bool Cast(SpellId id, Wizard wizard, Vector3 origin, Vector3 direction, Vector3 point);

        /// <summary>Guías en el suelo para la persona que juega (área del sello, silueta del muro...).</summary>
        public virtual void BuildIndicators(Wizard wizard, Transform parent) { }
        public virtual void UpdateIndicators(Wizard wizard, bool show) { }
        public virtual void HideIndicators() { }
        /// <summary>Efecto ambiental del elemento (se llama cada fotograma mientras el mago vive).</summary>
        public virtual void Ambient(Wizard wizard, float dt) { }

        protected static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
