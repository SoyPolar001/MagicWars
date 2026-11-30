using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Habilidades de una clase: cinco hechizos propios, de los que el jugador equipa tres (botones principal, secundario y tercero).
    /// El mago (<see cref="Wizard"/>) aplica las reglas comunes —recargas, combate activo, vida, esquiva— y le pide a su kit que lance
    /// el hechizo del botón pulsado. Los valores salen de <see cref="ElementSettings"/>, editable en el Inspector.
    /// </summary>
    public abstract class SpellKit : MonoBehaviour
    {
        [Tooltip("Valores de los hechizos. Si se deja vacío se carga Resources/ElementSettings.")]
        public ElementSettings Settings;
        [Tooltip("Trío equipado: índices de los hechizos de la clase en el orden de los botones (principal, secundario, tercero). Vacío = el recomendado.")]
        public int[] Trio;

        public ElementSettings Values => Settings ? Settings : (Settings = ElementSettings.Current);

        public abstract Element Element { get; }
        /// <summary>Color de las tarjetas de habilidad.</summary>
        public abstract Color Accent { get; }

        /// <summary>Compatibilidad con la versión de dos hechizos: una pareja antigua se convierte en trío (los dos en su orden + uno libre).</summary>
        public int Pair { set => Trio = value < 0 ? null : SpellBook.FromPair(Element, value); }

        /// <summary>Trío válido en uso (el recomendado si no se ha elegido otro).</summary>
        public int[] Loadout => SpellBook.Normalize(Element, Trio);
        /// <summary>Hechizo del botón principal (0), secundario (1) o tercero (2).</summary>
        public SpellId SlotSpell(int slot) => SpellBook.SlotSpell(Element, Trio, slot);
        public SpellInfo SlotInfo(int slot) => SpellBook.Get(SlotSpell(slot));
        public bool Equipped(SpellId id) => SlotOf(id) >= 0;
        /// <summary>Botón que lleva el hechizo (0, 1 o 2), o -1 si no está equipado.</summary>
        public int SlotOf(SpellId id)
        {
            for (int s = 0; s < SpellBook.Slots; s++) if (SlotSpell(s) == id) return s;
            return -1;
        }

        public string PrimaryName => SlotInfo(0).Name;
        public string SecondaryName => SlotInfo(1).Name;
        public string TertiaryName => SlotInfo(2).Name;
        /// <summary>Descripción corta para la interfaz (selección de clase y pausa).</summary>
        public string PrimaryInfo => SlotInfo(0).Info();
        public string SecondaryInfo => SlotInfo(1).Info();
        public string TertiaryInfo => SlotInfo(2).Info();
        public float PrimaryCooldown => SlotInfo(0).Cooldown();
        public float SecondaryCooldown => SlotInfo(1).Cooldown();
        public float TertiaryCooldown => SlotInfo(2).Cooldown();
        public float SlotCooldown(int slot) => SlotInfo(slot).Cooldown();

        /// <summary>Hechizo equipado que se lanza al suelo (el de más alcance si hay varios); nulo si ninguno.</summary>
        public SpellInfo GroundSpell
        {
            get
            {
                SpellInfo best = null;
                for (int s = 0; s < SpellBook.Slots; s++)
                {
                    var info = SlotInfo(s);
                    if (info.Aim == SpellAim.Ground && (best == null || info.Range() > best.Range())) best = info;
                }
                return best;
            }
        }
        /// <summary>
        /// Alcance del punto del suelo (el mago limita su puntero a él): el mayor de los hechizos de suelo equipados; cada uno limita
        /// el suyo al lanzarse. Sin hechizos de suelo, 6 m (solo para la guía).
        /// </summary>
        public float SecondaryRange => GroundSpell != null ? GroundSpell.Range() : 6;
        /// <summary>Distancia mínima del hechizo de suelo de más alcance (el muro de hielo tiene una).</summary>
        public float SecondaryMinRange => GroundSpell != null ? GroundSpell.MinRange() : 0;

        /// <summary>Recarga pendiente del botón en el que va el hechizo (o 0 si no está equipado).</summary>
        public static float WaitFor(Wizard wizard, SpellId id)
        {
            int slot = wizard.Kit ? wizard.Kit.SlotOf(id) : -1;
            return slot >= 0 ? wizard.SlotWait(slot) : 0;
        }

        /// <summary>Lanza el hechizo de un botón. Devuelve falso si no se pudo (por ejemplo, un charco sobre la fuente): no gasta la recarga.</summary>
        public bool CastSlot(int slot, Wizard wizard, Vector3 origin, Vector3 direction, Vector3 point)
        {
            var info = SlotInfo(slot);
            if (info.Aim == SpellAim.Ground) point = ClampPoint(wizard, point, info);
            bool cast = NewSpells.Handles(info.Id) ? NewSpells.Cast(info.Id, wizard, origin, direction, point) : Cast(info.Id, wizard, origin, direction, point);
            if (cast) SpellPresentation.Cast(wizard, info, origin, direction);
            return cast;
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
            NewSpells.Handles(id) ? NewSpells.Cast(id, wizard, wizard.transform.position + Vector3.up * ArenaWorld.ShotHeight, wizard.AimDirection, point)
                : Cast(id, wizard, wizard.transform.position + Vector3.up * ArenaWorld.ShotHeight, wizard.AimDirection, point);

        MeshRenderer[] guideRings;
        LineRenderer[] guideLines;

        /// <summary>
        /// Guías de los hechizos de la ampliación para quien juega: un anillo con el área en el punto (hechizos al suelo y alrededor de ti)
        /// y una línea con el alcance (en línea). Se ven grises mientras el botón recarga.
        /// </summary>
        public void UpdateGuides(Wizard wizard, bool show)
        {
            if (guideRings == null)
            {
                guideRings = new MeshRenderer[SpellBook.Slots];
                guideLines = new LineRenderer[SpellBook.Slots];
                for (int s = 0; s < SpellBook.Slots; s++)
                {
                    guideRings[s] = Fx.Flat("Guía del hechizo " + (s + 1), Fx.DashedRing, wizard.transform.position, 1, wizard.Look.Light, transform);
                    var o = new GameObject("Alcance del hechizo " + (s + 1));
                    o.transform.SetParent(transform, false);
                    var l = o.AddComponent<LineRenderer>();
                    l.sharedMaterial = Fx.Solid;
                    l.positionCount = 2;
                    l.widthMultiplier = .05f;
                    l.useWorldSpace = true;
                    l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    guideLines[s] = l;
                }
            }
            for (int s = 0; s < SpellBook.Slots; s++)
            {
                var info = SlotInfo(s);
                bool extended = NewSpells.Handles(info.Id);
                float area = extended ? info.Area() : 0, line = extended ? info.Line() : 0;
                bool ready = wizard.SlotWait(s) <= 0;
                Color color = ready ? WithAlpha(wizard.Look.Light, .55f) : new Color(.7f, .72f, .78f, .2f);
                var ring = guideRings[s];
                ring.enabled = show && area > 0;
                if (ring.enabled)
                {
                    Vector3 p = info.Aim == SpellAim.Ground ? WaterPuddle.ClampToArena(ClampPoint(wizard, wizard.TargetPoint, info)) : new Vector3(wizard.transform.position.x, 0, wizard.transform.position.z);
                    ring.transform.position = p + Vector3.up * (.03f + s * .002f);
                    ring.transform.localScale = new Vector3(area, 1, area);
                    ring.transform.rotation = Quaternion.Euler(0, Time.time * 40, 0);
                    Fx.SetColor(ring, color);
                }
                var guide = guideLines[s];
                guide.enabled = show && line > 0;
                if (guide.enabled)
                {
                    Vector3 a = wizard.transform.position + Vector3.up * .07f;
                    guide.SetPosition(0, a + wizard.AimDirection * .5f);
                    guide.SetPosition(1, a + wizard.AimDirection * line);
                    guide.startColor = color;
                    guide.endColor = new Color(color.r, color.g, color.b, color.a * .3f);
                }
            }
        }

        public void HideGuides()
        {
            if (guideRings == null) return;
            foreach (var r in guideRings) if (r) r.enabled = false;
            foreach (var l in guideLines) if (l) l.enabled = false;
        }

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
