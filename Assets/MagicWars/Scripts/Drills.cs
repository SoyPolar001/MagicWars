using System;
using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>Qué se está jugando en la arena de entrenamiento: entrenamiento libre, una prueba del Grimorio o un desafío de la Academia.</summary>
    public enum DrillMode { None, Grimoire, Academy }

    /// <summary>Situaciones reutilizables del Grimorio: cada hechizo se prueba en la que mejor muestra su efecto.</summary>
    public enum DrillSituation { Attack, Defense, Support, Ground, Duel }

    /// <summary>
    /// Ficha de enseñanza de cada hechizo: en qué situación se prueba y cómo puede responder un rival.
    /// Los números salen de <see cref="ElementSettings"/> (si cambia el balance, la ficha cambia con él).
    /// </summary>
    public static class SpellGuide
    {
        static FireValues F => ElementSettings.Fire;
        static IceValues I => ElementSettings.Ice;
        static WaterValues A => ElementSettings.Water;
        static WindValues V => ElementSettings.Wind;
        static LightningValues R => ElementSettings.Lightning;
        static EarthValues T => ElementSettings.Earth;
        static NatureValues N => ElementSettings.Nature;
        static ShadowValues O => ElementSettings.Shadow;

        static string S(float v) => v.ToString("0.0#");

        public static DrillSituation Situation(SpellId id)
        {
            switch (id)
            {
                // Hechizos sustituidos (ya no se equipan): sus situaciones de antes.
                case SpellId.IceWall: case SpellId.FrostArmor: case SpellId.FrostMirror: case SpellId.GaleStep: case SpellId.Whirlwind:
                case SpellId.RockPillar: case SpellId.StoneCarapace:
                    return DrillSituation.Defense;
                case SpellId.GuardBubble: case SpellId.LifeFlower:
                    return DrillSituation.Support;
                case SpellId.Decoy: case SpellId.ShadowVeil:
                    return DrillSituation.Duel;
                // Zonas, trampas y pulsos: muñecos que caminan.
                case SpellId.EmberSeal: case SpellId.EmberTrail: case SpellId.FlameNova: case SpellId.FrostPrison: case SpellId.Puddle: case SpellId.Undertow:
                case SpellId.HurricaneEye: case SpellId.StormBeacon: case SpellId.ConductorArc: case SpellId.SeismicFault: case SpellId.Rockfall:
                case SpellId.Roots: case SpellId.SeedPod: case SpellId.Bramble: case SpellId.DarkEcho:
                case SpellId.IceFangs: case SpellId.Geyser: case SpellId.WanderingTornado: case SpellId.BasaltStake: case SpellId.CarnivorousFlower:
                case SpellId.SpectralExecutioner: case SpellId.GlacialRidge:
                    return DrillSituation.Ground;
                // El disco de hielo se prueba contra el mago de la computadora, que se cubre tras las columnas (tiros de esquina).
                case SpellId.IceDisc:
                    return DrillSituation.Duel;
                default:
                    return DrillSituation.Attack;
            }
        }

        public static string SituationName(DrillSituation s) =>
            s == DrillSituation.Defense ? "Defensa" : s == DrillSituation.Support ? "Apoyo" : s == DrillSituation.Ground ? "Control del terreno" : s == DrillSituation.Duel ? "Duelo" : "Ataque";

        public static string SituationText(DrillSituation s) =>
            s == DrillSituation.Defense ? "Un centinela te dispara cada " + S(DrillDirector.DefenseInterval) + " s; la línea roja avisa del disparo"
            : s == DrillSituation.Support ? "Un aliado herido a tu izquierda; un centinela le dispara cada " + S(DrillDirector.SupportInterval) + " s"
            : s == DrillSituation.Ground ? "Dos muñecos caminan hacia ti y otro cruza por delante: prepara el suelo a su paso"
            : s == DrillSituation.Duel ? "Un mago de fuego de la computadora te ataca, esquiva y se cubre tras las columnas"
            : "Dos muñecos quietos y juntos (a " + S(DrillDirector.PairGap) + " m) y otro que camina al fondo";

        /// <summary>Cómo puede responder un rival a este hechizo (una frase).</summary>
        public static string Counter(SpellId id)
        {
            switch (id)
            {
                case SpellId.Fireball: return "Apartarse de su línea, esquivar o cubrirse tras una columna.";
                case SpellId.EmberSeal: return "Salir del círculo antes de que se llene (" + S(F.AvisoSello) + " s) o apagarlo con un Charco.";
                case SpellId.EmberFan: return "Alejarse: el cono solo llega a " + S(F.AlcanceAbanico) + " m.";
                case SpellId.EmberTrail: return "No pisar las ascuas; rodear el rastro durante sus " + S(F.DuracionRastro) + " s.";
                case SpellId.FlameNova: return "Alejarse más de " + S(F.RadioNova) + " m mientras el mago brilla (" + S(F.AvisoNova) + " s de aviso).";
                case SpellId.IceShard: return "Esquivar; si te alcanza vas un " + Mathf.RoundToInt(I.Ralentizacion * 100) + " % más lento " + S(I.DuracionRalentizacion) + " s.";
                case SpellId.IceWall: return "Derretirlo con fuego o rodearlo; desaparece a los " + S(I.DuracionMuro) + " s.";
                case SpellId.FrostArmor: return "Golpear primero con algo flojo (el primer golpe la rompe) o esperar " + S(I.DuracionArmadura) + " s.";
                case SpellId.FrostMirror: return "No disparar contra el espejo: rodearlo o usar fuego, que lo derrite.";
                case SpellId.FrostPrison: return "Salir del anillo durante el aviso (" + S(I.AvisoPrision) + " s) o escapar por la salida.";
                case SpellId.WaterPulse: return "Esquivar o cubrirse; si te alcanza te empuja " + S(A.Empuje) + " m.";
                case SpellId.Puddle: return "No pisarlo; congelado resbala. El fuego del sello lo deshiela.";
                case SpellId.Undertow: return "Alejarse a más de " + S(A.RadioCorriente) + " m del punto: el tirón duele (" + A.DanoCorriente + ") aunque no haya pared.";
                case SpellId.GuardBubble: return "Romper la burbuja con un golpe flojo antes del fuerte; dura " + S(A.DuracionBurbuja) + " s.";
                case SpellId.BreakingWave: return "Esquivar a través de la ola o cubrirse tras una columna.";
                case SpellId.AirBlade: return "Esquivar la ida y vigilar la vuelta: regresa hacia quien la lanzó.";
                case SpellId.GaleStep: return "Esperar a que gaste el paso (recarga " + S(V.RecargaPaso) + " s) antes del disparo importante.";
                case SpellId.Whirlwind: return "No disparar mientras dura (" + S(V.DuracionRemolino) + " s); usar hechizos de área.";
                case SpellId.CrossCut: return "Salir del punto de cruce: las ráfagas llegan desde los lados.";
                case SpellId.HurricaneEye: return "Mantenerse lejos del borde: dentro se está a salvo, el borde daña.";
                case SpellId.Spark: return "Moverse sin parar: es muy rápida pero hace poco daño.";
                case SpellId.ChainLightning: return "Separarse de los aliados (más de " + S(R.DistanciaSalto) + " m) para que no salte.";
                case SpellId.StormBeacon: return "Salir de la marca durante el aviso (" + S(R.AvisoBaliza) + " s).";
                case SpellId.VoltLance: return "Apartarse de la línea mientras carga (" + S(R.CargaLanza) + " s).";
                case SpellId.ConductorArc: return "No cruzar la línea mientras dura (" + S(R.DuracionArco) + " s); rodearla.";
                case SpellId.Pebble: return "Ojo con las coberturas: rebota una vez en ellas.";
                case SpellId.RockPillar: return "Rodear el pilar o esperar " + S(T.DuracionPilar) + " s a que se hunda.";
                case SpellId.SeismicFault: return "Apartarse de la grieta o ponerse tras una cobertura, que la detiene.";
                case SpellId.StoneCarapace: return "Presionar mientras va lento; si esquiva, la coraza se rompe.";
                case SpellId.Rockfall: return "Correr a uno de los tres huecos seguros marcados (" + S(T.AvisoDerrumbe) + " s de aviso).";
                case SpellId.Thorn: return "Esquivar justo después del impacto para arrancar la espina antes de " + S(N.RetardoEspina) + " s.";
                case SpellId.Roots: return "Salir del área durante el aviso (" + S(N.AvisoRaices) + " s); después quedas inmune " + S(N.InmunidadRaices) + " s.";
                case SpellId.LifeFlower: return "Romper la flor (" + N.VidaFlor + " de vida) o sacar a los heridos de su anillo.";
                case SpellId.SeedPod: return "Alejarse de la vaina antes de que acabe su mecha (" + S(N.MechaVaina) + " s); un disparo la adelanta.";
                case SpellId.Bramble: return "Rodear el zarzal: dentro vas lento y recibes daño.";
                case SpellId.ShadowDart: return "Acercarse: a quemarropa solo hace " + O.DanoDardoBase + " de daño.";
                case SpellId.Decoy: return "Fijarse en quién lanza de verdad: el señuelo no lanza y un golpe lo deshace.";
                case SpellId.PenumbraMark: return "Cubrirse los " + S(O.DuracionMarca) + " s que dura la marca violeta.";
                case SpellId.DarkEcho: return "Salir del anillo antes del segundo golpe (" + S(O.RetardoEco) + " s).";
                case SpellId.ShadowVeil: return "Vigilar los proyectiles: dentro del velo no se ve la preparación, pero los disparos sí.";
                case SpellId.GlacialRidge: return "Apartarse a un lado de su línea: es rápida pero recta; una columna la corta.";
                case SpellId.Fragmentation: return "No quedarse en diagonal detrás del punto donde se abre el cristal: el hueco del centro es seguro.";
                case SpellId.IceDisc: return "Vigilar las paredes: el disco es lento y rebota " + I.RebotesDisco + " veces; cruza su línea, no la sigas.";
                case SpellId.IceFangs: return "Salir de la franja por los extremos durante el aviso (" + S(I.AvisoColmillos) + " s).";
                case SpellId.Geyser: return "Salir del círculo amplio durante el aviso (" + S(A.AvisoGeiser) + " s); lanza de lejos, acércate.";
                case SpellId.PressureBubble: return "Es lenta: apártate de su camino o esquívala; estalla al tocarte.";
                case SpellId.GaleSlash: return "Mantenerse a más de " + S(V.RadioVendaval) + " m: solo alcanza de cerca.";
                case SpellId.WanderingTornado: return "Es lento y recto: rodéalo por un lado; las columnas lo deshacen.";
                case SpellId.BasaltStake: return "No pararse: la punta es pequeña y avisa " + S(T.AvisoEstaca) + " s; un paso basta.";
                case SpellId.QuarryHammer: return "Pegarse al mago o alejarse más de " + S(T.AlcanceMartillo) + " m: el extremo es lo que más duele.";
                case SpellId.BriarLash: return "Esquivar de lado y no quedar a " + S(N.LargoLatigo) + " m justos: la punta sujeta.";
                case SpellId.CarnivorousFlower: return "Romper la flor (" + N.VidaCarnivora + " de vida) o alejarse más de " + S(N.AlcanceMordisco) + " m antes de que se abra.";
                case SpellId.SpectralExecutioner: return "Salir de la línea violeta del corte antes de " + S(O.AvisoVerdugo) + " s.";
                case SpellId.UmbralFissure: return "Meterse en el hueco central de la V o salir por fuera de las ramas.";
            }
            return "";
        }

        /// <summary>Datos principales para la ficha: recarga y, si lo tiene, alcance (leídos de los ajustes).</summary>
        public static string Numbers(SpellInfo info)
        {
            string text = "Recarga " + S(info.Cooldown()) + " s";
            float range = info.Range();
            if (range > 0) text += " · alcance " + S(range) + " m";
            return text + " · " + info.AimLabel;
        }
    }

    /// <summary>Uno de los ocho desafíos de la Academia (uno por clase).</summary>
    public sealed class AcademyChallenge
    {
        public Element Element;
        public string Title, Goal;
        /// <summary>Trío que se equipa (índices de los hechizos de la clase en el orden de los botones).</summary>
        public int[] Trio;
        /// <summary>Hechizo clave del desafío.</summary>
        public SpellId Key;
    }

    /// <summary>
    /// Las Pruebas de la Academia y el progreso guardado (qué desafíos se han superado). Se guarda en PlayerPrefs con el perfil
    /// de <see cref="GameSettings"/>: las pruebas automáticas usan otro perfil y no tocan el progreso de quien juega.
    /// </summary>
    public static class Academy
    {
        public static readonly AcademyChallenge[] All =
        {
            new AcademyChallenge { Element = Element.Fire, Title = "Sello en la ruta", Key = SpellId.EmberSeal, Trio = new[] { 0, 1, 2 },
                Goal = "Coloca un Sello de brasas ({1}) en la ruta del muñeco que camina y aciértale con la explosión." },
            new AcademyChallenge { Element = Element.Ice, Title = "Rebote certero", Key = SpellId.IceDisc, Trio = new[] { 0, 3, 1 },
                Goal = "El muñeco se esconde tras una caja: alcánzalo con un Disco de hielo ({1}) que rebote antes en la pared de la derecha." },
            new AcademyChallenge { Element = Element.Water, Title = "Dos de un estallido", Key = SpellId.PressureBubble, Trio = new[] { 0, 3, 1 },
                Goal = "Haz estallar la Burbuja de presión ({1}) entre los dos muñecos para alcanzar a ambos a la vez." },
            new AcademyChallenge { Element = Element.Wind, Title = "Media luna", Key = SpellId.GaleSlash, Trio = new[] { 0, 1, 2 },
                Goal = "Acércate y alcanza a los dos muñecos con un solo Tajo de vendaval ({1})." },
            new AcademyChallenge { Element = Element.Lightning, Title = "Dos de una descarga", Key = SpellId.ChainLightning, Trio = new[] { 0, 1, 2 },
                Goal = "Espera a que los dos muñecos se acerquen entre sí y alcanza a ambos con una sola Descarga en cadena ({1})." },
            new AcademyChallenge { Element = Element.Earth, Title = "Golpe de extremo", Key = SpellId.QuarryHammer, Trio = new[] { 0, 3, 2 },
                Goal = "Acierta al muñeco que camina con el extremo del Martillo de cantera ({1}): ni demasiado cerca ni demasiado lejos." },
            new AcademyChallenge { Element = Element.Nature, Title = "Mecha corta", Key = SpellId.SeedPod, Trio = new[] { 0, 3, 1 },
                Goal = "Planta una Vaina explosiva ({1}) en la ruta del muñeco y adelanta su explosión con una Espina ({0}) cuando pase al lado." },
            new AcademyChallenge { Element = Element.Shadow, Title = "Marca y remate", Key = SpellId.PenumbraMark, Trio = new[] { 0, 2, 1 },
                Goal = "Acierta una Marca de penumbra ({1}) y actívala con el siguiente golpe, el Dardo umbrío ({0}), antes de que expire." },
        };

        public static int Count => All.Length;
        static int mask = -1;
        static string loadedProfile;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { mask = -1; loadedProfile = null; }

        static string KeyName => GameSettings.Profile + "AcademiaSuperadas";

        static int Mask
        {
            get
            {
                GameSettings.EnsureLoaded();
                if (mask < 0 || loadedProfile != GameSettings.Profile) { mask = PlayerPrefs.GetInt(KeyName, 0); loadedProfile = GameSettings.Profile; }
                return mask;
            }
        }

        public static bool Done(int index) => index >= 0 && index < Count && (Mask & (1 << index)) != 0;
        public static int DoneCount { get { int n = 0; for (int i = 0; i < Count; i++) if (Done(i)) n++; return n; } }

        public static void MarkDone(int index)
        {
            if (index < 0 || index >= Count || Done(index)) return;
            mask = Mask | (1 << index);
            PlayerPrefs.SetInt(KeyName, mask);
            PlayerPrefs.Save();
        }

        /// <summary>Vuelve a leer lo guardado (las pruebas lo usan tras cambiar de perfil).</summary>
        public static void Reload() { mask = -1; }

        /// <summary>Borra el progreso del perfil actual (solo lo usan las pruebas, con su propio perfil).</summary>
        public static void DeleteSaved()
        {
            PlayerPrefs.DeleteKey(KeyName);
            PlayerPrefs.Save();
            mask = 0;
            loadedProfile = GameSettings.Profile;
        }

        /// <summary>Texto con los botones reales en lugar de {0}, {1} y {2}.</summary>
        public static string WithKeys(string text, bool pad)
        {
            for (int s = 0; s < SpellBook.Slots; s++) text = text.Replace("{" + s + "}", ArenaHud.KeyLabel(s, pad));
            return text;
        }
    }

    /// <summary>
    /// Estado compartido de los ejercicios (Grimorio y Academia). Sobrevive a la reconstrucción de la arena para que
    /// «repetir» y «volver a la ficha» recuerden qué se estaba probando. El equipo que se usa aquí es temporal: no toca
    /// los tríos elegidos para el entrenamiento, los duelos ni la batalla.
    /// </summary>
    public static class Drill
    {
        public static DrillMode Mode;
        public static bool Active => Mode != DrillMode.None;
        /// <summary>Clase, trío y hechizo que se están probando.</summary>
        public static Element Element = Element.Fire;
        public static int[] Trio;
        public static SpellId Spell;
        /// <summary>Desafío de la Academia en curso (0..7).</summary>
        public static int Challenge;
        /// <summary>Intentos del desafío en curso (vuelve a 1 al elegir otro).</summary>
        public static int Attempt = 1;
        /// <summary>Selección del Grimorio (clase y hechizo) y de la lista de la Academia: el foco vuelve aquí al salir de la arena.</summary>
        public static Element GrimoireClass = Element.Fire;
        public static int GrimoireIndex;
        public static int AcademyIndex;
        public static DrillDirector Director;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Mode = DrillMode.None;
            Element = Element.Fire;
            Trio = null;
            Spell = SpellId.Fireball;
            Challenge = 0;
            Attempt = 1;
            GrimoireClass = Element.Fire;
            GrimoireIndex = 0;
            AcademyIndex = 0;
            Director = null;
        }

        /// <summary>Hechizo resaltado en el Grimorio.</summary>
        public static SpellId GrimoireSpell => SpellBook.ForElement(GrimoireClass)[Mathf.Clamp(GrimoireIndex, 0, SpellBook.Count(GrimoireClass) - 1)];

        /// <summary>Trío temporal para probar un hechizo: va en el botón 1 y los otros dos son los recomendados de su clase.</summary>
        public static int[] TrioFor(Element element, SpellId id)
        {
            int index = Array.IndexOf(SpellBook.ForElement(element), id);
            return SpellBook.SetSlot(element, SpellBook.DefaultTrio(element), 0, Mathf.Max(0, index));
        }

        public static void SetupGrimoire(Element element, int index)
        {
            Mode = DrillMode.Grimoire;
            GrimoireClass = element;
            GrimoireIndex = Mathf.Clamp(index, 0, SpellBook.Count(element) - 1);
            Element = element;
            Spell = GrimoireSpell;
            Trio = TrioFor(element, Spell);
        }

        public static void SetupAcademy(int challenge)
        {
            challenge = (challenge % Academy.Count + Academy.Count) % Academy.Count;
            if (Mode != DrillMode.Academy || Challenge != challenge) Attempt = 1;
            Mode = DrillMode.Academy;
            Challenge = AcademyIndex = challenge;
            var c = Academy.All[challenge];
            Element = c.Element;
            Spell = c.Key;
            Trio = (int[])c.Trio.Clone();
        }

        // ---------- Avisos desde el combate (solo hacen algo durante un ejercicio) ----------

        public static void ShotEnded(MagicProjectile shot, IDamageable target, bool damaged) { if (Director) Director.ShotEnded(shot, target, damaged); }
        public static void Deflected(MagicProjectile shot, Whirlwind by) { if (Director) Director.Deflected(shot, by); }
        public static void BladeHit(Wizard caster, IDamageable target) { if (Director) Director.BladeHit(caster, target); }
        public static void SealBlast(int team, int hits) { if (Director) Director.SealBlast(team, hits); }
        /// <summary>Resultado de un ataque: cuántos rivales alcanzó y un detalle propio (rebote, extremo, vaina adelantada, llegó al punto).</summary>
        public static void Report(SpellId id, Wizard caster, int hits, bool special) { if (Director) Director.Report(id, caster, hits, special); }
    }

    /// <summary>
    /// Muñeco de los ejercicios: un mago sin ataques que se queda quieto o camina entre dos puntos (con pausas), siempre de cara a quien juega.
    /// </summary>
    public sealed class DrillBrain : WizardBrain
    {
        public bool Patrols;
        public Vector3 A, B;
        /// <summary>Fracción de la velocidad normal (0..1) y pausa en cada extremo.</summary>
        public float Speed = .4f, Pause = .5f, StartDelay;
        bool towardB = true;
        float wait;

        public override void ResetBrain() { towardB = true; wait = StartDelay; }

        public override WizardCommand Think(Wizard self, float dt)
        {
            var command = new WizardCommand();
            var player = ArenaWorld.Player;
            if (player && player != self)
            {
                Vector3 look = player.transform.position;
                command.HasAim = true;
                command.AimPoint = look + Vector3.up * ArenaWorld.ShotHeight;
                command.HasTargetPoint = true;
                command.TargetPoint = look;
            }
            if (!Patrols) return command;
            if (wait > 0) { wait -= dt; return command; }
            Vector3 goal = towardB ? B : A;
            Vector3 d = goal - self.transform.position;
            d.y = 0;
            if (d.magnitude < .25f) { towardB = !towardB; wait = Pause; return command; }
            command.Move = d.normalized * Speed;
            return command;
        }
    }

    /// <summary>
    /// Monta la situación de un ejercicio (muñecos, centinelas, aliado) en la arena de entrenamiento y, en la Academia,
    /// vigila el objetivo: detecta la acción real del combate que da la victoria o el fallo, con una pista concreta.
    /// </summary>
    public sealed class DrillDirector : MonoBehaviour
    {
        public enum Outcome { Running, Won, Failed }

        public const float DefenseInterval = 2.6f, SupportInterval = 3.2f, PairGap = 3.3f, WindWindow = 3.5f, WaterGap = 2.6f, EarthRoute = 1.4f;
        public static readonly Vector3 IcePlayer = new Vector3(7, 0, -3.5f), IceTarget = new Vector3(7, 0, 3.5f);
        /// <summary>Caja que tapa el tiro directo en la prueba de Hielo.</summary>
        public GameObject Crate { get; private set; }
        public static readonly Vector3 PlayerSpot = new Vector3(0, 0, -4.5f);

        public DrillMode Mode { get; private set; }
        public DrillSituation Situation { get; private set; }
        public int Challenge { get; private set; } = -1;
        public Outcome State { get; private set; }
        /// <summary>Pista del fallo o frase de la victoria.</summary>
        public string Message { get; private set; } = "";
        /// <summary>Progreso visible del objetivo (por ejemplo, «Pulsos recibidos: 1 / 2»).</summary>
        public string Progress { get; private set; } = "";
        /// <summary>Aviso breve (no es un fallo): se muestra unos segundos.</summary>
        public string Notice { get; private set; } = "";
        public float NoticeTime { get; private set; } = -10;
        public float ResultTime { get; private set; }
        /// <summary>Viento: tiempo que queda de la apertura tras desviar un disparo.</summary>
        public float WindowLeft { get; private set; }
        public int Wins { get; private set; }

        public Wizard Player { get; private set; }
        public Wizard Ally { get; private set; }
        public PracticeTarget Shooter { get; private set; }
        public readonly List<Wizard> Rivals = new List<Wizard>();
        readonly Dictionary<Wizard, (Vector3 home, Vector3 facing, int health)> homes = new Dictionary<Wizard, (Vector3, Vector3, int)>();

        // Seguimiento de la Academia.
        int chainCasts, allyHealed, allyBubbles, pulsesSeen, flowerPulses, marksConsumed;
        bool markSeen;

        public AcademyChallenge Current => Mode == DrillMode.Academy && Challenge >= 0 ? Academy.All[Challenge] : null;
        public bool Finished => State != Outcome.Running;

        bool PlayerPad => Player && Player.Brain is PlayerWizardInput input && input.UsesGamepad;
        string Keys(string text) => Academy.WithKeys(text, PlayerPad);

        void OnDestroy() { if (Drill.Director == this) Drill.Director = null; }

        /// <summary>Crea a quien juega y la situación del ejercicio actual. Devuelve el mago de quien juega.</summary>
        public Wizard Build(Transform root)
        {
            Drill.Director = this;
            Mode = Drill.Mode;
            Challenge = Mode == DrillMode.Academy ? Drill.Challenge : -1;
            Situation = Mode == DrillMode.Grimoire ? SpellGuide.Situation(Drill.Spell) : DrillSituation.Attack;
            string name = (Mode == DrillMode.Academy ? "Prueba de " : "Grimorio · ") + ElementSettings.Name(Drill.Element).ToLowerInvariant();
            Player = ArenaWorld.SpawnWizard(root, name, PlayerSpot, Vector3.forward, WizardLook.For(Drill.Element, false), Teams.Player, true, Drill.Element);
            Player.Kit.Trio = (int[])Drill.Trio?.Clone();
            if (Mode == DrillMode.Grimoire) BuildSituation(root, Situation);
            else BuildChallenge(root, Challenge);
            return Player;
        }

        // ---------- Situaciones del Grimorio ----------

        void BuildSituation(Transform root, DrillSituation situation)
        {
            switch (situation)
            {
                case DrillSituation.Attack:
                    Dummy(root, new Vector3(-PairGap / 2, 0, 2.6f));
                    Dummy(root, new Vector3(PairGap / 2, 0, 2.6f));
                    Walker(root, new Vector3(-6, 0, 6.5f), new Vector3(6, 0, 6.5f), .35f, .6f, 0);
                    break;
                case DrillSituation.Defense:
                    Shooter = Sentinel(root, new Vector3(0, 0, 4.6f), null, DefenseInterval, 1.6f);
                    Dummy(root, new Vector3(2.6f, 0, 5.8f));
                    break;
                case DrillSituation.Support:
                    Ally = MakeAlly(root, new Vector3(-2.8f, 0, -1.2f), 90);
                    Shooter = Sentinel(root, new Vector3(1.5f, 0, 5), Ally, SupportInterval, 2.2f);
                    break;
                case DrillSituation.Ground:
                    Walker(root, new Vector3(-2, 0, 6), new Vector3(-2, 0, -1.4f), .32f, .7f, 0);
                    Walker(root, new Vector3(2, 0, -1.4f), new Vector3(2, 0, 6), .32f, .7f, 0);
                    Walker(root, new Vector3(-3, 0, 1.6f), new Vector3(3, 0, 1.6f), .3f, .5f, .8f);
                    break;
                case DrillSituation.Duel:
                    var bot = ArenaWorld.SpawnWizard(root, "Mago de fuego (IA) · Grimorio", new Vector3(0, 0, 6), Vector3.back, WizardLook.Rival, Teams.Rival, false, Element.Fire);
                    Register(bot, Wizard.MaxHealth);
                    Rivals.Add(bot);
                    break;
            }
        }

        // ---------- Desafíos de la Academia ----------

        void BuildChallenge(Transform root, int index)
        {
            var e = Academy.All[index].Element;
            switch (e)
            {
                case Element.Fire:
                    Player.Teleport(new Vector3(0, 0, -3.5f));
                    Walker(root, new Vector3(-5.2f, 0, 1.5f), new Vector3(5.2f, 0, 1.5f), .42f, .35f, .9f);
                    Route(root, new Vector3(-5.2f, 0, 1.5f), new Vector3(5.2f, 0, 1.5f));
                    break;
                case Element.Ice:
                    // El muñeco, quieto detrás de una caja: el tiro directo choca con ella; el bueno rebota en la pared derecha.
                    Player.Teleport(IcePlayer);
                    Dummy(root, IceTarget);
                    Crate = ArenaWorld.Shape("Caja de práctica", PrimitiveType.Cube, new Vector3(IceTarget.x, .8f, 0), new Vector3(2.2f, 1.6f, 1), ArenaWorld.DarkStone, root, true);
                    Physics.SyncTransforms();
                    break;
                case Element.Water:
                    Player.Teleport(new Vector3(0, 0, -4));
                    Dummy(root, new Vector3(-WaterGap / 2, 0, 3));
                    Dummy(root, new Vector3(WaterGap / 2, 0, 3));
                    break;
                case Element.Wind:
                    Player.Teleport(new Vector3(0, 0, -4));
                    Dummy(root, new Vector3(-.9f, 0, 3.5f));
                    Dummy(root, new Vector3(.9f, 0, 3.5f));
                    break;
                case Element.Earth:
                {
                    // El muñeco cruza por delante; el anillo marca un buen sitio para que pase justo por el extremo del martillo.
                    var v = ElementSettings.Earth;
                    Player.Teleport(new Vector3(0, 0, -2.6f));
                    Walker(root, new Vector3(-3, 0, EarthRoute), new Vector3(3, 0, EarthRoute), .25f, .5f, .6f);
                    Route(root, new Vector3(-3, 0, EarthRoute), new Vector3(3, 0, EarthRoute));
                    float spot = EarthRoute - (v.InicioPunta + v.AlcanceMartillo) * .5f;
                    Fx.Flat("Buen sitio para el martillo", Fx.DashedRing, new Vector3(0, .05f, spot), .5f, new Color(1, .75f, .4f, .8f), root);
                    break;
                }
                case Element.Lightning:
                    // Entran separados por los lados (a tiro, pero demasiado lejos entre sí para el salto) y se juntan delante de ti.
                    Walker(root, new Vector3(-5.5f, 0, 3), new Vector3(-1.1f, 0, -.2f), .22f, 1.4f, .6f);
                    Walker(root, new Vector3(5.5f, 0, 3), new Vector3(1.1f, 0, -.2f), .22f, 1.4f, .6f);
                    foreach (var r in Rivals)
                    {
                        // Anillo de la mitad del salto: cuando los dos anillos se tocan, la descarga puede saltar.
                        var ring = Fx.Flat("Alcance del salto", Fx.DashedRing, r.transform.position + Vector3.up * .05f, ElementSettings.Lightning.DistanciaSalto / 2, new Color(1, .86f, .3f, .55f), r.transform);
                        ring.gameObject.AddComponent<Spinner>().Speed = 40;
                    }
                    break;
                case Element.Nature:
                    Player.Teleport(new Vector3(0, 0, -4));
                    Walker(root, new Vector3(-4.5f, 0, 1.5f), new Vector3(4.5f, 0, 1.5f), .3f, .5f, .5f);
                    Route(root, new Vector3(-4.5f, 0, 1.5f), new Vector3(4.5f, 0, 1.5f));
                    break;
                case Element.Shadow:
                    Walker(root, new Vector3(-2.6f, 0, 3), new Vector3(2.6f, 0, 3), .25f, .6f, .5f);
                    break;
            }
        }

        // ---------- Piezas ----------

        static WizardLook dummyLook;

        static WizardLook DummyLook()
        {
            if (dummyLook != null && dummyLook.RobeMaterial) return dummyLook;
            dummyLook = new WizardLook
            {
                Name = "MUÑECO", Element = Element.Neutral,
                Robe = new Color(.45f, .5f, .58f), Flame = new Color(.15f, .86f, .83f), Trail = new Color(.4f, .95f, .9f),
                Hud = new Color(.5f, .95f, .9f), Light = new Color(.7f, 1, .95f), Marker = new Color(1, .42f, .42f), Pitch = .9f,
                RobeMaterial = ArenaWorld.Stone, FlameMaterial = ArenaWorld.Teal, BeltMaterial = ArenaWorld.Gold,
            };
            return dummyLook;
        }

        Wizard Dummy(Transform root, Vector3 position)
        {
            var w = ArenaWorld.SpawnWizard(root, "Muñeco de práctica", position, Vector3.back, DummyLook(), Teams.Rival, false, Element.Fire);
            UseDrillBrain(w);
            Register(w, Wizard.MaxHealth);
            Rivals.Add(w);
            return w;
        }

        Wizard Walker(Transform root, Vector3 a, Vector3 b, float speed, float pause, float delay)
        {
            var w = Dummy(root, a);
            var brain = (DrillBrain)w.Brain;
            brain.Patrols = true;
            brain.A = a;
            brain.B = b;
            brain.Speed = speed;
            brain.Pause = pause;
            brain.StartDelay = delay;
            brain.ResetBrain();
            w.name = "Muñeco que camina";
            return w;
        }

        Wizard MakeAlly(Transform root, Vector3 position, int health)
        {
            var look = WizardLook.For(Element.Water, true).Copy();
            look.Name = "ALIADO";
            look.Marker = new Color(.35f, 1, .55f);
            var w = ArenaWorld.SpawnWizard(root, "Aliado herido", position, Vector3.forward, look, Teams.Player, false, Element.Water);
            UseDrillBrain(w);
            Register(w, health);
            return w;
        }

        PracticeTarget Sentinel(Transform root, Vector3 position, Wizard aimAt, float interval, float firstDelay)
        {
            var target = ArenaWorld.MakeTarget(root, position, true);
            target.AimAt = aimAt;
            target.Drill = true;
            target.Interval = interval;
            target.FirstDelay = firstDelay;
            target.name = aimAt ? "Centinela (dispara al aliado)" : "Centinela (te dispara)";
            return target;
        }

        static void UseDrillBrain(Wizard w)
        {
            var ai = w.Brain;
            if (ai) { ai.enabled = false; ArenaWorld.Dispose(ai); }
            w.Brain = w.gameObject.AddComponent<DrillBrain>();
        }

        void Register(Wizard w, int health)
        {
            homes[w] = (w.transform.position, w.transform.forward, health);
            if (health < Wizard.MaxHealth) w.SetHealth(health);
            w.Died += OnDied;
        }

        /// <summary>Línea discontinua en el suelo con la ruta de un muñeco.</summary>
        static void Route(Transform root, Vector3 a, Vector3 b)
        {
            var o = new GameObject("Ruta del muñeco");
            o.transform.SetParent(root, false);
            var line = o.AddComponent<LineRenderer>();
            line.sharedMaterial = Fx.Solid;
            line.positionCount = 2;
            line.widthMultiplier = .07f;
            line.SetPosition(0, a + Vector3.up * .05f);
            line.SetPosition(1, b + Vector3.up * .05f);
            line.startColor = line.endColor = new Color(1, .7f, .4f, .45f);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void OnDied(Wizard w)
        {
            if (Mode == DrillMode.Academy && w == Ally) Fail(Current.Element == Element.Nature
                ? "El aliado cayó. Planta la flor a menos de " + ElementSettings.Nature.RadioFlor.ToString("0.0") + " m de él, nada más empezar: el anillo verde muestra a quién cura."
                : "El aliado cayó. Lanza la burbuja cuando el centinela apunte (línea roja) y apunta junto al aliado.");
            StartCoroutine(Respawn(w));
        }

        System.Collections.IEnumerator Respawn(Wizard w)
        {
            yield return new WaitForSeconds(2.5f);
            if (!w || !homes.TryGetValue(w, out var home)) yield break;
            w.ResetForRound(home.home, home.facing);
            if (home.health < Wizard.MaxHealth) w.SetHealth(home.health);
        }

        // ---------- Seguimiento ----------

        void Start()
        {
            chainCasts = ChainLightning.Casts;
            flowerPulses = LifeFlower.Pulses;
            if (Ally) { allyHealed = Ally.HealedTotal; allyBubbles = Ally.BubblesPopped; }
            if (Rivals.Count > 0) marksConsumed = Rivals[0].MarksConsumed;
            Progress = DefaultProgress();
        }

        string DefaultProgress()
        {
            var c = Current;
            if (c == null) return "";
            switch (c.Element)
            {
                case Element.Ice: return "El disco rebota con el mismo ángulo con el que llega a la pared";
                case Element.Wind: return "El tajo alcanza " + ElementSettings.Wind.RadioVendaval.ToString("0.0") + " m delante de ti";
                case Element.Earth: return "El extremo golpea entre " + ElementSettings.Earth.InicioPunta.ToString("0.0") + " y " + ElementSettings.Earth.AlcanceMartillo.ToString("0.0") + " m delante de ti";
                case Element.Nature: return "La mecha dura " + ElementSettings.Nature.MechaVaina.ToString("0.0") + " s: la Espina la adelanta";
                case Element.Shadow: return "Paso 1 de 2: marca al muñeco";
                default: return "";
            }
        }

        void Update()
        {
            if (Mode != DrillMode.Academy || Finished || !Player) return;
            var session = ArenaWorld.Session;
            if (session && (session.Paused || !session.CombatLive)) return;
            if (Player.IsDead) { Fail("Te quedaste sin magia. Mantén la distancia y usa la esquiva (" + ArenaHud.KeyLabel(3, PlayerPad) + ") si ves venir un disparo."); return; }
            switch (Current.Element)
            {
                case Element.Lightning:
                    if (ChainLightning.Casts > chainCasts)
                    {
                        chainCasts = ChainLightning.Casts;
                        if (ChainLightning.LastSecond) Win("¡La descarga saltó y alcanzó a los dos!");
                        else if (ChainLightning.LastFirst) Fail("Solo alcanzaste a uno: espera a que los anillos amarillos se toquen (menos de " + ElementSettings.Lightning.DistanciaSalto.ToString("0.0") + " m entre ellos) y dispara.");
                        else Fail("La descarga no alcanzó a nadie: va en línea recta " + ElementSettings.Lightning.AlcanceDescarga.ToString("0") + " m. Apunta a uno de los dos cuando estén cerca.");
                    }
                    break;
                case Element.Nature:
                    foreach (var e in TimedEffect.All)
                        if (e is SeedPod pod && !pod.Finished && pod.Caster == Player) { Progress = "Mecha: " + pod.FuseLeft.ToString("0.0") + " s · dispárale una Espina (" + ArenaHud.KeyLabel(0, PlayerPad) + ") cuando pase el muñeco"; break; }
                    break;
                case Element.Shadow:
                    var rival = Rivals.Count > 0 ? Rivals[0] : null;
                    if (!rival) break;
                    if (rival.MarksConsumed > marksConsumed) { Win("¡La marca estalló con el segundo golpe!"); break; }
                    if (rival.IsMarked && rival.MarkTeam == Player.Team)
                    {
                        markSeen = true;
                        Progress = Keys("Paso 2 de 2: ¡marcado! Golpéalo con el Dardo umbrío ({0}) · " + rival.MarkRemaining.ToString("0.0") + " s");
                    }
                    else if (markSeen)
                        Fail(Keys("La marca se apagó sin activarse: tras marcar tienes " + ElementSettings.Shadow.DuracionMarca.ToString("0") + " s para golpear con el Dardo umbrío ({0})."));
                    break;
            }
        }

        public void ShotEnded(MagicProjectile shot, IDamageable target, bool damaged)
        {
            // Ningún desafío actual depende de los disparos de un centinela (los de reflejar y bloquear se rehicieron como ataques).
        }

        /// <summary>Resultado de los ataques que deciden los desafíos de Hielo, Agua, Viento, Tierra y Naturaleza.</summary>
        public void Report(SpellId id, Wizard caster, int hits, bool special)
        {
            if (Mode != DrillMode.Academy || Finished || !Player || caster != Player) return;
            switch (Current.Element)
            {
                case Element.Ice:
                    if (id != SpellId.IceDisc) return;
                    if (hits > 0 && special) Win("¡El disco rebotó en la pared y alcanzó al muñeco escondido!");
                    else if (hits > 0) Fail("Le alcanzaste sin rebote: el desafío pide que el disco toque antes la pared de la derecha.");
                    else Fail("El disco no alcanzó al muñeco. Apunta a la pared de la derecha, a medio camino entre los dos: rebota con el mismo ángulo con el que llega.");
                    break;
                case Element.Water:
                    if (id != SpellId.PressureBubble) return;
                    if (hits >= 2) Win("¡Un solo estallido alcanzó a los dos!");
                    else if (hits == 1) Fail("Solo alcanzó a uno. Apunta al punto medio entre los dos: la burbuja estalla al llegar al punto o al tocar a alguien.");
                    else Fail("No alcanzó a nadie: el estallido llega a " + ElementSettings.Water.RadioBurbujaPresion.ToString("0.0") + " m del punto. Apunta entre los dos muñecos.");
                    break;
                case Element.Wind:
                    if (id != SpellId.GaleSlash) return;
                    if (hits >= 2) Win("¡La media luna barrió a los dos!");
                    else if (hits == 1) Fail("Solo uno: colócate de frente a los dos, a menos de " + ElementSettings.Wind.RadioVendaval.ToString("0.0") + " m de ambos.");
                    else Fail("Demasiado lejos: el tajo solo alcanza " + ElementSettings.Wind.RadioVendaval.ToString("0.0") + " m. Acércate y lánzalo de frente.");
                    break;
                case Element.Earth:
                    if (id != SpellId.QuarryHammer) return;
                    if (hits > 0 && special) Win("¡Golpe de extremo!");
                    else if (hits > 0) Fail("Le diste con el mango: el extremo está entre " + ElementSettings.Earth.InicioPunta.ToString("0.0") + " y " + ElementSettings.Earth.AlcanceMartillo.ToString("0.0") + " m. Da un paso atrás.");
                    else Fail("El martillo no llegó: alcanza " + ElementSettings.Earth.AlcanceMartillo.ToString("0.0") + " m delante de ti. Ponte en el anillo y golpea cuando el muñeco pase por delante.");
                    break;
                case Element.Nature:
                    if (id != SpellId.SeedPod) return;
                    if (special && hits > 0) Win("¡La Espina adelantó la vaina en el momento justo!");
                    else if (!special) Fail(Keys("La mecha se acabó y la vaina estalló sola. Dispárale una Espina ({0}) justo cuando el muñeco pase a su lado."));
                    else Fail("Estalló sin nadie cerca: espera a que el muñeco esté a menos de " + ElementSettings.Nature.RadioVaina.ToString("0.0") + " m de la vaina.");
                    break;
            }
        }

        public void Deflected(MagicProjectile shot, Whirlwind by)
        {
            if (Mode != DrillMode.Academy || Finished || Current.Element != Element.Wind || !Shooter || shot.Source != (IDamageable)Shooter) return;
            if (!by || by.Caster != Player || WindowLeft > 0) return;
            WindowLeft = WindWindow;
            Shooter.Hold = true;
        }

        public void BladeHit(Wizard caster, IDamageable target)
        {
            if (Mode != DrillMode.Academy || Finished || Current.Element != Element.Wind) return;
            if (caster == Player && target == (IDamageable)Shooter && WindowLeft > 0) Win("¡Desvío y contraataque!");
        }

        public void SealBlast(int team, int hits)
        {
            if (Mode != DrillMode.Academy || Finished || Current.Element != Element.Fire || !Player || team != Player.Team) return;
            if (hits > 0) Win("¡La explosión alcanzó al muñeco en plena ruta!");
            else Fail("El sello estalla " + ElementSettings.Fire.AvisoSello.ToString("0.0") + " s después de ponerlo: colócalo por delante del muñeco, sobre su ruta, no donde está ahora.");
        }

        void Say(string text) { Notice = text; NoticeTime = Time.unscaledTime; }

        void Win(string text)
        {
            if (Finished) return;
            State = Outcome.Won;
            Message = text;
            ResultTime = Time.unscaledTime;
            Wins++;
            Academy.MarkDone(Challenge);
            if (Shooter) Shooter.Hold = true;
            ArenaAudio.PlayUi(Sfx.Ready, 1);
            if (Player) Fx.Text(Player.transform.position + Vector3.up * 3, "¡SUPERADA!", new Color(1, .85f, .4f), 1.4f);
        }

        void Fail(string hint)
        {
            if (Finished) return;
            State = Outcome.Failed;
            Message = hint;
            ResultTime = Time.unscaledTime;
            if (Shooter) Shooter.Hold = true;
            ArenaAudio.PlayUi(Sfx.Denied, .9f);
        }
    }
}
