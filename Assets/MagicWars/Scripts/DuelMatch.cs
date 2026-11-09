using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    public enum RoundState { Countdown, Fight, Over }

    /// <summary>
    /// Rondas del duelo y de la Batalla de magos: cuenta atrás (sin combate) → combate → resultado (sin combate) → revancha.
    /// En el duelo la ronda acaba con la primera caída. En la batalla los eliminados esperan y gana el último mago en pie;
    /// si los últimos caen a la vez (dentro de <see cref="DrawWindow"/>), es empate.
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
        public bool CanRematch => State == RoundState.Over && Timer >= RematchDelay;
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
                if (decideTimer >= DrawWindow || AliveCount == 0) FinishBattleRound();
            }
        }

        void OnWizardDied(Wizard wizard)
        {
            if (State != RoundState.Fight) return;
            if (IsBattle)
            {
                // Batalla: el eliminado espera; la ronda acaba cuando queda uno (o ninguno) en pie.
                if (!fallTime.ContainsKey(wizard)) { fallTime[wizard] = Time.time; Eliminated.Add(wizard); }
                if (AliveCount == 0) { FinishBattleRound(); return; }
                if (AliveCount <= 1 && !deciding) { deciding = true; decideTimer = 0; }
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
            foreach (var wizard in Fighters) if (wizard && !wizard.IsDead) { Winner = wizard; break; }
            Draw = Winner == null;
            if (Draw) Draws++;
            else if (Winner.Slot >= 0) SlotWins[Winner.Slot]++;
            PlayerWon = Winner && Winner == ArenaWorld.Player;
            State = RoundState.Over;
            Timer = 0;
            ClearCombat(true);
            ArenaAudio.Play(Draw ? Sfx.Loss : Sfx.Victory, .9f);
        }

        /// <summary>Nueva ronda tras terminar la anterior (Enter o R).</summary>
        public bool Rematch()
        {
            if (!CanRematch) return false;
            Round++;
            ResetRound();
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
            Draw = false;
            Resets++;
            BeginCountdown();
        }

        void BeginCountdown()
        {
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
        }
    }
}
