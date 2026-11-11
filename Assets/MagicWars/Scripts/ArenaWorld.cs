using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace MagicWars
{
    public enum ArenaMode { Training, Duel, LocalDuel, Battle }

    public static class ArenaWorld
    {
        public static Material Stone, DarkStone, Gold, Fire, Robe, Skin, Teal, Red, RivalRobe, RivalFire;
        public static Material IceRobe, IceCrystal, IceRobe2, IceCrystal2, WallIce;
        public static Material WaterRobe, WaterOrb, WaterRobe2, WaterOrb2;
        /// <summary>Bandas de color de J1 a J6 (se crean a partir del material de fuego, que ya incluye la emisión).</summary>
        static readonly Material[] SlotBands = new Material[BattleRoster.Size];
        public static readonly Vector3 Spawn = new Vector3(0, 0, -4);
        public static readonly Vector3 DuelPlayerSpawn = new Vector3(0, 0, -6.5f);
        public static readonly Vector3 DuelRivalSpawn = new Vector3(0, 0, 6.5f);
        public const float ShotHeight = .85f;

        /// <summary>Color y si brilla de cada material de la arena (lo usa también el generador de recursos).</summary>
        public static readonly Dictionary<string, (Color color, bool glow)> MaterialSpecs = new Dictionary<string, (Color, bool)>
        {
            ["Stone"] = (new Color(.27f, .32f, .40f), false),
            ["DarkStone"] = (new Color(.12f, .17f, .23f), false),
            ["Gold"] = (new Color(.93f, .64f, .24f), false),
            ["Fire"] = (new Color(1, .32f, .055f), true),
            ["Robe"] = (new Color(.65f, .13f, .12f), false),
            ["Skin"] = (new Color(1, .77f, .53f), false),
            ["Teal"] = (new Color(.15f, .86f, .83f), true),
            ["Red"] = (new Color(.95f, .16f, .24f), true),
            ["RivalRobe"] = (new Color(.34f, .15f, .6f), false),
            ["RivalFire"] = (new Color(1, .22f, .5f), true),
            ["IceRobe"] = (new Color(.5f, .78f, .97f), false),
            ["IceCrystal"] = (new Color(.62f, .92f, 1), true),
            ["IceRobe2"] = (new Color(.62f, .7f, .98f), false),
            ["IceCrystal2"] = (new Color(.76f, .8f, 1), true),
            // Con emisión activada, como el muro que ya se probó: su brillo real lo fija el tinte del muro (IceWall.ApplyShape).
            ["WallIce"] = (new Color(.5f, .78f, .98f), true),
            ["WaterRobe"] = (new Color(.1f, .36f, .72f), false),
            ["WaterOrb"] = (new Color(.25f, .68f, 1), true),
            ["WaterRobe2"] = (new Color(.2f, .25f, .66f), false),
            ["WaterOrb2"] = (new Color(.42f, .55f, 1), true),
        };

        /// <summary>
        /// Elemento elegido para cada puesto: [0] = tú (entrenamiento y duelo) o J1; [1] = J2 en el duelo local.
        /// El rival de la computadora es siempre de fuego.
        /// </summary>
        public static readonly Element[] ChosenElements = { Element.Fire, Element.Fire };
        /// <summary>Trío de hechizos elegido para cada puesto ([0] tú o J1, [1] J2 en el duelo local); nulo = el recomendado de su clase.</summary>
        public static readonly int[][] ChosenTrios = { null, null };
        /// <summary>Materiales de Viento y Rayo (copias de los de piedra y fuego con su color, para no necesitar archivos nuevos).</summary>
        static Material windRobe, windGlow, windRobe2, windGlow2, boltRobe, boltGlow, boltRobe2, boltGlow2;
        static Material earthRobe, earthGlow, earthRobe2, earthGlow2, natureRobe, natureGlow, natureRobe2, natureGlow2, shadowRobe, shadowGlow, shadowRobe2, shadowGlow2;

        public static ArenaMode Mode { get; private set; }
        /// <summary>Raíz de la arena actual y contenedor de objetos temporales (proyectiles, efectos, sonido).</summary>
        public static GameObject Root { get; private set; }
        public static Transform Runtime { get; private set; }
        /// <summary>Mago de la persona que juega.</summary>
        public static Wizard Player { get; private set; }
        /// <summary>Mago controlado por la computadora (solo en el duelo).</summary>
        public static Wizard Rival { get; private set; }
        public static readonly List<Wizard> Wizards = new List<Wizard>();
        public static ArenaSession Session { get; private set; }
        /// <summary>Mostrar el menú de modos al pulsar Play.</summary>
        public static bool ShowMenuOnStart = true;

        static bool hooked;

        // Con "Enter Play Mode Options" activado (sin recarga de dominio) los estáticos
        // sobreviven entre partidas; aquí se limpian al entrar en Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            if (hooked) SceneManager.sceneLoaded -= OnSceneLoaded;
            hooked = false;
            Root = null; Runtime = null; Player = null; Rival = null; Session = null;
            Wizards.Clear();
            MagicProjectile.Active.Clear();
            EmberSeal.Active.Clear();
            IceWall.Active.Clear();
            WaterPuddle.Active.Clear();
            ChosenElements[0] = ChosenElements[1] = Element.Fire;
            ChosenTrios[0] = ChosenTrios[1] = null;
            BattleRoster.Reset();
            ArenaMaps.Reset();
            ShowMenuOnStart = true;
            ArenaSession.MenuPadOnly = null;
            LocalPlayers.Reset();
            ArenaAssets.Forget();
            Fx.Reset();
            ArenaAudio.Reset();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartArena()
        {
            // AfterSceneLoad solo se ejecuta una vez; sceneLoaded cubre recargas posteriores.
            if (!hooked) { SceneManager.sceneLoaded += OnSceneLoaded; hooked = true; }
            GameSettings.EnsureLoaded(); // volumen, temblor y dificultad guardados
            BuildIfNeeded(SceneManager.GetActiveScene());
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => BuildIfNeeded(scene);

        static void BuildIfNeeded(Scene scene)
        {
            if ((scene.name == "SampleScene" || scene.name == "MagicArena") && !Object.FindAnyObjectByType<Wizard>())
            {
                Build(ArenaMode.Training);
                if (ShowMenuOnStart) Session.OpenMenu();
            }
        }

        public static void Restart() => Restart(Mode);

        /// <summary>Reinicio completo: destruye la arena actual y la vuelve a crear en el modo indicado.</summary>
        public static void Restart(ArenaMode mode)
        {
            Time.timeScale = 1;
            AudioListener.pause = false;
            if (Root)
            {
                Root.SetActive(false); // las búsquedas ya no la encuentran este fotograma
                Dispose(Root);
            }
            // Los hechizos de la arena anterior se destruyen con ella; sus listas se vacían ya.
            MagicProjectile.Active.Clear();
            EmberSeal.Active.Clear();
            IceWall.Active.Clear();
            WaterPuddle.Active.Clear();
            Fx.Reset();
            ArenaAudio.Reset();
            Build(mode);
        }

        public static void Dispose(Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) Object.Destroy(obj); else Object.DestroyImmediate(obj);
        }

        /// <summary>Carga (o crea) los materiales compartidos; el editor lo usa antes de construir los prefabs de las arenas.</summary>
        public static void EnsureMaterials() => Materials();

        static void Materials()
        {
            var assets = ArenaAssets.Load();
            foreach (var spec in MaterialSpecs)
            {
                var field = typeof(ArenaWorld).GetField(spec.Key, BindingFlags.Public | BindingFlags.Static);
                var saved = assets ? typeof(ArenaAssets).GetField(spec.Key).GetValue(assets) as Material : null;
                var current = field.GetValue(null) as Material;
                if (saved) field.SetValue(null, saved);
                else if (!current) field.SetValue(null, Mat(spec.Value.color, spec.Value.glow));
            }
            WizardLook.Player.RobeMaterial = Robe;
            WizardLook.Player.FlameMaterial = Fire;
            WizardLook.Rival.RobeMaterial = RivalRobe;
            WizardLook.Rival.FlameMaterial = RivalFire;
            WizardLook.Sentinel.RobeMaterial = Robe;
            WizardLook.Sentinel.FlameMaterial = Red;
            WizardLook.IcePlayer.RobeMaterial = IceRobe;
            WizardLook.IcePlayer.FlameMaterial = IceCrystal;
            WizardLook.IceRival.RobeMaterial = IceRobe2;
            WizardLook.IceRival.FlameMaterial = IceCrystal2;
            // El cinturón marca al jugador en los magos de hielo (dorado = tú o J1, violeta = J2).
            WizardLook.IcePlayer.BeltMaterial = Gold;
            WizardLook.IceRival.BeltMaterial = RivalRobe;
            WizardLook.WaterPlayer.RobeMaterial = WaterRobe;
            WizardLook.WaterPlayer.FlameMaterial = WaterOrb;
            WizardLook.WaterRival.RobeMaterial = WaterRobe2;
            WizardLook.WaterRival.FlameMaterial = WaterOrb2;
            WizardLook.WaterPlayer.BeltMaterial = Gold;
            WizardLook.WaterRival.BeltMaterial = RivalRobe;
            Material Tint(ref Material cache, Material source, Color c, bool glow)
            {
                if (cache) return cache;
                cache = new Material(source) { name = "Mago " + c, color = c };
                if (glow) cache.SetColor("_EmissionColor", c * 1.4f);
                return cache;
            }
            void Dress(WizardLook look, ref Material robe, ref Material glow)
            {
                look.RobeMaterial = Tint(ref robe, Stone, look.Robe, false);
                look.FlameMaterial = Tint(ref glow, Fire, look.Flame, true);
                look.BeltMaterial = look.FlameMaterial;
            }
            Dress(WizardLook.WindPlayer, ref windRobe, ref windGlow);
            Dress(WizardLook.WindRival, ref windRobe2, ref windGlow2);
            Dress(WizardLook.LightningPlayer, ref boltRobe, ref boltGlow);
            Dress(WizardLook.LightningRival, ref boltRobe2, ref boltGlow2);
            Dress(WizardLook.EarthPlayer, ref earthRobe, ref earthGlow);
            Dress(WizardLook.EarthRival, ref earthRobe2, ref earthGlow2);
            Dress(WizardLook.NaturePlayer, ref natureRobe, ref natureGlow);
            Dress(WizardLook.NatureRival, ref natureRobe2, ref natureGlow2);
            Dress(WizardLook.ShadowPlayer, ref shadowRobe, ref shadowGlow);
            Dress(WizardLook.ShadowRival, ref shadowRobe2, ref shadowGlow2);
            for (int i = 0; i < SlotBands.Length; i++)
            {
                if (SlotBands[i]) continue;
                Color c = BattleRoster.ColorOf(i);
                SlotBands[i] = new Material(Fire) { name = "Banda " + BattleRoster.Label(i), color = c };
                SlotBands[i].SetColor("_EmissionColor", c * 1.2f);
            }
        }

        /// <summary>Material de la banda de color de un lugar de la batalla (J1 a J6).</summary>
        public static Material SlotBand(int slot)
        {
            slot = Mathf.Clamp(slot, 0, SlotBands.Length - 1);
            if (!SlotBands[slot]) Materials();
            return SlotBands[slot];
        }

        public static GameObject Build() => Build(ArenaMode.Training);

        public static GameObject Build(ArenaMode mode)
        {
            Materials();
            Mode = mode;
            Wizards.Clear();
            Rival = null;
            bool drill = mode == ArenaMode.Training && Drill.Active;
            var root = new GameObject(mode == ArenaMode.Battle ? "MAGIC WARS - Batalla de magos" : mode == ArenaMode.LocalDuel ? "MAGIC WARS - Duelo local" : mode == ArenaMode.Duel ? "MAGIC WARS - Duelo de práctica"
                : drill ? (Drill.Mode == DrillMode.Academy ? "MAGIC WARS - Pruebas de la Academia" : "MAGIC WARS - Grimorio") : "MAGIC WARS - Patio de las brasas");
            Root = root;
            Runtime = new GameObject("Efectos y proyectiles").transform;
            Runtime.SetParent(root.transform);
            var arena = root.AddComponent<ArenaSession>();
            arena.Mode = mode;
            Session = arena;
            root.AddComponent<ArenaHud>();
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.fog = false;

            // Arena: la de la sala en la batalla, la elegida para el duelo de práctica y el Patio en los demás modos. Se reutiliza la
            // de la escena (editable sin Play) o se crea desde su prefab; su luz y su luz ambiente son las de la arena.
            var map = ArenaMaps.Build(mode == ArenaMode.Battle ? BattleRoster.Map : mode == ArenaMode.Duel ? DuelSetup.Map : ArenaMapId.Patio, root.transform);
            ApplyMapLighting(map, root.transform);

            Element first = ChosenElements[0], second = mode == ArenaMode.LocalDuel ? ChosenElements[1] : mode == ArenaMode.Duel ? DuelSetup.RivalElement : Element.Fire;
            string firstName = "Aprendiz de " + ElementSettings.Name(first).ToLowerInvariant();
            if (drill)
            {
                // Grimorio o Academia: la situación del ejercicio (con su equipo temporal) en lugar de los objetivos de siempre.
                Player = root.AddComponent<DrillDirector>().Build(root.transform);
            }
            else if (mode == ArenaMode.Training)
            {
                Player = SpawnWizard(root.transform, firstName, Spawn, Vector3.forward, WizardLook.For(first, false), Teams.Player, true, first);
                Player.Kit.Trio = ChosenTrios[0];
                Target(root.transform, new Vector3(-7, 0, 2), false);
                Target(root.transform, new Vector3(0, 0, 4), false);
                Target(root.transform, new Vector3(7, 0, 2), false);
                Target(root.transform, new Vector3(-7, 0, 6), true);
                Target(root.transform, new Vector3(7, 0, 6), true);
            }
            else if (mode == ArenaMode.Battle) BuildBattle(root.transform);
            else
            {
                Player = SpawnWizard(root.transform, firstName, DuelPlayerSpawn, Vector3.forward, WizardLook.For(first, false), Teams.Player, true, first);
                Rival = SpawnWizard(root.transform, "Rival de " + ElementSettings.Name(second).ToLowerInvariant() + " (IA)", DuelRivalSpawn, Vector3.back, WizardLook.For(second, true), Teams.Rival, false, second);
                Player.Kit.Trio = ChosenTrios[0];
                if (mode == ArenaMode.LocalDuel) Rival.Kit.Trio = ChosenTrios[1];
                else Rival.Kit.Trio = DuelSetup.RivalTrio == null ? null : (int[])DuelSetup.RivalTrio.Clone();
                if (mode == ArenaMode.LocalDuel)
                {
                    var ai = Rival.Brain;
                    ai.enabled = false;
                    Dispose(ai);
                    var input = Rival.gameObject.AddComponent<PlayerWizardInput>();
                    input.LocalSlot = 2;
                    Rival.Brain = input;
                    Rival.IsLocalPlayer = true;
                    Rival.name = "Jugador 2 · " + ElementSettings.Name(second);
                    ((PlayerWizardInput)Player.Brain).LocalSlot = 1;
                    Player.name = "Jugador 1 · " + ElementSettings.Name(first);
                }
                root.AddComponent<DuelMatch>();
            }

            var camera = Camera.main;
            if (!camera) camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 100;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.035f, .055f, .09f);
            if (!camera.GetComponent<AudioListener>() && !Object.FindAnyObjectByType<AudioListener>()) camera.gameObject.AddComponent<AudioListener>();
            var framing = camera.GetComponent<ArenaCamera>();
            if (!framing) framing = camera.gameObject.AddComponent<ArenaCamera>();
            framing.Frame(true);
            arena.Player = Player;
            return root;
        }

        /// <summary>
        /// Batalla de magos: un mago por cada lugar ocupado de la sala (personas y bots), cada uno en su propio bando.
        /// Los puntos de inicio se reparten por orden para que siempre queden separados.
        /// </summary>
        static void BuildBattle(Transform root)
        {
            Wizard keyboard = null, firstHuman = null;
            var homes = BattleHomes();
            for (int slot = 0; slot < BattleRoster.Size; slot++)
            {
                var place = BattleRoster.Slots[slot];
                if (!place.Taken) continue;
                Vector3 spawn = homes[slot].position, facing = homes[slot].facing;
                string element = ElementSettings.Name(place.Element);
                string name = BattleRoster.Label(slot) + " · " + (place.Human ? element + (place.Kind == SlotKind.Keyboard ? " (teclado y ratón)" : " (mando)") : "bot de " + element.ToLowerInvariant());
                var look = WizardLook.ForSlot(place.Element, slot, SlotBand(slot));
                if (BattleRoster.TeamMode) name += " · equipo " + BattleRoster.TeamTag(place.Team);
                var wizard = SpawnWizard(root, name, spawn, facing, look, BattleRoster.CombatTeam(slot), place.Human, place.Element);
                wizard.Kit.Trio = place.Trio;
                if (place.Human)
                {
                    ((PlayerWizardInput)wizard.Brain).BattleSlot = slot;
                    if (!firstHuman) firstHuman = wizard;
                    if (place.Kind == SlotKind.Keyboard) keyboard = wizard;
                }
            }
            Player = keyboard ? keyboard : firstHuman;
            root.gameObject.AddComponent<DuelMatch>();
        }

        /// <summary>
        /// Punto de inicio y orientación de cada lugar de la batalla en el mapa actual: por equipos, cada equipo en su lado
        /// (▲ al sur, ■ al norte); en individual, repartidos por orden para que siempre queden separados.
        /// </summary>
        public static (Vector3 position, Vector3 facing)[] BattleHomes()
        {
            var map = ArenaMaps.Def;
            var homes = new (Vector3, Vector3)[BattleRoster.Size];
            int order = 0;
            var teamOrder = new int[2];
            for (int slot = 0; slot < BattleRoster.Size; slot++)
            {
                var place = BattleRoster.Slots[slot];
                if (!place.Taken) continue;
                Vector3 spawn = BattleRoster.TeamMode
                    ? map.TeamSpawns[place.Team][teamOrder[place.Team]++ % map.TeamSpawns[place.Team].Length]
                    : map.Spawns[order++ % map.Spawns.Length];
                Vector3 facing = -new Vector3(spawn.x, 0, spawn.z);
                homes[slot] = (spawn, facing.sqrMagnitude > .01f ? facing.normalized : Vector3.forward);
            }
            return homes;
        }

        /// <summary>
        /// Cambia la arena entre dos rondas (copa con arenas alternas): limpia hechizos y efectos, construye el nuevo mapa
        /// y mueve el punto de inicio de cada mago. Los magos (con su clase, hechizos, equipo y dispositivo) son los mismos.
        /// </summary>
        public static void SwapMap(ArenaMapId id)
        {
            if (!Root || ArenaMaps.Current == id && ArenaMaps.Root && ArenaMaps.Root.activeSelf) return;
            DuelMatch.ClearCombat(false);
            Fx.ClearTransient();
            ApplyMapLighting(ArenaMaps.Build(id, Root.transform), Root.transform);
            var homes = BattleHomes();
            foreach (var wizard in Wizards)
            {
                if (!wizard || wizard.Slot < 0) continue;
                wizard.HomePosition = homes[wizard.Slot].position;
                wizard.HomeFacing = homes[wizard.Slot].facing;
            }
        }

        /// <summary>
        /// Luz de la arena: la luz direccional que trae el mapa (editable en su prefab o en la escena) y su luz ambiente. Solo si el mapa
        /// no trae luz se crea la de siempre. Las demás luces direccionales de la escena que no son de una arena se apagan.
        /// </summary>
        static void ApplyMapLighting(GameObject map, Transform root)
        {
            var view = map ? map.GetComponent<ArenaMapView>() : null;
            RenderSettings.ambientLight = view ? view.Ambient : new Color(.53f, .58f, .68f);
            Light own = null;
            if (map) foreach (var l in map.GetComponentsInChildren<Light>(true)) if (l.type == LightType.Directional) { own = l; break; }
            foreach (var light in Object.FindObjectsByType<Light>())
                if (light.type == LightType.Directional && light != own && !light.GetComponentInParent<ArenaMapView>() && light.name != "Luz de la academia") light.gameObject.SetActive(false);
            var made = root.Find("Luz de la academia");
            if (own) { if (made) Dispose(made.gameObject); return; }
            if (made) return;
            var sun = new GameObject("Luz de la academia").AddComponent<Light>();
            sun.transform.SetParent(root);
            sun.type = LightType.Directional;
            sun.intensity = 1.7f;
            sun.color = new Color(1, .87f, .71f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(48, -35, 0);
        }

        /// <summary>Crea un mago. Las reglas son las mismas para todos; cambian el aspecto, el bando y quién lo controla.</summary>
        public static Wizard SpawnWizard(Transform root, string name, Vector3 position, Vector3 facing, WizardLook look, int team, bool human, Element element)
        {
            bool ice = element == Element.Ice, water = element == Element.Water, wind = element == Element.Wind, bolt = element == Element.Lightning;
            bool earth = element == Element.Earth, nature = element == Element.Nature, shadow = element == Element.Shadow;
            var obj = new GameObject(name);
            obj.transform.SetParent(root);
            obj.transform.position = position;
            obj.transform.rotation = Quaternion.LookRotation(facing);
            var controller = obj.AddComponent<CharacterController>();
            controller.center = new Vector3(0, .85f, 0);
            controller.height = 1.7f;
            controller.radius = Wizard.BodyRadius;
            controller.stepOffset = .25f;
            controller.skinWidth = .03f;
            // Sin mínimo: con muchos fotogramas por segundo, los arranques lentos sobre el hielo son pasos de menos de 1 mm
            // y el valor por defecto (0,001 m) los descartaría.
            controller.minMoveDistance = 0;
            var wizard = obj.AddComponent<Wizard>();
            wizard.Look = look;
            wizard.Team = team;
            wizard.IsLocalPlayer = human;
            wizard.Body = new GameObject("Modelo del mago").transform;
            wizard.Body.SetParent(obj.transform, false);
            // Guardián (dirección artística 04) si la clase ya lo tiene; si no, el mago de siempre.
            if (!Guardians.Build(element, wizard.Body, look.BandMaterial, look.FlameMaterial))
            {
            Cone("Túnica", .51f, .22f, .95f, new Vector3(0, .18f, 0), look.RobeMaterial, wizard.Body);
            Shape("Cabeza", PrimitiveType.Sphere, new Vector3(0, 1.27f, 0), Vector3.one * .46f, Skin, wizard.Body, false);
            // Viento: ala muy ancha. Rayo: ala normal, pero con puntas en zigzag arriba.
            // Sombra: capucha redonda en lugar de sombrero puntiagudo (silueta sin pico). Tierra: sombrero bajo y ancho.
            if (shadow)
            {
                Shape("Capucha", PrimitiveType.Sphere, new Vector3(0, 1.38f, -.04f), new Vector3(.66f, .62f, .7f), look.RobeMaterial, wizard.Body, false);
                Shape("Pico de la capucha", PrimitiveType.Sphere, new Vector3(0, 1.5f, -.3f), new Vector3(.3f, .3f, .36f), look.RobeMaterial, wizard.Body, false);
            }
            else
            {
                Shape("Ala del sombrero", PrimitiveType.Cylinder, new Vector3(0, 1.52f, 0), wind ? new Vector3(1.38f, .045f, 1.38f) : earth ? new Vector3(1.2f, .09f, 1.2f) : new Vector3(1.02f, .055f, 1.02f), look.RobeMaterial, wizard.Body, false);
                Cone("Sombrero", earth ? .42f : .38f, earth ? .2f : 0, earth ? .38f : .8f, new Vector3(0, 1.55f, 0), look.RobeMaterial, wizard.Body);
            }
            // Batalla de magos: banda del color del jugador en el sombrero (se ve desde arriba aunque todos sean del mismo elemento).
            if (look.BandMaterial) Shape("Banda del jugador", PrimitiveType.Cylinder, new Vector3(0, shadow ? 1.12f : 1.6f, 0), shadow ? new Vector3(.7f, .05f, .7f) : new Vector3(.86f, .05f, .86f), look.BandMaterial, wizard.Body, false);
            Shape("Cinturón", PrimitiveType.Cylinder, new Vector3(0, .66f, 0), new Vector3(.78f, .055f, .78f), look.BeltMaterial ? look.BeltMaterial : Gold, wizard.Body, false);
            Shape("Bastón", PrimitiveType.Cylinder, new Vector3(.48f, .76f, .3f), new Vector3(.07f, .65f, .07f), ice || water || wind || bolt || earth || nature || shadow ? Stone : Gold, wizard.Body, false);
            // El tamaño del ascua lo anima Wizard (crece cuando el mago avisa de un ataque). En el hielo es un cristal.
            var ember = Shape("Ascua del bastón", ice ? PrimitiveType.Cube : PrimitiveType.Sphere, new Vector3(.48f, 1.48f, .3f), Vector3.one * .24f, look.FlameMaterial, wizard.Body, false);
            if (ice)
            {
                ember.transform.localRotation = Quaternion.Euler(45, 0, 45);
                // Cuello de escarcha y cristales en el sombrero: se reconoce el hielo de un vistazo.
                Shape("Cuello de escarcha", PrimitiveType.Cylinder, new Vector3(0, 1.04f, 0), new Vector3(.62f, .05f, .62f), look.FlameMaterial, wizard.Body, false);
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 120 * Mathf.Deg2Rad;
                    var crystal = Shape("Cristal del sombrero", PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * .3f, 1.62f, Mathf.Sin(a) * .3f), new Vector3(.09f, .2f, .09f), look.FlameMaterial, wizard.Body, false);
                    crystal.transform.localRotation = Quaternion.Euler(Mathf.Sin(a) * 20, 0, -Mathf.Cos(a) * 20);
                }
            }
            if (water)
            {
                // Agua: orbe que flota sobre el bastón, cuello de olas y gotas en el sombrero (redondo, no facetado como el hielo).
                Shape("Cuello de agua", PrimitiveType.Sphere, new Vector3(0, 1.05f, 0), new Vector3(.66f, .1f, .66f), look.FlameMaterial, wizard.Body, false);
                for (int i = 0; i < 3; i++)
                {
                    float a = (i * 120 + 60) * Mathf.Deg2Rad;
                    Shape("Gota del sombrero", PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * .27f, 1.6f, Mathf.Sin(a) * .27f), new Vector3(.1f, .14f, .1f), look.FlameMaterial, wizard.Body, false);
                }
            }
            if (wind)
            {
                // Viento: aspas que giran sobre el bastón y una bufanda larga que ondea hacia atrás.
                var fan = new GameObject("Aspas del bastón").transform;
                fan.SetParent(wizard.Body, false);
                fan.localPosition = new Vector3(.48f, 1.62f, .3f);
                for (int i = 0; i < 3; i++)
                {
                    var blade = Shape("Aspa", PrimitiveType.Cube, Vector3.zero, new Vector3(.5f, .03f, .1f), look.FlameMaterial, fan, false);
                    blade.transform.localRotation = Quaternion.Euler(0, i * 120, 0);
                    blade.transform.localPosition = blade.transform.localRotation * new Vector3(.22f, 0, 0);
                }
                fan.gameObject.AddComponent<Spinner>().Speed = 520;
                for (int i = 0; i < 2; i++)
                {
                    var scarf = Shape("Bufanda", PrimitiveType.Cube, new Vector3((i == 0 ? -.13f : .13f), 1.0f, -.45f), new Vector3(.12f, .04f, .7f), look.FlameMaterial, wizard.Body, false);
                    scarf.transform.localRotation = Quaternion.Euler(18 + i * 8, i == 0 ? -12 : 12, 0);
                }
            }
            if (bolt)
            {
                // Rayo: puntas en zigzag en el sombrero, pararrayos con anillo y hombreras angulosas.
                for (int i = 0; i < 3; i++)
                {
                    float a = (i * 120 + 30) * Mathf.Deg2Rad;
                    var spike = Shape("Punta del sombrero", PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * .2f, 1.95f, Mathf.Sin(a) * .2f), new Vector3(.06f, .34f, .06f), look.FlameMaterial, wizard.Body, false);
                    spike.transform.localRotation = Quaternion.Euler(Mathf.Sin(a) * 35, 0, -Mathf.Cos(a) * 35);
                }
                Shape("Pararrayos", PrimitiveType.Cylinder, new Vector3(.48f, 1.78f, .3f), new Vector3(.035f, .2f, .035f), look.FlameMaterial, wizard.Body, false);
                Shape("Anillo del pararrayos", PrimitiveType.Cylinder, new Vector3(.48f, 1.7f, .3f), new Vector3(.32f, .015f, .32f), look.FlameMaterial, wizard.Body, false);
                for (int i = 0; i < 2; i++)
                {
                    var pad = Shape("Hombrera", PrimitiveType.Cube, new Vector3(i == 0 ? -.3f : .3f, 1.02f, 0), new Vector3(.2f, .1f, .26f), look.FlameMaterial, wizard.Body, false);
                    pad.transform.localRotation = Quaternion.Euler(0, 0, i == 0 ? 25 : -25);
                }
            }
            if (earth)
            {
                // Tierra: hombreras de roca cuadradas, piedras en el ala y un canto rodado sobre el bastón.
                for (int i = 0; i < 2; i++)
                    Shape("Hombrera de roca", PrimitiveType.Cube, new Vector3(i == 0 ? -.34f : .34f, 1.0f, 0), new Vector3(.3f, .24f, .34f), SpellMats.Rock, wizard.Body, false);
                for (int i = 0; i < 4; i++)
                {
                    float a = (i * 90 + 45) * Mathf.Deg2Rad;
                    var stone = Shape("Piedra del ala", PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * .48f, 1.6f, Mathf.Sin(a) * .48f), new Vector3(.16f, .14f, .16f), SpellMats.Rock, wizard.Body, false);
                    stone.transform.localRotation = Quaternion.Euler(0, i * 90 + 45, 0);
                }
                var boulder = Shape("Canto del bastón", PrimitiveType.Cube, new Vector3(.48f, 1.72f, .3f), Vector3.one * .26f, SpellMats.Rock, wizard.Body, false);
                boulder.transform.localRotation = Quaternion.Euler(20, 35, 15);
            }
            if (nature)
            {
                // Naturaleza: corona de hojas alrededor del ala, enredadera en el bastón y una flor encima.
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 60 * Mathf.Deg2Rad;
                    var leaf = Shape("Hoja del ala", PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * .58f, 1.55f, Mathf.Sin(a) * .58f), new Vector3(.34f, .03f, .14f), SpellMats.Vine, wizard.Body, false);
                    leaf.transform.localRotation = Quaternion.Euler(0, -i * 60, -18);
                }
                for (int i = 0; i < 3; i++)
                {
                    var vine = Shape("Enredadera", PrimitiveType.Cube, new Vector3(.48f, .55f + i * .32f, .3f), new Vector3(.13f, .05f, .13f), SpellMats.Vine, wizard.Body, false);
                    vine.transform.localRotation = Quaternion.Euler(0, i * 50, 0);
                }
                Shape("Flor del bastón", PrimitiveType.Sphere, new Vector3(.48f, 1.66f, .3f), new Vector3(.3f, .14f, .3f), SpellMats.Flower, wizard.Body, false);
            }
            if (shadow)
            {
                // Sombra: capa larga hacia atrás y un anillo que flota sobre el bastón.
                var cloak = Shape("Capa", PrimitiveType.Cube, new Vector3(0, .55f, -.36f), new Vector3(.62f, 1.0f, .08f), look.RobeMaterial, wizard.Body, false);
                cloak.transform.localRotation = Quaternion.Euler(-14, 0, 0);
                var halo = new GameObject("Anillo del bastón").transform;
                halo.SetParent(wizard.Body, false);
                halo.localPosition = new Vector3(.48f, 1.7f, .3f);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 60 * Mathf.Deg2Rad;
                    Shape("Fragmento", PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * .2f, 0, Mathf.Sin(a) * .2f), Vector3.one * .06f, look.FlameMaterial, halo, false);
                }
                halo.gameObject.AddComponent<Spinner>().Speed = -200;
            }
            }
            wizard.Kit = ice ? obj.AddComponent<IceSpells>() : water ? obj.AddComponent<WaterSpells>() : wind ? obj.AddComponent<WindSpells>()
                : bolt ? obj.AddComponent<LightningSpells>() : earth ? obj.AddComponent<EarthSpells>() : nature ? obj.AddComponent<NatureSpells>()
                : shadow ? obj.AddComponent<ShadowSpells>() : obj.AddComponent<FireSpells>();
            wizard.Kit.Settings = ElementSettings.Current;
            if (human) wizard.Brain = obj.AddComponent<PlayerWizardInput>();
            else
            {
                var ai = obj.AddComponent<DuelAI>();
                ai.Settings = DuelAISettings.Load();
                wizard.Brain = ai;
            }
            wizard.HomePosition = position;
            wizard.HomeFacing = facing;
            wizard.ResetForRound(position, facing);
            Wizards.Add(wizard);
            return wizard;
        }

        static void Target(Transform root, Vector3 position, bool hostile) => MakeTarget(root, position, hostile);

        /// <summary>Objetivo de práctica (muñeco quieto) o centinela que dispara.</summary>
        public static PracticeTarget MakeTarget(Transform root, Vector3 position, bool hostile)
        {
            var obj = new GameObject(hostile ? "Centinela de práctica" : "Objetivo de práctica");
            obj.transform.SetParent(root);
            obj.transform.position = position;
            var collider = obj.AddComponent<CapsuleCollider>();
            collider.center = Vector3.up * .85f;
            collider.height = 1.7f;
            collider.radius = .5f;
            var target = obj.AddComponent<PracticeTarget>();
            target.Hostile = hostile;
            target.Visual = new GameObject("Modelo").transform;
            target.Visual.SetParent(obj.transform, false);
            Shape("Pedestal", PrimitiveType.Cylinder, Vector3.up * .14f, new Vector3(1.3f, .14f, 1.3f), Gold, target.Visual, false);
            Shape("Cuerpo", PrimitiveType.Capsule, Vector3.up * .9f, new Vector3(.7f, .6f, .7f), hostile ? Robe : Stone, target.Visual, false);
            target.Core = Shape("Núcleo", PrimitiveType.Sphere, new Vector3(0, 1.35f, -.32f), Vector3.one * .3f, hostile ? Red : Teal, target.Visual, false).transform;
            return target;
        }

        public static Material Mat(Color color, bool glow = false)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            var material = new Material(shader);
            ConfigureLit(material, color, glow);
            return material;
        }

        /// <summary>Configura un material iluminado de URP (también lo usa el generador de recursos).</summary>
        public static void ConfigureLit(Material material, Color color, bool glow)
        {
            material.color = color;
            material.SetFloat("_Smoothness", .22f);
            if (glow)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 1.5f);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else material.DisableKeyword("_EMISSION");
        }

        public static GameObject Shape(string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, Transform parent, bool solid = true)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            var collider = obj.GetComponent<Collider>();
            if (!solid && collider) collider.enabled = false;
            return obj;
        }

        static void Cone(string name, float bottom, float top, float height, Vector3 position, Material material, Transform parent)
        {
            const int sides = 20;
            var vertices = new Vector3[sides * 2 + 2];
            var triangles = new int[sides * 12];
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides;
                vertices[i] = new Vector3(Mathf.Cos(a) * bottom, 0, Mathf.Sin(a) * bottom);
                vertices[i + sides] = new Vector3(Mathf.Cos(a) * top, height, Mathf.Sin(a) * top);
                int j = (i + 1) % sides, t = i * 12;
                int[] face = { i, i + sides, j, j, i + sides, j + sides, sides * 2, i, j, sides * 2 + 1, j + sides, i + sides };
                for (int k = 0; k < 12; k++) triangles[t + k] = face[k];
            }
            vertices[sides * 2 + 1] = Vector3.up * height;
            var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            obj.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }

}
