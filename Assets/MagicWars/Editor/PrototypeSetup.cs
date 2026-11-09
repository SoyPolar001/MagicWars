using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MagicWars.Editor
{
    public static class PrototypeSetup
    {
        [MenuItem("Magic Wars/Crear escena de práctica")]
        public static void CreateScene()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // The runtime initializer builds the arena on Play. Keep source and setup in one place.
            new GameObject("Arena - pulsa Play para comenzar");
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/MagicArena.unity");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/MagicArena.unity", true) };
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Magic Wars/Validar y preparar prototipo")]
        public static void ValidateAndPrepare()
        {
            if (Application.isPlaying) throw new Exception("Detén Play antes de validar el prototipo.");
            try
            {
                // Compila los shaders antes de capturar (si no, la primera imagen sale con materiales provisionales).
                ShaderUtil.allowAsyncCompilation = false;
                passes.Clear();
                var assets = ArenaAssetBuilder.Generate();
                Require(assets && assets.Complete, "Materials and textures saved as project assets");
                CreateScene();
                ArenaWorld.ChosenElements[0] = ArenaWorld.ChosenElements[1] = Element.Fire;
                ValidateTraining(assets);
                ValidateDuel();

                Directory.CreateDirectory("PrototypeChecks");
                Capture(1280, 720, "PrototypeChecks/arena-duelo-1280x720.png");
                // Muro de hielo, charco y los demás hechizos retirados en la etapa de ataque: sus sistemas siguen en el código y se siguen
                // validando con las listas antiguas (solo aquí); el juego usa las nuevas, que comprueba ValidateAttackCatalog.
                SpellBook.Legacy = true;
                try
                {
                    ValidateIce();
                    ValidateSelections();
                    ValidateSettings();
                    ValidateWater();
                }
                finally { SpellBook.Legacy = false; }
                ValidateAttackCatalog();
                ArenaWorld.ChosenElements[0] = ArenaWorld.ChosenElements[1] = Element.Fire;
                ArenaWorld.Restart(ArenaMode.Training);
                foreach (var (width, height) in new[] { (1280, 720), (1920, 1080), (1024, 768), (2560, 1080), (720, 1280) })
                    Capture(width, height, $"PrototypeChecks/arena-{width}x{height}.png");
                File.Copy("PrototypeChecks/arena-1280x720.png", "PrototypeChecks/arena-preview.png", true);
                File.WriteAllText("PrototypeChecks/results.txt", string.Join("\n", passes) + "\nRESULT: PASS\n");
                EditorSceneManager.OpenScene("Assets/Scenes/MagicArena.unity");
                Debug.Log("MAGIC_WARS_VALIDATION_PASSED");
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                else throw;
            }
        }

        static readonly System.Collections.Generic.List<string> passes = new System.Collections.Generic.List<string>();

        static void ValidateTraining(ArenaAssets assets)
        {
            ArenaWorld.Restart(ArenaMode.Training);
            Physics.SyncTransforms();
            var player = ArenaWorld.Player;
            var motor = player.GetComponent<CharacterController>();
            var targets = UnityEngine.Object.FindObjectsByType<PracticeTarget>();
            Require(player && player.Health == Wizard.MaxHealth, "Player starts with 200 HP");
            Require(player.Brain is PlayerWizardInput, "Player wizard is driven by keyboard and mouse input");
            Require(targets.Length == 5, "Five practice targets created");
            Require(Camera.main && Camera.main.orthographic, "Orthographic arena camera created");
            Require(ArenaWorld.Stone == assets.Stone && ArenaWorld.Fire == assets.Fire && Fx.Solid == assets.FxSolid, "Arena uses the saved materials");

            var target = Array.Find(targets, t => !t.Hostile && Mathf.Abs(t.transform.position.x) < .1f);
            var projectile = MagicProjectile.Launch(new Vector3(0, .85f, 2), Vector3.forward, false);
            projectile.Simulate(.15f);
            Require(target.Health == 100 - ElementSettings.Fire.DanoBola, "Fireball collision deals 35 damage");

            var own = MagicProjectile.Launch(player.transform.position + Vector3.up * ArenaWorld.ShotHeight, Vector3.forward, false, motor, .75f);
            own.Simulate(.6f);
            Require(target.Health == 100 - 2 * ElementSettings.Fire.DanoBola, "Fireball leaves the caster's body and reaches the target");

            target.TakeDamage(target.Health);
            Require(!target.Alive && !target.GetComponent<Collider>().enabled, "Defeated target disables collision");

            var protectedTarget = Array.Find(targets, t => !t.Hostile && t.transform.position.x < -6);
            Vector3 originalPosition = protectedTarget.transform.position;
            protectedTarget.transform.position = new Vector3(-4, 0, 2);
            Physics.SyncTransforms();
            var blocked = MagicProjectile.Launch(new Vector3(-4, .85f, -4), Vector3.forward, false);
            blocked.Simulate(.4f);
            Require(protectedTarget.Health == 100, "Cover absorbs fireball");
            var hugging = MagicProjectile.Launch(new Vector3(-4, .85f, -2.0f), Vector3.forward, false, null, .75f);
            Require(!hugging && protectedTarget.Health == 100, "Fireball fired while hugging a column does not pass through it");

            protectedTarget.transform.position = new Vector3(-4, 0, -2.05f);
            Physics.SyncTransforms();
            EmberSeal.Detonate(new Vector3(-4, 0, -.3f));
            Require(protectedTarget.Health == 100, "Column blocks the ember seal");
            protectedTarget.transform.position = originalPosition;

            var right = Array.Find(targets, t => !t.Hostile && t.transform.position.x > 6);
            Vector3 spawn = player.transform.position;
            player.Teleport(right.transform.position + new Vector3(0, 0, -.8f));
            Physics.SyncTransforms();
            int sealHits = EmberSeal.Detonate(right.transform.position + new Vector3(0, 0, -1.6f));
            Require(sealHits == 1 && right.Health == 100 - EmberSeal.Damage && player.Health == Wizard.MaxHealth, "Seal reaches targets even with the wizard in between, and never hurts its caster");
            player.Teleport(spawn);
            Physics.SyncTransforms();

            Require(player.TakeDamage(25) && player.Health == 175, "Hostile damage removes health");
            player.TakeDamage(25);
            Require(player.Health == 175, "Brief hit protection prevents stacked damage");

            var hostile = MagicProjectile.Launch(spawn + new Vector3(0, .85f, 3), Vector3.back, true);
            hostile.Simulate(.6f);
            Require(!hostile, "Hostile shot stops on the wizard");
            player.BeginDash(Vector3.right);
            var dodged = MagicProjectile.Launch(spawn + new Vector3(0, .85f, 3), Vector3.back, true);
            dodged.Simulate(.6f);
            Require(dodged && !dodged.Spent && dodged.transform.position.z < spawn.z - .5f, "Dodge lets hostile shots pass through");
            UnityEngine.Object.DestroyImmediate(dodged.gameObject);

            var oldRoot = ArenaWorld.Root;
            ArenaWorld.Restart();
            var freshPlayers = UnityEngine.Object.FindObjectsByType<Wizard>();
            var freshTargets = UnityEngine.Object.FindObjectsByType<PracticeTarget>();
            Require(!oldRoot && freshPlayers.Length == 1 && freshPlayers[0].Health == Wizard.MaxHealth, "Restart creates a fresh wizard");
            Require(freshTargets.Length == 5 && Array.TrueForAll(freshTargets, t => t.Alive), "Restart restores all targets");
            Require(UnityEngine.Object.FindObjectsByType<Camera>().Length == 1, "Restart reuses a single camera");
        }

        static void ValidateDuel()
        {
            ArenaWorld.Restart(ArenaMode.Duel);
            Physics.SyncTransforms();
            var player = ArenaWorld.Player;
            var rival = ArenaWorld.Rival;
            var match = ArenaWorld.Root.GetComponent<DuelMatch>();
            Require(ArenaWorld.Wizards.Count == 2 && player && rival && player.Team != rival.Team, "Duel has two wizards on opposite teams");
            Require(rival.Brain is DuelAI && player.Brain is PlayerWizardInput && !rival.IsLocalPlayer, "Rival is driven by the AI, player by input");
            Require(UnityEngine.Object.FindObjectsByType<PracticeTarget>().Length == 0 && match, "Duel arena has no practice targets and has round rules");
            Require(rival.Look.RobeMaterial != player.Look.RobeMaterial && rival.Look.Hud != player.Look.Hud, "Rival has its own colours");
            Require(player.Health == Wizard.MaxHealth && rival.Health == Wizard.MaxHealth, "Both wizards start with the same health");

            Require(player.TryPrimary() && rival.TryPrimary() && player.PrimaryWait == rival.PrimaryWait && player.PrimaryWait == ElementSettings.Fire.RecargaBola, "Both wizards share the fireball cooldown");
            Require(player.TrySecondary() && rival.TrySecondary() && player.SecondaryWait == rival.SecondaryWait, "Both wizards share the seal cooldown");
            Require(player.TryDash(Vector3.right) && rival.TryDash(Vector3.left) && player.DashWait == rival.DashWait, "Both wizards share the dodge cooldown");
            DuelMatch.ClearCombat(false);
            Require(MagicProjectile.Active.Count == 0 && UnityEngine.Object.FindObjectsByType<MagicProjectile>().Length == 0 && EmberSeal.Active.Count == 0, "Clearing combat removes every projectile and seal");

            Place(player, ArenaWorld.DuelPlayerSpawn, rival, ArenaWorld.DuelRivalSpawn);
            Shoot(rival, player, 1f);
            Require(player.Health == Wizard.MaxHealth - ElementSettings.Fire.DanoBola, "Rival fireball hurts the player (35)");
            Shoot(player, rival, 1f);
            Require(rival.Health == Wizard.MaxHealth - ElementSettings.Fire.DanoBola, "Player fireball hurts the rival (35)");

            // Coberturas: una columna entre ambos bloquea los disparos de los dos.
            Place(player, new Vector3(-4, 0, -4), rival, new Vector3(-4, 0, 2));
            Shoot(rival, player, 1f);
            Shoot(player, rival, 1f);
            Require(player.Health == Wizard.MaxHealth && rival.Health == Wizard.MaxHealth, "Cover blocks fireballs from both wizards");
            Require(!DuelAI.HasLineOfSight(rival, rival.transform.position, player.transform.position), "AI sees that the column blocks its line of fire");

            // Esquiva: funciona igual para los dos.
            Place(player, ArenaWorld.DuelPlayerSpawn, rival, ArenaWorld.DuelRivalSpawn);
            rival.BeginDash(Vector3.right);
            var through = Shoot(player, rival, .8f);
            Require(rival.Health == Wizard.MaxHealth && through && !through.Spent && through.transform.position.z > rival.transform.position.z, "Rival dodge lets the player's fireball pass through");
            player.BeginDash(Vector3.left);
            var through2 = Shoot(rival, player, .8f);
            Require(player.Health == Wizard.MaxHealth && through2 && !through2.Spent && through2.transform.position.z < player.transform.position.z, "Player dodge lets the rival's fireball pass through");
            DuelMatch.ClearCombat(false);

            // Sellos: dañan al otro bando, nunca al que lo lanza.
            Place(player, new Vector3(0, 0, 0), rival, new Vector3(0, 0, 1.2f));
            EmberSeal.Detonate(new Vector3(0, 0, .6f), Teams.Rival);
            Require(player.Health == Wizard.MaxHealth - EmberSeal.Damage && rival.Health == Wizard.MaxHealth, "Rival seal hurts the player but not the rival");
            Place(player, new Vector3(0, 0, 0), rival, new Vector3(0, 0, 1.2f));
            EmberSeal.Detonate(new Vector3(0, 0, .6f), Teams.Player);
            Require(rival.Health == Wizard.MaxHealth - EmberSeal.Damage && player.Health == Wizard.MaxHealth, "Player seal hurts the rival but not the player");

            // Sin combate (cuenta atrás / fin de ronda): ni hechizos ni daño.
            player.CombatActive = false;
            Require(!player.TryPrimary() && !player.TakeDamage(25, Vector3.forward, Teams.Rival), "With combat disabled a wizard cannot cast or be hurt");
            player.CombatActive = true;

            // Repetir la ronda varias veces no duplica nada.
            match.Initialize();
            int baseChildren = -1;
            for (int i = 0; i < 3; i++)
            {
                Shoot(player, rival, .1f);
                Shoot(rival, player, .1f);
                EmberSeal.Cast(new Vector3(2, 0, 0), Teams.Rival, WizardLook.Rival);
                player.TakeDamage(40, Vector3.forward, Teams.Rival);
                match.RestartRound();
                int children = ArenaWorld.Runtime.childCount;
                if (baseChildren < 0) baseChildren = children;
                Require(MagicProjectile.Active.Count == 0 && UnityEngine.Object.FindObjectsByType<MagicProjectile>().Length == 0 &&
                        UnityEngine.Object.FindObjectsByType<EmberSeal>().Length == 0 && UnityEngine.Object.FindObjectsByType<Wizard>().Length == 2 &&
                        children == baseChildren && match.State == RoundState.Countdown,
                        $"Round reset {i + 1} clears spells and duplicates nothing");
                Require(player.Health == Wizard.MaxHealth && rival.Health == Wizard.MaxHealth &&
                        (player.transform.position - ArenaWorld.DuelPlayerSpawn).magnitude < .01f && (rival.transform.position - ArenaWorld.DuelRivalSpawn).magnitude < .01f &&
                        player.PrimaryWait == 0 && rival.SecondaryWait == 0, $"Round reset {i + 1} restores health, cooldowns and positions");
            }

            // La IA nunca se mueve más rápido que un mago.
            var ai = (DuelAI)rival.Brain;
            Place(player, ArenaWorld.DuelPlayerSpawn, rival, ArenaWorld.DuelRivalSpawn);
            float maxMove = 0;
            for (int i = 0; i < 30; i++) maxMove = Mathf.Max(maxMove, ai.Think(rival, .02f).Move.magnitude);
            Require(maxMove <= ai.Settings.Velocidad + .001f && ai.Settings.Velocidad <= 1, "AI movement input never exceeds the shared top speed");
        }

        // ---------- Hielo ----------

        static bool Near(float a, float b) => Mathf.Abs(a - b) < .001f;

        /// <summary>Mueve al mago con órdenes normales durante <paramref name="seconds"/> y devuelve la distancia recorrida.</summary>
        static float Walk(Wizard wizard, Vector3 direction, float seconds)
        {
            Vector3 start = wizard.transform.position;
            for (float t = 0; t < seconds; t += .02f)
            {
                wizard.Apply(new WizardCommand { Move = direction }, .02f);
                Physics.SyncTransforms();
            }
            Vector3 moved = wizard.transform.position - start;
            moved.y = 0;
            return moved.magnitude;
        }

        static IceWall StandingWall(Wizard caster, Vector3 point)
        {
            caster.SetTarget(point);
            var wall = IceWall.Cast(caster.TargetPoint, IceSpells.WallRotation(caster, caster.TargetPoint), caster);
            wall.Tick(ElementSettings.Ice.AvisoMuro + .01f);
            Physics.SyncTransforms();
            return wall;
        }

        static void ValidateIce()
        {
            var ice = ElementSettings.Ice;
            var fire = ElementSettings.Fire;
            ArenaWorld.ChosenElements[0] = Element.Ice;
            ArenaWorld.Restart(ArenaMode.Duel);
            Physics.SyncTransforms();
            var player = ArenaWorld.Player;
            var rival = ArenaWorld.Rival;
            var match = ArenaWorld.Root.GetComponent<DuelMatch>();
            Require(player.Element == Element.Ice && player.Kit is IceSpells && rival.Element == Element.Fire && rival.Kit is FireSpells && rival.Brain is DuelAI,
                "Duel: an ice player faces the fire AI rival");
            Require(player.Look.Element == Element.Ice && player.Look.RobeMaterial == ArenaWorld.IceRobe && player.Look.Marker != rival.Look.Marker, "Ice wizard has its light-blue look and its own marker");
            Require(player.Health == rival.Health && player.Team != rival.Team && player.SecondaryRange == ice.AlcanceMuro, "Ice and fire share health and teams; the wall has its own range");

            // Esquirla: menos daño que la bola de fuego y ralentiza.
            Place(player, ArenaWorld.DuelPlayerSpawn, rival, ArenaWorld.DuelRivalSpawn);
            Shoot(player, rival, 1f, ProjectileKind.IceShard);
            Require(rival.Health == Wizard.MaxHealth - ice.DanoEsquirla && ice.DanoEsquirla < fire.DanoBola, $"Ice shard deals less damage than a fireball ({ice.DanoEsquirla} vs {fire.DanoBola})");
            Require(rival.IsSlowed && Near(rival.SlowAmount, ice.Ralentizacion) && Near(rival.CurrentMaxSpeed, Wizard.MoveSpeed * (1 - ice.Ralentizacion)),
                $"Ice shard slows the target ({ice.Ralentizacion * 100:0} % for {ice.DuracionRalentizacion:0.0} s)");
            for (int i = 0; i < 5; i++) rival.ApplySlow(ice.Ralentizacion, ice.DuracionRalentizacion);
            Require(Near(rival.SlowAmount, ice.Ralentizacion) && rival.SlowRemaining <= ice.DuracionRalentizacion + .001f, "Repeated slows do not stack (strength or duration)");
            rival.ApplySlow(.95f, 3);
            Require(rival.SlowAmount <= ice.RalentizacionMaxima + .001f, "A slow never exceeds the cap");
            rival.ResetForRound(ArenaWorld.DuelRivalSpawn, Vector3.back);
            rival.ApplySlow(ice.Ralentizacion, ice.DuracionRalentizacion);
            rival.AdvanceStatus(ice.DuracionRalentizacion - .1f);
            bool stillSlow = rival.IsSlowed;
            rival.AdvanceStatus(.2f);
            Require(stillSlow && !rival.IsSlowed && Near(rival.CurrentMaxSpeed, Wizard.MoveSpeed), "Speed recovers fully when the slow ends");

            // La ralentización se nota en el movimiento real (con el mismo controlador de movimiento).
            Place(player, new Vector3(-7, 0, -6), rival, new Vector3(7, 0, -6));
            float normal = Walk(player, Vector3.forward, .6f);
            player.ResetForRound(new Vector3(-7, 0, -6), Vector3.forward);
            player.ApplySlow(ice.Ralentizacion, 5);
            float slowed = Walk(player, Vector3.forward, .6f);
            Require(slowed < normal * .75f && slowed > normal * .45f, $"Slowed wizard really walks slower ({slowed:0.00} m vs {normal:0.00} m)");
            Require(rival.Health == Wizard.MaxHealth && player.TakeDamage(1, Vector3.zero, Teams.Rival) && player.IsSlowed, "Damage does not cancel the slow");
            DuelMatch.ClearCombat(false);

            // Colocación del muro.
            Place(player, new Vector3(0, 0, -4), rival, new Vector3(0, 0, 3));
            var facing = Quaternion.LookRotation(Vector3.forward);
            Require(IceWall.CanPlace(new Vector3(0, 0, -1.5f), facing, out _), "Wall fits on open ground");
            Require(!IceWall.CanPlace(new Vector3(-4, 0, -1), facing, out string onColumn) && onColumn == "hay un obstáculo", "Wall cannot be placed on a column");
            Require(!IceWall.CanPlace(new Vector3(0, 0, 8.4f), facing, out string outside) && outside == "fuera de la arena" &&
                    !IceWall.CanPlace(new Vector3(10.2f, 0, 0), facing, out _), "Wall cannot be placed outside the arena");
            Require(!IceWall.CanPlace(rival.transform.position, facing, out string onWizard) && onWizard == "hay alguien en medio", "Wall cannot be placed on a character");
            Require(!IceWall.CanPlace(rival.transform.position + new Vector3(0, 0, -.75f), facing, out _), "Wall keeps a clearance around characters so nobody gets trapped");
            Require(!IceWall.CanPlace(new Vector3(-9, 0, -7), facing, out _), "Wall cannot be placed on a brazier");

            player.SetTarget(new Vector3(0, 0, 4.5f));
            Require(Near((player.TargetPoint - new Vector3(0, 0, -4)).magnitude, ice.AlcanceMuro), "Wall target is limited to its range (5 m)");
            player.SetTarget(new Vector3(0, 0, -3.8f));
            Require(Near((player.TargetPoint - new Vector3(0, 0, -4)).magnitude, ice.DistanciaMinimaMuro), "Wall never appears on top of its caster (minimum distance)");
            player.SetTarget(new Vector3(-4, 0, -1));
            Require(!player.TrySecondary() && player.SecondaryWait == 0 && IceWall.Active.Count == 0, "Invalid placement spends no cooldown and creates nothing");

            player.SetTarget(new Vector3(0, 0, -1.5f));
            Require(player.TrySecondary() && Near(player.SecondaryWait, ice.RecargaMuro) && IceWall.Active.Count == 1, $"Valid placement creates a wall and starts its cooldown ({ice.RecargaMuro:0} s)");
            var wall = IceWall.Active[0];
            Require(wall.State == IceWall.Phase.Warning && !wall.GetComponent<Collider>() && !wall.Alive, "Wall first shows a placement warning without blocking");
            wall.Tick(ice.AvisoMuro * .5f);
            Require(wall.State == IceWall.Phase.Warning, "Warning lasts its full time");
            wall.Tick(ice.AvisoMuro * .5f + .01f);
            Physics.SyncTransforms();
            Require(wall.State == IceWall.Phase.Standing && wall.Health == ice.VidaMuro && wall.GetComponent<BoxCollider>() && wall.GetComponent<BoxCollider>().enabled, $"Wall rises with {ice.VidaMuro} health after the warning");
            Require(!IceWall.CanPlace(new Vector3(.5f, 0, -1.5f), facing, out string onWall) && onWall == "ya hay un muro", "A wall cannot be placed on another wall");

            // Bloqueo de proyectiles de ambos lados y elementos.
            Shoot(rival, player, 1f);
            int afterFire = wall.Health;
            Require(player.Health == Wizard.MaxHealth && afterFire == ice.VidaMuro - Mathf.RoundToInt(fire.DanoBola * ice.MultiplicadorFuego),
                $"Wall blocks the rival's fireball and fire melts it ×{ice.MultiplicadorFuego:0.0} ({ice.VidaMuro - afterFire})");
            Shoot(player, rival, 1f, ProjectileKind.IceShard);
            int iceDamage = afterFire - wall.Health;
            Require(rival.Health == Wizard.MaxHealth && iceDamage == Mathf.RoundToInt(ice.DanoEsquirla * ice.MultiplicadorHielo),
                $"Wall blocks the player's own shard and ice barely damages it ({iceDamage})");
            Require(ice.VidaMuro - afterFire > iceDamage * 3, "Fire melts the wall much faster than ice");
            var sentinelShot = MagicProjectile.Launch(ProjectileKind.SentinelShot, rival.transform.position + Vector3.up * ArenaWorld.ShotHeight, Vector3.back, Teams.Practice, rival.Motor, .75f, WizardLook.Sentinel);
            sentinelShot.Simulate(1f);
            Require(player.Health == Wizard.MaxHealth && wall.Health == afterFire - iceDamage - MagicProjectile.HostileDamage, "Neutral shots hit the wall with normal damage");

            // Bloqueo de movimiento.
            player.ResetForRound(new Vector3(0, 0, -3), Vector3.forward);
            Physics.SyncTransforms();
            Walk(player, Vector3.forward, 1.2f);
            float face = wall.transform.position.z - ice.GrosorMuro * .5f;
            Require(player.transform.position.z < face - Wizard.BodyRadius + .08f, $"Wall blocks movement (stops at z {player.transform.position.z:0.00}, face at {face:0.00})");
            Require(Walk(player, Vector3.left, .4f) > .5f, "A wizard touching the wall can still walk away along it");

            // El sello: el muro protege a quien está detrás y el fuego lo derrite.
            player.ResetForRound(new Vector3(0, 0, -2.6f), Vector3.forward);
            Physics.SyncTransforms();
            int beforeSeal = wall.Health;
            EmberSeal.Detonate(new Vector3(0, 0, -.9f), Teams.Rival);
            Require(player.Health == Wizard.MaxHealth, "Wall shields a wizard from a seal on the other side");
            Require(wall.Health == Mathf.Max(0, beforeSeal - Mathf.RoundToInt(EmberSeal.Damage * ice.MultiplicadorFuego)) && wall.State == IceWall.Phase.Gone && wall.EndReason == "derretido",
                "The seal's fire melts the wall it touches");
            Require(IceWall.Active.Count == 0 && (!wall || !wall.GetComponent<BoxCollider>() || !wall.GetComponent<BoxCollider>().enabled), "A destroyed wall stops blocking at once");
            var through = Shoot(rival, player, .5f);
            Require(player.Health == Wizard.MaxHealth - fire.DanoBola, "After the wall is gone shots pass again");

            // Destrucción solo con bolas de fuego y caducidad.
            Place(player, new Vector3(0, 0, -4), rival, new Vector3(0, 0, 3));
            wall = StandingWall(player, new Vector3(0, 0, -1.5f));
            int fireballs = 0;
            while (wall.Alive && fireballs < 20) { Shoot(rival, player, 1f); fireballs++; }
            int expected = Mathf.CeilToInt(ice.VidaMuro / (fire.DanoBola * ice.MultiplicadorFuego));
            Require(!wall.Alive && fireballs == expected && player.Health == Wizard.MaxHealth, $"{expected} fireballs melt a full wall");
            Place(player, new Vector3(0, 0, -4), rival, new Vector3(0, 0, 3));
            wall = StandingWall(player, new Vector3(0, 0, -1.5f));
            int shards = 0;
            while (wall.Alive && shards < 60) { CombatRules.Hit(wall, ice.DanoEsquirla, Vector3.back, Teams.Rival, Element.Ice); shards++; }
            Require(shards > fireballs * 3, $"Ice needs many more hits than fire to break the wall ({shards} shards vs {fireballs} fireballs)");
            Place(player, new Vector3(0, 0, -4), rival, new Vector3(0, 0, 3));
            wall = StandingWall(player, new Vector3(0, 0, -1.5f));
            wall.Tick(ice.DuracionMuro - .05f);
            bool standing = wall.Alive;
            wall.Tick(.1f);
            Require(standing && wall.State == IceWall.Phase.Gone && wall.EndReason == "agotado" && IceWall.Active.Count == 0, $"Wall disappears after {ice.DuracionMuro:0} s");
            wall.Tick(1);
            Require(!wall, "Expired wall object is removed");

            // Si alguien entra en la silueta durante el aviso, el muro no se alza (nunca empuja ni atrapa).
            Place(player, new Vector3(0, 0, -4), rival, new Vector3(0, 0, 3));
            player.SetTarget(new Vector3(0, 0, -1.5f));
            player.TrySecondary();
            wall = IceWall.Active[0];
            rival.Teleport(new Vector3(.4f, 0, -1.5f));
            Physics.SyncTransforms();
            wall.Tick(ice.AvisoMuro + .01f);
            Require(wall == null || wall.State == IceWall.Phase.Gone, "A wall does not rise on a wizard who walked into its warning");
            Require((rival.transform.position - new Vector3(.4f, 0, -1.5f)).magnitude < .01f && player.SecondaryWait <= 1.001f, "The wizard is not pushed, and the caster gets a short cooldown");

            // Final de ronda: ningún muro ni ralentización sobrevive.
            Place(player, ArenaWorld.DuelPlayerSpawn, rival, ArenaWorld.DuelRivalSpawn);
            match.Initialize();
            for (int i = 0; i < 3; i++)
            {
                StandingWall(player, new Vector3(2, 0, -2.5f));
                player.SetTarget(new Vector3(-2, 0, -3.5f));
                player.TrySecondary();
                rival.ApplySlow(ice.Ralentizacion, 3);
                Shoot(player, rival, .1f, ProjectileKind.IceShard);
                match.RestartRound();
                Require(IceWall.Active.Count == 0 && UnityEngine.Object.FindObjectsByType<IceWall>().Length == 0 && !rival.IsSlowed && !player.IsSlowed &&
                        MagicProjectile.Active.Count == 0 && UnityEngine.Object.FindObjectsByType<Wizard>().Length == 2 && player.SecondaryWait == 0,
                        $"Ice round reset {i + 1}: no walls, slows or spells remain");
            }

            // Captura de un duelo hielo contra fuego con un muro.
            Place(player, ArenaWorld.DuelPlayerSpawn, rival, ArenaWorld.DuelRivalSpawn);
            StandingWall(player, new Vector3(0, 0, -3f));
            Capture(1280, 720, "PrototypeChecks/arena-hielo-1280x720.png");
            DuelMatch.ClearCombat(false);

            // Entrenamiento con hielo.
            ArenaWorld.Restart(ArenaMode.Training);
            Physics.SyncTransforms();
            var training = ArenaWorld.Player;
            var targets = UnityEngine.Object.FindObjectsByType<PracticeTarget>();
            var center = Array.Find(targets, t => !t.Hostile && Mathf.Abs(t.transform.position.x) < .1f);
            var shot = MagicProjectile.Launch(ProjectileKind.IceShard, new Vector3(0, .85f, 2), Vector3.forward, Teams.Player, null, 0, training.Look);
            shot.Simulate(.15f);
            Require(training.Element == Element.Ice && targets.Length == 5 && center.Health == PracticeTarget.MaxHealth - ice.DanoEsquirla, "Training works with the ice wizard (shards hit the dummies)");
            Require(!IceWall.CanPlace(center.transform.position, facing, out string onTarget) && onTarget == "hay alguien en medio", "Wall cannot be placed on a practice dummy");
        }

        /// <summary>Etapa «40 hechizos de ataque»: cinco ataques por clase, sucesores en el mismo hueco y tríos recomendados.</summary>
        static void ValidateAttackCatalog()
        {
            var all = new System.Collections.Generic.HashSet<SpellId>();
            foreach (SpellId id in Enum.GetValues(typeof(SpellId)))
                Require(SpellBook.Get(id).Id == id, "Spell table entry matches its id: " + id);
            foreach (var e in ArenaSession.Selectable)
            {
                var five = SpellBook.ForElement(e);
                Require(five.Length == 5 && five.Distinct().Count() == 5 && five.All(id => SpellBook.Get(id).Element == e && !SpellBook.Retired(id)),
                    ElementSettings.Name(e) + ": five distinct attacks of its class, none of the retired spells");
                foreach (var id in five)
                {
                    var info = SpellBook.Get(id);
                    Require(info.Cooldown() > 0 && info.Info().Length > 10 && SpellGuide.Counter(id).Length > 10, info.Name + ": cooldown, description and counter text");
                    all.Add(id);
                }
                var d = SpellBook.DefaultTrio(e);
                Require(d.Length == 3 && d.Distinct().Count() == 3 && d[0] == 0, ElementSettings.Name(e) + ": recommended trio starts with the quick attack (" + SpellBook.TrioName(e, null) + ")");
            }
            Require(all.Count == 40, "Forty distinct attacks across eight classes");
            var retired = new[] { SpellId.IceWall, SpellId.FrostArmor, SpellId.FrostMirror, SpellId.FrostPrison, SpellId.Puddle, SpellId.GuardBubble, SpellId.GaleStep, SpellId.Whirlwind,
                SpellId.RockPillar, SpellId.StoneCarapace, SpellId.Roots, SpellId.LifeFlower, SpellId.Decoy, SpellId.ShadowVeil };
            var expected = new[] { SpellId.GlacialRidge, SpellId.Fragmentation, SpellId.IceDisc, SpellId.IceFangs, SpellId.Geyser, SpellId.PressureBubble, SpellId.GaleSlash, SpellId.WanderingTornado,
                SpellId.BasaltStake, SpellId.QuarryHammer, SpellId.BriarLash, SpellId.CarnivorousFlower, SpellId.SpectralExecutioner, SpellId.UmbralFissure };
            for (int i = 0; i < retired.Length; i++)
                Require(SpellBook.Retired(retired[i]) && SpellBook.Successor(retired[i]) == expected[i], SpellBook.Get(retired[i]).Name + " → " + SpellBook.Get(expected[i]).Name + " (same slot in its class)");
            // Un trío guardado con hechizos retirados carga sus sucesores en los mismos botones.
            var oldIce = new[] { 0, 1, 2 }; // Esquirla + Muro + Armadura en la versión anterior
            Require(SpellBook.SlotSpell(Element.Ice, oldIce, 1) == SpellId.GlacialRidge && SpellBook.SlotSpell(Element.Ice, oldIce, 2) == SpellId.Fragmentation,
                "A saved ice trio (shard, wall, armor) now loads shard, glacial ridge and fragmentation in the same buttons");
            var oldShadow = new[] { 0, 3, 1 };
            Require(SpellBook.SlotSpell(Element.Shadow, oldShadow, 2) == SpellId.SpectralExecutioner, "A saved shadow trio with the decoy now loads the spectral executioner in its button");
            // Las dos listas no se mezclan: las pruebas antiguas activan las retiradas solo mientras validan sus sistemas.
            Require(!SpellBook.Legacy && SpellBook.ForElement(Element.Water)[1] == SpellId.Geyser, "The game uses the attack lists (legacy lists off)");
        }

        static void ValidateSelections()
        {
            foreach (var (a, b) in new[] { (Element.Fire, Element.Fire), (Element.Ice, Element.Ice), (Element.Fire, Element.Ice), (Element.Ice, Element.Fire) })
            {
                ArenaWorld.ChosenElements[0] = a;
                ArenaWorld.ChosenElements[1] = b;
                ArenaWorld.Restart(ArenaMode.LocalDuel);
                var p1 = ArenaWorld.Player;
                var p2 = ArenaWorld.Rival;
                Require(p1.Element == a && p2.Element == b && p2.Brain is PlayerWizardInput && UnityEngine.Object.FindObjectsByType<DuelAI>().Length == 0 &&
                        p1.Look.Marker != p2.Look.Marker && UnityEngine.Object.FindObjectsByType<Wizard>().Length == 2,
                        $"Local duel {ElementSettings.Name(a)} vs {ElementSettings.Name(b)}: each player gets their element and a different marker");
            }
            ArenaWorld.ChosenElements[0] = Element.Ice;
            ArenaWorld.ChosenElements[1] = Element.Ice;
            ArenaWorld.Restart(ArenaMode.Duel);
            Require(ArenaWorld.Player.Element == Element.Ice && ArenaWorld.Rival.Element == Element.Fire && ArenaWorld.Rival.Look == WizardLook.Rival, "The computer rival stays a fire wizard whatever the player picks");
            Capture(1280, 720, "PrototypeChecks/arena-hielo-vs-fuego-1280x720.png");
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);

        /// <summary>Deja que el mago se mueva solo con lo que le quede de impulso (sin órdenes).</summary>
        static Vector3 Settle(Wizard wizard, float seconds)
        {
            Vector3 start = Flat(wizard.transform.position);
            for (float t = 0; t < seconds; t += .02f)
            {
                wizard.Apply(new WizardCommand(), .02f);
                Physics.SyncTransforms();
            }
            return Flat(wizard.transform.position) - start;
        }

        static void Put(Wizard wizard, Vector3 position, Vector3 facing)
        {
            wizard.ResetForRound(position, facing);
            Physics.SyncTransforms();
        }

        /// <summary>Lanza un proyectil sin dueño desde <paramref name="from"/> y lo hace avanzar.</summary>
        static MagicProjectile Fly(ProjectileKind kind, Vector3 from, Vector3 direction, int team, float seconds)
        {
            var shot = MagicProjectile.Launch(kind, from + Vector3.up * ArenaWorld.ShotHeight, direction, team, null, 0, null);
            for (float t = 0; t < seconds && shot && !shot.Spent; t += .02f) shot.Simulate(.02f);
            return shot;
        }

        /// <summary>Mago de agua: pulso, empuje contra obstáculos, charco, hielo, deshielo, sello apagado y limpieza.</summary>
        static void ValidateWater()
        {
            var water = ElementSettings.Water;
            Require(JsonUtility.ToJson(ElementSettings.Fire) == JsonUtility.ToJson(new FireValues()) &&
                    JsonUtility.ToJson(ElementSettings.Ice) == JsonUtility.ToJson(new IceValues()),
                "Fire and ice keep their current values");
            Require(ArenaSession.Selectable.Length == 8 && ArenaSession.Selectable[2] == Element.Water && ArenaSession.Selectable[3] == Element.Wind && ArenaSession.Selectable[4] == Element.Lightning &&
                    ArenaSession.Selectable[5] == Element.Earth && ArenaSession.Selectable[6] == Element.Nature && ArenaSession.Selectable[7] == Element.Shadow &&
                    ArenaSession.Step(Element.Fire, 1) == Element.Ice && ArenaSession.Step(Element.Ice, 1) == Element.Water && ArenaSession.Step(Element.Water, 1) == Element.Wind &&
                    ArenaSession.Step(Element.Lightning, 1) == Element.Earth && ArenaSession.Step(Element.Shadow, 1) == Element.Shadow,
                "Eight selectable classes (fire, ice, water, wind, lightning, earth, nature, shadow)");
            // Ampliación: cuarenta hechizos, cinco por clase, distintos, con nombre, descripción, recarga e icono.
            int spells = 0;
            var all = new System.Collections.Generic.HashSet<SpellId>();
            foreach (var element in ArenaSession.Selectable)
            {
                var five = SpellBook.ForElement(element);
                var distinct = new System.Collections.Generic.HashSet<SpellId>(five);
                Require(five.Length == 5 && distinct.Count == 5, ElementSettings.Name(element) + " has five distinct spells");
                foreach (var id in five)
                {
                    var info = SpellBook.Get(id);
                    Require(info.Id == id && info.Element == element && !string.IsNullOrEmpty(info.Name) && !string.IsNullOrEmpty(info.Short) && !string.IsNullOrEmpty(info.Info()) && info.Cooldown() > 0 && !string.IsNullOrEmpty(info.Glyph),
                        info.Name + " has a name, a short name, a description, a cooldown and an icon");
                    Require(info.Aim != SpellAim.Ground || info.Range() > 0, info.Name + " (ground) has a range");
                    all.Add(id);
                    spells++;
                }
            }
            Require(spells == 40 && all.Count == 40 && System.Enum.GetValues(typeof(SpellId)).Length == 54, "Forty different spells in total (8 classes × 5), plus the 14 replaced in the attack stage");
            Require(SpellBook.SlotSpell(Element.Fire, null, 0) == SpellId.Fireball && SpellBook.SlotSpell(Element.Fire, null, 1) == SpellId.EmberSeal &&
                    SpellBook.SlotSpell(Element.Ice, null, 0) == SpellId.IceShard && SpellBook.SlotSpell(Element.Ice, null, 1) == SpellId.IceWall &&
                    SpellBook.SlotSpell(Element.Water, null, 0) == SpellId.WaterPulse && SpellBook.SlotSpell(Element.Water, null, 1) == SpellId.Puddle &&
                    SpellBook.SlotSpell(Element.Wind, null, 0) == SpellId.AirBlade && SpellBook.SlotSpell(Element.Wind, null, 1) == SpellId.Whirlwind &&
                    SpellBook.SlotSpell(Element.Lightning, null, 0) == SpellId.Spark && SpellBook.SlotSpell(Element.Lightning, null, 1) == SpellId.ChainLightning,
                "Recommended trios keep the old default pair on buttons 1 and 2");
            bool triosValid = true;
            foreach (var element in ArenaSession.Selectable)
            {
                var d = SpellBook.DefaultTrio(element);
                triosValid &= d.Length == SpellBook.Slots && d[0] != d[1] && d[1] != d[2] && d[0] != d[2];
                for (int pair = 0; pair < SpellBook.Pairs.Length; pair++)
                {
                    var t = SpellBook.FromPair(element, pair);
                    triosValid &= t[0] == SpellBook.Pairs[pair][0] && t[1] == SpellBook.Pairs[pair][1] && t[2] != t[0] && t[2] != t[1];
                }
                for (int slot = 0; slot < SpellBook.Slots; slot++)
                    for (int index = 0; index < SpellBook.Count(element); index++)
                    {
                        var t = SpellBook.SetSlot(element, null, slot, index);
                        triosValid &= t[slot] == index && t[0] != t[1] && t[1] != t[2] && t[0] != t[2];
                    }
            }
            Require(triosValid, "Every class has a valid recommended trio; old pairs keep their two spells in order plus a third; setting a slot keeps three distinct spells");
            var F8 = ElementSettings.Fire; var I8 = ElementSettings.Ice; var A8 = ElementSettings.Water;
            Require(F8.DanoBola == 35 && F8.RecargaBola == .38f && F8.DanoSello == 65 && I8.DanoEsquirla == 20 && I8.VidaMuro == 160 && A8.DanoPulso == 12 && A8.Empuje == 2.4f && A8.RadioCharco == 1.5f,
                "The six original spells keep their values");

            ArenaWorld.ChosenElements[0] = Element.Water;
            ArenaWorld.Restart(ArenaMode.Training);
            var trainee = ArenaWorld.Player;
            Require(trainee.Element == Element.Water && trainee.Kit is WaterSpells && trainee.Look == WizardLook.WaterPlayer &&
                    trainee.Look.RobeMaterial == ArenaWorld.WaterRobe && UnityEngine.Object.FindObjectsByType<PracticeTarget>().Length == 5,
                "Training works with the water wizard (own robe and staff orb)");
            Require(trainee.PrimaryCooldown == water.RecargaPulso && trainee.SecondaryCooldown == water.RecargaCharco && trainee.TertiaryCooldown == water.RecargaCorriente
                    && trainee.SecondaryRange == Mathf.Max(water.AlcanceCharco, water.AlcanceCorriente),
                "Water cooldowns (three buttons) and ground range come from the settings");

            ArenaWorld.ChosenElements[0] = Element.Water;
            ArenaWorld.Restart(ArenaMode.Duel);
            var player = ArenaWorld.Player;
            var rival = ArenaWorld.Rival;
            Require(player.Element == Element.Water && rival.Element == Element.Fire && rival.Brain is DuelAI, "Duel: water player against the fire AI");

            // Pulso en campo abierto: poco daño y empuje en la dirección del impacto.
            Place(player, new Vector3(0, 0, -6.5f), rival, new Vector3(0, 0, -2.5f));
            Shoot(player, rival, .6f, ProjectileKind.WaterPulse);
            int pulseDamage = Wizard.MaxHealth - rival.Health;
            Vector3 moved = Settle(rival, 1f);
            Require(pulseDamage == water.DanoPulso && pulseDamage < ElementSettings.Fire.DanoBola && pulseDamage < ElementSettings.Ice.DanoEsquirla,
                $"Water pulse deals little damage ({pulseDamage})");
            Require(Mathf.Abs(moved.z - water.Empuje) < .35f && Mathf.Abs(moved.x) < .1f && rival.PushesReceived == 1 && rival.PushesStopped == 0,
                $"Pulse pushes the rival {moved.z:0.00} m along the shot (setting {water.Empuje:0.0} m)");
            // También empuja al jugador desde el otro bando (mismas reglas).
            Place(player, new Vector3(0, 0, -4.5f), rival, new Vector3(0, 0, -.5f));
            var shotBack = MagicProjectile.Launch(ProjectileKind.WaterPulse, rival.transform.position + Vector3.up * ArenaWorld.ShotHeight, Vector3.back, rival.Team, rival.Motor, Wizard.MuzzleDistance, WizardLook.WaterRival);
            for (int i = 0; i < 40 && shotBack && !shotBack.Spent; i++) shotBack.Simulate(.02f);
            Vector3 back = Settle(player, 1f);
            Require(back.z < -water.Empuje + .5f && player.Health == Wizard.MaxHealth - water.DanoPulso, "The push works the same on either team");

            // Contra una columna: se detiene al chocar, sin atravesarla ni deslizarse.
            Place(player, new Vector3(4, 0, -7), rival, new Vector3(4, 0, -3.2f));
            Shoot(player, rival, .6f, ProjectileKind.WaterPulse);
            Vector3 column = Settle(rival, 1f);
            float columnFront = -1 - .9f; // base de la columna (1,8 m de lado)
            Require(rival.PushesStopped == 1 && rival.transform.position.z < columnFront - Wizard.BodyRadius + .05f && column.z > .3f && Mathf.Abs(column.x) < .15f && rival.Knockback == Vector3.zero,
                $"Push stops against a column (moved {column.z:0.00} m, stays at z {rival.transform.position.z:0.00})");

            // Contra un muro de hielo.
            Place(player, new Vector3(0, 0, -7.5f), rival, new Vector3(0, 0, -5));
            var wall = StandingWall(player, new Vector3(0, 0, -3.1f));
            Require(wall.Alive, "Ice wall stands for the push test");
            float wallFront = wall.transform.position.z - wall.Size.z * .5f;
            int stops = rival.PushesStopped;
            Shoot(player, rival, .4f, ProjectileKind.WaterPulse);
            Vector3 atWall = Settle(rival, 1f);
            Require(rival.PushesStopped == stops + 1 && rival.transform.position.z < wallFront - Wizard.BodyRadius + .05f && atWall.z > .3f,
                $"Push stops against an ice wall (moved {atWall.z:0.00} m, wall face at z {wallFront:0.00})");
            DuelMatch.ClearCombat(false);

            // Contra el borde de la arena.
            Place(player, new Vector3(6.5f, 0, 1.5f), rival, new Vector3(9.4f, 0, 1.5f));
            stops = rival.PushesStopped;
            Shoot(player, rival, .5f, ProjectileKind.WaterPulse);
            Vector3 atEdge = Settle(rival, 1f);
            Require(rival.PushesStopped == stops + 1 && rival.transform.position.x < 11 - .325f - Wizard.BodyRadius + .05f && atEdge.x > .3f,
                $"Push stops at the arena edge (x {rival.transform.position.x:0.00})");

            // Durante la esquiva no hay empuje.
            Place(player, new Vector3(0, 0, -6.5f), rival, new Vector3(0, 0, -2.5f));
            rival.BeginDash(Vector3.left);
            int received = rival.PushesReceived;
            Require(!rival.Push(Vector3.forward, water.Empuje) && rival.PushesReceived == received, "No push while dodging");
            Place(player, new Vector3(0, 0, -6.5f), rival, new Vector3(0, 0, -2.5f));

            // Charco: cae donde apunta, con su radio, recarga y alcance.
            player.SetTarget(new Vector3(0, 0, -3.5f));
            Require(player.TrySecondary() && WaterPuddle.Active.Count == 1, "Secondary spell places a puddle");
            var puddle = WaterPuddle.Active[0];
            Require((puddle.Center - new Vector3(0, 0, -3.5f)).magnitude < .01f && puddle.Radius == water.RadioCharco && puddle.Duration == water.DuracionCharco &&
                    player.SecondaryWait == water.RecargaCharco && !puddle.Frozen,
                $"Puddle lands on the target point (radius {puddle.Radius} m, {puddle.Duration} s, cooldown {water.RecargaCharco} s)");
            player.SetTarget(new Vector3(0, 0, 8));
            float groundRange = Mathf.Max(water.AlcanceCharco, water.AlcanceCorriente);
            Require((player.TargetPoint - player.transform.position).magnitude <= groundRange + .01f, "The ground pointer is limited to the longest equipped ground spell");
            int puddlesBefore = WaterPuddle.Active.Count;
            player.Kit.CastSlot(1, player, player.transform.position + Vector3.up * ArenaWorld.ShotHeight, player.AimDirection, new Vector3(0, 0, 8));
            var far = WaterPuddle.Active.Count > puddlesBefore ? WaterPuddle.Active[WaterPuddle.Active.Count - 1] : null;
            Require(far && (far.Center - Flat(player.transform.position)).magnitude <= water.AlcanceCharco + .01f, "Each ground spell limits its own point: the puddle stays within its range");
            if (far) far.Fizzle();

            // Una esquirla que pasa por encima lo congela; una que pasa lejos, no.
            var spare = WaterPuddle.Cast(new Vector3(-7, 0, -6), player);
            Fly(ProjectileKind.IceShard, new Vector3(-3, 0, -3.5f), Vector3.right, Teams.Rival, .5f);
            Require(puddle.Frozen && puddle.Freezes == 1 && !spare.Frozen, "An ice shard crossing the puddle freezes it (and not a puddle it does not cross)");
            Require(WaterPuddle.FrozenAt(puddle.Center) && !WaterPuddle.FrozenAt(puddle.Center + Vector3.right * (puddle.Radius + .3f)), "Frozen ground covers only the puddle");
            spare.Fizzle();

            // Sobre el hielo: arranca y frena peor. Al salir, recupera el control normal.
            Put(rival, new Vector3(0, 0, 3), Vector3.back); // lejos, sin estorbar
            Put(player, new Vector3(-6, 0, -6), Vector3.forward);
            float normalStart = Walk(player, Vector3.forward, .12f);
            Put(player, puddle.Center + Vector3.left * .3f, Vector3.forward);
            float iceStart = Walk(player, Vector3.right, .12f);
            Require(player.OnIce && player.Grip < .5f && iceStart < normalStart * .6f,
                $"On ice the wizard accelerates much slower ({iceStart:0.00} m vs {normalStart:0.00} m in 0.12 s)");
            // Frenado: entra corriendo y suelta el mando sobre el hielo.
            Put(player, puddle.Center + Vector3.left * (puddle.Radius + 1.2f), Vector3.right);
            Walk(player, Vector3.right, .32f);
            bool enteredIce = player.OnIce;
            float slideIce = Settle(player, 1f).magnitude;
            Put(player, new Vector3(-6, 0, -6), Vector3.right);
            Walk(player, Vector3.right, .32f);
            float slideNormal = Settle(player, 1f).magnitude;
            Require(enteredIce && slideIce > slideNormal * 3 && slideIce > .5f,
                $"On ice it takes longer to stop ({slideIce:0.00} m sliding vs {slideNormal:0.00} m on stone)");
            // Cambio de dirección sobre el hielo: tarda más en invertir el sentido.
            Put(player, puddle.Center + Vector3.left * .4f, Vector3.right);
            Walk(player, Vector3.right, .5f);
            Vector3 turnIce = Flat(player.transform.position);
            Walk(player, Vector3.left, .15f);
            float driftIce = Flat(player.transform.position).x - turnIce.x;
            Put(player, new Vector3(-6, 0, -6), Vector3.right);
            Walk(player, Vector3.right, .5f);
            Vector3 turnNormal = Flat(player.transform.position);
            Walk(player, Vector3.left, .15f);
            float driftNormal = Flat(player.transform.position).x - turnNormal.x;
            Require(driftIce > driftNormal + .2f, $"On ice a turn keeps drifting the old way ({driftIce:0.00} m vs {driftNormal:0.00} m)");
            // Al salir: control normal.
            Put(player, puddle.Center + Vector3.right * (puddle.Radius + .6f), Vector3.right);
            float afterIce = Walk(player, Vector3.right, .12f);
            Require(!player.OnIce && player.Grip == 1 && Mathf.Abs(afterIce - normalStart) < .03f, $"Leaving the ice restores normal control ({afterIce:0.00} m vs {normalStart:0.00} m)");

            // Empujado hacia el hielo: resbala más lejos que en suelo normal.
            Put(player, new Vector3(0, 0, -7.5f), Vector3.forward);
            Put(rival, puddle.Center + Vector3.back * (puddle.Radius - .2f), Vector3.back);
            rival.Push(Vector3.forward, water.Empuje);
            float slidePush = Settle(rival, 1.2f).z;
            Require(slidePush > water.Empuje + .4f, $"A push onto the frozen puddle slides further ({slidePush:0.00} m vs {water.Empuje:0.0} m)");

            // Una bola de fuego que pasa por encima lo vuelve agua; sobre agua no hace nada.
            Fly(ProjectileKind.Fireball, new Vector3(-3, 0, -3.5f), Vector3.right, Teams.Rival, .5f);
            Require(!puddle.Frozen && puddle.Thaws == 1, "A fireball crossing the frozen puddle turns it back into water");
            Fly(ProjectileKind.Fireball, new Vector3(-3, 0, -3.5f), Vector3.right, Teams.Rival, .5f);
            Require(!puddle.Frozen && puddle.Thaws == 1 && puddle.Freezes == 1, "Fire over liquid water changes nothing");
            Require(!WaterPuddle.FrozenAt(puddle.Center), "Thawed puddle no longer slips");

            // Duración máxima: congelar y descongelar no la alarga.
            var timed = WaterPuddle.Cast(new Vector3(7, 0, -6), player);
            timed.Tick(3);
            timed.Freeze(timed.Center);
            float afterFreeze = timed.Remaining;
            timed.Tick(3);
            timed.Thaw(timed.Center);
            timed.Tick(water.DuracionCharco - 6 - .1f);
            bool stillThere = timed && timed.State != WaterPuddle.Phase.Gone;
            timed.Tick(.2f);
            Require(Mathf.Abs(afterFreeze - (water.DuracionCharco - 3)) < .01f && stillThere && timed.State == WaterPuddle.Phase.Gone && !WaterPuddle.Active.Contains(timed),
                $"Freezing and thawing never extend the puddle's {water.DuracionCharco} s");
            var frozenEnd = WaterPuddle.Cast(new Vector3(7, 0, -6), player);
            frozenEnd.Freeze(frozenEnd.Center);
            frozenEnd.Tick(water.DuracionCharco + .1f);
            Require(frozenEnd.State == WaterPuddle.Phase.Gone && !WaterPuddle.FrozenAt(new Vector3(7, 0, -6)), "A frozen puddle also disappears at its maximum duration");

            // Sello de brasas: un charco sobre su centro durante el aviso lo apaga; solo en el borde, no.
            var sealPoint = new Vector3(-6, 0, 1.5f);
            var seal = EmberSeal.Cast(sealPoint, rival.Team, rival.Look);
            int extinguished = WaterPuddle.SealsExtinguished;
            WaterPuddle.Cast(sealPoint + Vector3.right * (water.RadioCharco - .3f), player);
            Require(seal.Extinguished && !seal.Exploded && !seal.IsWarning && WaterPuddle.SealsExtinguished == extinguished + 1,
                "A puddle over the centre of a warning seal puts it out");
            var edgeSeal = EmberSeal.Cast(new Vector3(6, 0, 1.5f), rival.Team, rival.Look);
            WaterPuddle.Cast(new Vector3(6, 0, 1.5f) + Vector3.left * (water.RadioCharco + .6f), player);
            Require(!edgeSeal.Extinguished && edgeSeal.IsWarning, "A puddle that only touches the edge of the seal does not put it out");
            UnityEngine.Object.DestroyImmediate(edgeSeal.gameObject);
            // La explosión de un sello deshiela un charco congelado.
            var thawTarget = WaterPuddle.Cast(new Vector3(-7, 0, 6), player);
            thawTarget.Freeze(thawTarget.Center);
            EmberSeal.Detonate(thawTarget.Center + Vector3.right * .5f, rival.Team);
            Require(!thawTarget.Frozen && thawTarget.Thaws == 1, "A seal explosion thaws a frozen puddle it touches");

            // Captura: agua líquida (redonda), suelo congelado (hexágono con grietas) y muro de hielo, uno al lado del otro.
            DuelMatch.ClearCombat(false);
            Put(player, new Vector3(0, 0, -7), Vector3.forward);
            Put(rival, new Vector3(0, 0, 7), Vector3.back);
            var liquid = WaterPuddle.Cast(new Vector3(-6.5f, 0, -3), player);
            var frozen = WaterPuddle.Cast(new Vector3(-1.5f, 0, -3), player);
            frozen.Freeze(frozen.Center);
            StandingWall(player, new Vector3(3.5f, 0, -3));
            Require(!liquid.Frozen && frozen.Frozen, "Liquid and frozen puddles can coexist");
            Capture(1280, 720, "PrototypeChecks/arena-agua-terreno-1280x720.png");

            // Limpieza del terreno al reiniciar la ronda (con y sin efecto).
            int before = WaterPuddle.Active.Count;
            DuelMatch.ClearCombat(true);
            Require(before > 0 && WaterPuddle.Active.Count == 0 && UnityEngine.Object.FindObjectsByType<WaterPuddle>().Length == 0,
                $"Ending a round removes every puddle ({before} before)");
            player.SetTarget(new Vector3(0, 0, -3.5f));
            player.ResetForRound(new Vector3(0, 0, -6.5f), Vector3.forward);
            player.SetTarget(new Vector3(0, 0, -3.5f));
            player.TrySecondary();
            WaterPuddle.Active[0].Freeze(WaterPuddle.Active[0].Center);
            DuelMatch.ClearCombat(false);
            Require(WaterPuddle.Active.Count == 0 && UnityEngine.Object.FindObjectsByType<WaterPuddle>().Length == 0 && !WaterPuddle.FrozenAt(new Vector3(0, 0, -3.5f)),
                "Restarting a round also removes frozen ground");
            ArenaWorld.Restart(ArenaMode.Duel);
            Require(WaterPuddle.Active.Count == 0, "Rebuilding the arena starts without puddles");

            // Duelo local agua contra hielo (y agua contra agua): marcadores naranja y violeta.
            foreach (var (a, b) in new[] { (Element.Water, Element.Ice), (Element.Ice, Element.Water), (Element.Water, Element.Water), (Element.Water, Element.Fire) })
            {
                ArenaWorld.ChosenElements[0] = a;
                ArenaWorld.ChosenElements[1] = b;
                ArenaWorld.Restart(ArenaMode.LocalDuel);
                var p1 = ArenaWorld.Player;
                var p2 = ArenaWorld.Rival;
                Require(p1.Element == a && p2.Element == b && p1.Look.Marker == WizardLook.FirstMarker && p2.Look.Marker == WizardLook.SecondMarker &&
                        p1.Look.RobeMaterial != p2.Look.RobeMaterial && p2.Brain is PlayerWizardInput,
                    $"Local duel {ElementSettings.Name(a)} vs {ElementSettings.Name(b)}: each player keeps the orange / violet markers and a different robe");
            }
            Capture(1280, 720, "PrototypeChecks/arena-agua-vs-agua-1280x720.png");
            ArenaWorld.ChosenElements[0] = ArenaWorld.ChosenElements[1] = Element.Fire;
        }

        /// <summary>Ajustes del jugador: guardado, límites, restaurar y dificultad del rival.</summary>
        static void ValidateSettings()
        {
            // Perfil de guardado propio de la prueba: no toca los ajustes de quien usa el editor.
            GameSettings.UseProfile("PruebaEditor");
            GameSettings.DeleteSaved();
            GameSettings.Load();
            Require(!GameSettings.LoadedFromDisk && GameSettings.AreDefaults && GameSettings.Volume == 1 && GameSettings.Shake == 1 && GameSettings.Difficulty == AIDifficulty.Normal,
                "Settings start at the original values: volume 100 %, camera shake 100 %, difficulty Normal");
            GameSettings.SetVolume(.37f);
            float snapped = GameSettings.Volume;
            GameSettings.SetVolume(1.6f);
            float high = GameSettings.Volume;
            GameSettings.SetVolume(-.4f);
            float low = GameSettings.Volume;
            Require(Mathf.Approximately(snapped, .4f) && high == 1 && low == 0, "Volume moves in 10 % steps and stays between 0 and 100 %");
            GameSettings.SetVolume(.3f);
            GameSettings.SetShake(0);
            GameSettings.SetDifficulty(AIDifficulty.Dificil);
            int saves = GameSettings.Saves;
            GameSettings.Load(); // como al volver a abrir el juego
            Require(GameSettings.LoadedFromDisk && Mathf.Approximately(GameSettings.Volume, .3f) && GameSettings.Shake == 0 && GameSettings.Difficulty == AIDifficulty.Dificil && saves >= 5,
                "Each change is saved at once and loads back the same (30 %, no shake, Hard)");
            GameSettings.RestoreDefaults();
            GameSettings.Load();
            Require(GameSettings.AreDefaults && GameSettings.LoadedFromDisk, "Restore puts back and saves the original values");

            var ai = DuelAISettings.Load();
            var easy = ai.For(AIDifficulty.Facil);
            var normal = ai.For(AIDifficulty.Normal);
            var hard = ai.For(AIDifficulty.Dificil);
            Require(normal.Velocidad == ai.Velocidad && normal.IntervaloDeAtaque == ai.IntervaloDeAtaque && normal.AvisoDeDisparo == ai.AvisoDeDisparo &&
                    normal.ErrorDePunteria == ai.ErrorDePunteria && normal.TiempoDeReaccion == ai.TiempoDeReaccion && normal.ProbabilidadDeEsquiva == ai.ProbabilidadDeEsquiva,
                "Normal difficulty uses the rival settings unchanged");
            Require(easy.IntervaloDeAtaque > normal.IntervaloDeAtaque && normal.IntervaloDeAtaque > hard.IntervaloDeAtaque &&
                    easy.AvisoDeDisparo > normal.AvisoDeDisparo && normal.AvisoDeDisparo > hard.AvisoDeDisparo &&
                    easy.ErrorDePunteria > normal.ErrorDePunteria && normal.ErrorDePunteria > hard.ErrorDePunteria && hard.ErrorDePunteria > 0 &&
                    easy.TiempoDeReaccion > normal.TiempoDeReaccion && normal.TiempoDeReaccion > hard.TiempoDeReaccion &&
                    easy.ProbabilidadDeEsquiva < normal.ProbabilidadDeEsquiva && normal.ProbabilidadDeEsquiva < hard.ProbabilidadDeEsquiva,
                $"Easy attacks less, warns longer and aims worse; Hard the opposite (attack every {easy.IntervaloDeAtaque:0.00}/{normal.IntervaloDeAtaque:0.00}/{hard.IntervaloDeAtaque:0.00} s, warning {easy.AvisoDeDisparo:0.00}/{normal.AvisoDeDisparo:0.00}/{hard.AvisoDeDisparo:0.00} s, error {easy.ErrorDePunteria:0}/{normal.ErrorDePunteria:0}/{hard.ErrorDePunteria:0} deg)");
            Require(easy.Velocidad <= 1 && normal.Velocidad <= 1 && hard.Velocidad <= 1 && hard.AvisoDeDisparo >= .15f && hard.TiempoDeReaccion > 0,
                "No difficulty makes the rival faster than a wizard, instant or perfectly aimed");

            // Mismas reglas de daño y recarga para los dos magos en cualquier dificultad.
            ArenaWorld.ChosenElements[0] = Element.Fire;
            foreach (var difficulty in new[] { AIDifficulty.Facil, AIDifficulty.Dificil })
            {
                GameSettings.SetDifficulty(difficulty);
                ArenaWorld.Restart(ArenaMode.Duel);
                var player = ArenaWorld.Player;
                var rival = ArenaWorld.Rival;
                Place(player, ArenaWorld.DuelPlayerSpawn, rival, ArenaWorld.DuelRivalSpawn);
                int before = rival.Health;
                Shoot(player, rival, 1f);
                int toRival = before - rival.Health;
                Place(player, ArenaWorld.DuelPlayerSpawn, rival, ArenaWorld.DuelRivalSpawn);
                before = player.Health;
                Shoot(rival, player, 1f);
                int toPlayer = before - player.Health;
                Require(toRival == toPlayer && toRival == ElementSettings.Fire.DanoBola && player.PrimaryCooldown == rival.PrimaryCooldown &&
                        player.SecondaryCooldown == rival.SecondaryCooldown && player.SecondaryRange == rival.SecondaryRange,
                    $"{GameSettings.Name(difficulty)}: both wizards deal {toRival} damage per fireball and share the same cooldowns");
            }
            GameSettings.DeleteSaved();
            GameSettings.UseProfile(null);
        }

        static void Place(Wizard a, Vector3 pa, Wizard b, Vector3 pb)
        {
            DuelMatch.ClearCombat(false);
            Vector3 ab = pb - pa;
            a.ResetForRound(pa, ab);
            b.ResetForRound(pb, -ab);
            Physics.SyncTransforms();
        }

        /// <summary>Dispara una bola de fuego de <paramref name="from"/> hacia <paramref name="to"/> con las reglas normales.</summary>
        static MagicProjectile Shoot(Wizard from, Wizard to, float seconds, ProjectileKind kind = ProjectileKind.Fireball)
        {
            Vector3 direction = to.transform.position - from.transform.position;
            direction.y = 0;
            var shot = MagicProjectile.Launch(kind, from.transform.position + Vector3.up * ArenaWorld.ShotHeight, direction, from.Team, from.Motor, .75f, from.Look);
            if (shot) shot.Simulate(seconds);
            return shot;
        }

        /// <summary>Renderiza la arena con una resolución dada para revisar el encuadre de la cámara.</summary>
        static void Capture(int width, int height, string path)
        {
            var camera = Camera.main;
            var texture = new RenderTexture(width, height, 24);
            camera.targetTexture = texture;
            camera.aspect = width / (float)height;
            camera.GetComponent<ArenaCamera>().Frame(true);
            camera.Render();
            RenderTexture.active = texture;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
            camera.targetTexture = null;
            camera.ResetAspect();
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(texture);
            UnityEngine.Object.DestroyImmediate(image);
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new Exception("Validation failed: " + message);
            passes.Add("PASS: " + message);
            Debug.Log("PASS: " + message);
        }
    }
}
