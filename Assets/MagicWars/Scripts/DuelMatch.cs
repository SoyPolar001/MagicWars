using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    public enum RoundState { Countdown, Fight, Over }

    /// <summary>
    /// Rondas del duelo y de la Batalla de magos: cuenta atrás (sin combate) → combate → resultado (sin combate) → revancha.
    /// En el duelo la ronda acaba con la primera caída. En la batalla los eliminados esperan y gana el último mago en pie;
    /// si los últimos caen a la vez (dentro de <see cref="DrawWindow"/>), es empate.
    /// Por equipos, la ronda la gana el último equipo con algún mago en pie.
    /// En la Copa de la Academia cada ronda ganada suma un punto (al mago o a su equipo); un empate repite la ronda sin puntos;
    /// quien llega a la meta es campeón y la copa termina (se puede empezar otra con el marcador a cero).
    /// La revancha reutiliza los mismos magos: no crea personajes, sistemas de efectos ni fuentes de sonido nuevas.
    /// </summary>
    public sealed class DuelMatch : MonoBehaviour
    {
        public const float CountdownTime = 3f, FightBannerTime = .9f, RematchDelay = .8f;
        /// <summary>Segundos en los que dos caídas cuentan como simultáneas (empate en la batalla).</summary>
        public const float DrawWindow = .15f;

        public RoundState State { get; private set; } = RoundState.Countdown;
        /// <summary>Segundos en el estado actual (se detiene en pausa).</summary>
        public float Timer { get; private set; }
        public int Round { get; private set; } = 1;
        public int PlayerWins { get; private set; }
        public int RivalWins { get; private set; }
        public bool PlayerWon { get; private set; }
        public bool CanRematch => State == RoundState.Over && Timer >= RematchDelay && !CupOver;
        public int Resets { get; private set; }

        /// <summary>Batalla de magos (todos contra todos) en lugar de duelo.</summary>
        public bool IsBattle { get; private set; }
        /// <summary>Último mago en pie de la ronda (nulo si fue empate o la ronda sigue).</summary>
        public Wizard Winner { get; private set; }
        public bool Draw { get; private set; }
        public int Draws { get; private set; }
        /// <summary>Victorias de cada lugar de la batalla (J1 a J6). Se conservan en la revancha.</summary>
        public readonly int[] SlotWins = new int[BattleRoster.Size];
        /// <summary>Magos de la ronda y orden en que han caído en ella.</summary>
        public readonly List<Wizard> Fighters = new List<Wizard>();
        public readonly List<Wizard> Eliminated = new List<Wizard>();
        readonly Dictionary<Wizard, float> fallTime = new Dictionary<Wizard, float>();
        public int AliveCount { get { int n = 0; foreach (var w in Fighters) if (w && !w.IsDead) n++; return n; } }

        /// <summary>Batalla por equipos (▲ Triángulo contra ■ Cuadrado).</summary>
        public bool TeamMode { get; private set; }
        /// <summary>Victorias de cada equipo (0 = ▲, 1 = ■).</summary>
        public readonly int[] TeamWins = new int[2];
        /// <summary>Equipo ganador de la ronda (-1 si no hay equipos, empate o la ronda sigue).</summary>
        public int WinnerTeam { get; private set; } = -1;
        /// <summary>Copa de la Academia: meta de victorias y si ya hay campeón.</summary>
        public bool Cup { get; private set; }
        public int Goal { get; private set; }
        public bool CupOver { get; private set; }
        /// <summary>Copas completas jugadas con este grupo (la primera es la 1).</summary>
        public int CupNumber { get; private set; } = 1;
        /// <summary>La ronda actual repite una que acabó en empate (sin puntos).</summary>
        public bool Replay { get; private set; }
        public bool CanStartNewCup => State == RoundState.Over && Timer >= RematchDelay && CupOver;
        /// <summary>Copa con arenas alternas (se fija al empezar).</summary>
        public bool RotateMaps { get; private set; }
        /// <summary>Arena de cada ronda jugada (incluidas las repeticiones), en orden.</summary>
        public readonly List<ArenaMapId> MapHistory = new List<ArenaMapId>();
        /// <summary>Arena en la que se jugará la ronda siguiente: la otra tras una ronda decidida; la misma tras un empate.</summary>
        public ArenaMapId NextMap => Cup && RotateMaps && !Draw && State == RoundState.Over ? ArenaMaps.Next(ArenaMaps.Current) : ArenaMaps.Current;

        /// <summary>Equipos (o magos, en individual) que siguen con alguien en pie.</summary>
        public int AliveSides
        {
            get
            {
                if (!TeamMode) return AliveCount;
                bool a = false, b = false;
                foreach (var w in Fighters) if (w && !w.IsDead) { if (w.Look.TeamIndex == 1) b = true; else a = true; }
                return (a ? 1 : 0) + (b ? 1 : 0);
            }
        }

        /// <summary>Puntos de un mago en el marcador: los suyos en individual o los de su equipo.</summary>
        public int ScoreOf(Wizard wizard) => !wizard ? 0 : TeamMode && wizard.Look.TeamIndex >= 0 ? TeamWins[wizard.Look.TeamIndex] : wizard.Slot >= 0 ? SlotWins[wizard.Slot] : 0;
        /// <summary>Victorias que le faltan a un mago (o a su equipo) para llevarse la copa.</summary>
        public int RemainingFor(Wizard wizard) => Mathf.Max(0, Goal - ScoreOf(wizard));

        Wizard player, rival;
        bool initialized, deciding;
        float decideTimer;
        int lastBeep = -1;

        void Start() { Initialize(); }

        public void Initialize()
        {
            if (initialized) return;
            initialized = true;
            player = ArenaWorld.Player;
            rival = ArenaWorld.Rival;
            IsBattle = ArenaWorld.Mode == ArenaMode.Battle;
            TeamMode = IsBattle && BattleRoster.TeamMode;
            Cup = IsBattle && BattleRoster.IsCup;
            Goal = Cup ? BattleRoster.CupGoal : 0;
            RotateMaps = Cup && BattleRoster.RotateMaps;
            MapHistory.Clear();
            MapHistory.Add(ArenaMaps.Current);
            Fighters.Clear();
            foreach (var wizard in ArenaWorld.Wizards) if (wizard) Fighters.Add(wizard);
            foreach (var wizard in Fighters) wizard.Died += OnWizardDied;
            BeginCountdown();
        }

        void OnDestroy()
        {
            foreach (var wizard in Fighters) if (wizard) wizard.Died -= OnWizardDied;
        }

        /// <summary>Puesto del mago en la ronda (1 = ganador). Los que caen a la vez comparten puesto.</summary>
        public int Place(Wizard wizard)
        {
            if (!wizard) return 0;
            int place = 1;
            bool down = fallTime.TryGetValue(wizard, out float mine);
            foreach (var other in Fighters)
            {
                if (!other || other == wizard) continue;
                if (!fallTime.TryGetValue(other, out float theirs)) { if (down) place++; }
                else if (down && theirs > mine + .0001f) place++;
            }
            return place;
        }

        void Update()
        {
            Timer += Time.deltaTime;
            if (State == RoundState.Countdown)
            {
                int second = Mathf.CeilToInt(CountdownTime - Timer);
                if (second != lastBeep && second > 0) { lastBeep = second; ArenaAudio.Play(Sfx.Countdown, .6f); }
                if (Timer >= CountdownTime)
                {
                    State = RoundState.Fight;
                    Timer = 0;
                    ArenaAudio.Play(Sfx.Go, .8f);
                }
            }
            else if (State == RoundState.Fight && deciding)
            {
                decideTimer += Time.deltaTime;
                if (decideTimer >= DrawWindow || AliveSides == 0) FinishBattleRound();
            }
        }

        void OnWizardDied(Wizard wizard)
        {
            if (State != RoundState.Fight) return;
            if (IsBattle)
            {
                // Batalla: el eliminado espera; la ronda acaba cuando queda uno (o ninguno) en pie.
                if (!fallTime.ContainsKey(wizard)) { fallTime[wizard] = Time.time; Eliminated.Add(wizard); }
                if (AliveSides == 0) { FinishBattleRound(); return; }
                if (AliveSides <= 1 && !deciding) { deciding = true; decideTimer = 0; }
                if (!deciding && Application.isPlaying)
                    Fx.Text(wizard.transform.position + Vector3.up * 2.8f, BattleRoster.Label(wizard.Slot) + " ELIMINADO", wizard.Look.Marker, 1.1f);
                return;
            }
            State = RoundState.Over;
            Timer = 0;
            PlayerWon = wizard != player;
            if (PlayerWon) PlayerWins++; else RivalWins++;
            // Fin de ronda: se apagan los hechizos en vuelo para que nada cambie el resultado.
            ClearCombat(true);
            ArenaAudio.Play(ArenaWorld.Mode == ArenaMode.LocalDuel || PlayerWon ? Sfx.Victory : Sfx.Loss, .9f);
        }

        void FinishBattleRound()
        {
            if (State != RoundState.Fight) return;
            deciding = false;
            Winner = null;
            WinnerTeam = -1;
            foreach (var wizard in Fighters) if (wizard && !wizard.IsDead) { Winner = wizard; break; }
            Draw = Winner == null;
            if (Draw) Draws++;
            else if (TeamMode && Winner.Look.TeamIndex >= 0) { WinnerTeam = Winner.Look.TeamIndex; TeamWins[WinnerTeam]++; }
            else if (Winner.Slot >= 0) SlotWins[Winner.Slot]++;
            var me = ArenaWorld.Player;
            PlayerWon = Winner && (Winner == me || TeamMode && me && me.Look.TeamIndex == WinnerTeam);
            // Copa: quien llega a la meta es campeón.
            if (Cup && !Draw && ScoreOf(Winner) >= Goal) CupOver = true;
            State = RoundState.Over;
            Timer = 0;
            ClearCombat(true);
            ArenaAudio.Play(Draw ? Sfx.Loss : Sfx.Victory, .9f);
        }

        /// <summary>Nueva ronda tras terminar la anterior (Enter o R).</summary>
        public bool Rematch()
        {
            if (!CanRematch) return false;
            // En la copa, un empate repite la ronda: mismo número y sin puntos.
            Replay = Cup && Draw;
            if (!Replay) Round++;
            // Copa con arenas alternas: una ronda decidida da paso a la otra arena; un empate repite la actual.
            var next = NextMap;
            if (next != ArenaMaps.Current) ArenaWorld.SwapMap(next);
            ResetRound();
            MapHistory.Add(ArenaMaps.Current);
            return true;
        }

        /// <summary>Otra copa con el mismo grupo: marcador a cero y ronda 1.</summary>
        public bool NewCup()
        {
            if (!CanStartNewCup) return false;
            System.Array.Clear(SlotWins, 0, SlotWins.Length);
            System.Array.Clear(TeamWins, 0, TeamWins.Length);
            Draws = 0;
            Round = 1;
            Replay = false;
            CupOver = false;
            CupNumber++;
            // Una copa nueva empieza en la arena elegida en la sala.
            if (ArenaMaps.Current != BattleRoster.Map) ArenaWorld.SwapMap(BattleRoster.Map);
            ResetRound();
            MapHistory.Clear();
            MapHistory.Add(ArenaMaps.Current);
            return true;
        }

        /// <summary>Repite la ronda actual desde la cuenta atrás (R durante el combate). No cambia el marcador.</summary>
        public void RestartRound() => ResetRound();

        void ResetRound()
        {
            ClearCombat(false);
            Fx.ClearTransient();
            ArenaAudio.StopAll();
            if (IsBattle)
            {
                foreach (var wizard in Fighters) if (wizard) wizard.ResetForRound(wizard.HomePosition, wizard.HomeFacing);
            }
            else
            {
                if (player) player.ResetForRound(ArenaWorld.DuelPlayerSpawn, Vector3.forward);
                if (rival) rival.ResetForRound(ArenaWorld.DuelRivalSpawn, Vector3.back);
            }
            Eliminated.Clear();
            fallTime.Clear();
            deciding = false;
            Winner = null;
            WinnerTeam = -1;
            Draw = false;
            Resets++;
            BeginCountdown();
        }

        void BeginCountdown()
        {
            // Los resultados por ataque empiezan en cero en cada ronda.
            CastLedger.Reset();
            State = RoundState.Countdown;
            Timer = 0;
            lastBeep = -1;
        }

        /// <summary>Quita proyectiles, sellos y muros de hielo activos (con un pequeño efecto si <paramref name="fizzle"/>).</summary>
        public static void ClearCombat(bool fizzle)
        {
            foreach (var shot in MagicProjectile.Active.ToArray())
            {
                if (!shot) continue;
                if (fizzle) shot.Fizzle(); else ArenaWorld.Dispose(shot.gameObject);
            }
            MagicProjectile.Active.Clear();
            foreach (var seal in EmberSeal.Active.ToArray())
            {
                if (!seal) continue;
                if (fizzle) seal.Fizzle(); else ArenaWorld.Dispose(seal.gameObject);
            }
            EmberSeal.Active.Clear();
            foreach (var wall in IceWall.Active.ToArray())
            {
                if (!wall) continue;
                if (fizzle) wall.Fizzle(); else ArenaWorld.Dispose(wall.gameObject);
            }
            IceWall.Active.Clear();
            // Terreno: los charcos (líquidos o congelados) desaparecen al terminar o reiniciar la ronda.
            foreach (var puddle in WaterPuddle.Active.ToArray())
            {
                if (!puddle) continue;
                if (fizzle) puddle.Fizzle(); else ArenaWorld.Dispose(puddle.gameObject);
            }
            WaterPuddle.Active.Clear();
            // Hechizos nuevos: cuchillas, remolinos, corrientes, balizas y rayos.
            SpellEffects.ClearAll();
        }
    }
}
