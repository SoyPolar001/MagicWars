using UnityEngine;

namespace MagicWars
{
    public enum RoundState { Countdown, Fight, Over }

    /// <summary>
    /// Rondas del duelo: cuenta atrás (sin combate) → combate → victoria o derrota (sin combate) → revancha.
    /// La revancha reutiliza los mismos magos: no crea personajes, sistemas de efectos ni fuentes de sonido nuevas.
    /// </summary>
    public sealed class DuelMatch : MonoBehaviour
    {
        public const float CountdownTime = 3f, FightBannerTime = .9f, RematchDelay = .8f;

        public RoundState State { get; private set; } = RoundState.Countdown;
        /// <summary>Segundos en el estado actual (se detiene en pausa).</summary>
        public float Timer { get; private set; }
        public int Round { get; private set; } = 1;
        public int PlayerWins { get; private set; }
        public int RivalWins { get; private set; }
        public bool PlayerWon { get; private set; }
        public bool CanRematch => State == RoundState.Over && Timer >= RematchDelay;
        public int Resets { get; private set; }

        Wizard player, rival;
        bool initialized;
        int lastBeep = -1;

        void Start() { Initialize(); }

        public void Initialize()
        {
            if (initialized) return;
            initialized = true;
            player = ArenaWorld.Player;
            rival = ArenaWorld.Rival;
            if (player) player.Died += OnWizardDied;
            if (rival) rival.Died += OnWizardDied;
            BeginCountdown();
        }

        void OnDestroy()
        {
            if (player) player.Died -= OnWizardDied;
            if (rival) rival.Died -= OnWizardDied;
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
        }

        void OnWizardDied(Wizard wizard)
        {
            if (State != RoundState.Fight) return;
            State = RoundState.Over;
            Timer = 0;
            PlayerWon = wizard != player;
            if (PlayerWon) PlayerWins++; else RivalWins++;
            // Fin de ronda: se apagan los hechizos en vuelo para que nada cambie el resultado.
            ClearCombat(true);
            ArenaAudio.Play(ArenaWorld.Mode == ArenaMode.LocalDuel || PlayerWon ? Sfx.Victory : Sfx.Loss, .9f);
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
            if (player) player.ResetForRound(ArenaWorld.DuelPlayerSpawn, Vector3.forward);
            if (rival) rival.ResetForRound(ArenaWorld.DuelRivalSpawn, Vector3.back);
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
