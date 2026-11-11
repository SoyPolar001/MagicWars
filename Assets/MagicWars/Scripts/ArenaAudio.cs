using System;
using UnityEngine;

namespace MagicWars
{
    public enum Sfx
    {
        Fire, Impact, HitTarget, SealCast, SealBoom, Dash, Hurt, Defeat, Respawn, SentinelCharge, SentinelShot, Death, Ready, Windup, Countdown, Go, Victory, Loss,
        // Hielo
        IceCast, IceHit, Slowed, WallRise, WallHit, WallMelt, WallShatter, WallFade, Denied,
        // Agua
        WaterCast, WaterHit, PuddleSplash, Freeze, Thaw, Extinguish, Bump,
    }

    /// <summary>
    /// Sonidos provisionales sintetizados al vuelo (ruido filtrado y ondas simples).
    /// No hace falta importar archivos: cada clip se genera la primera vez que se usa.
    /// </summary>
    public static class ArenaAudio
    {
        const int Rate = 44100;
        // Volumen general. Con .75 la mezcla llegaba a saturar (pico 1,17) al coincidir varios sonidos.
        public static float Volume = .55f;
        static AudioClip[] clips;
        static AudioSource[] voices;
        static int next;

        /// <summary>Cuántas veces se ha reproducido cada sonido (para pruebas).</summary>
        public static readonly int[] PlayCounts = new int[Enum.GetValues(typeof(Sfx)).Length];

        public static void Play(Sfx sound, Vector3 position, float volume = 1, float pitchJitter = .06f, float pitch = 1)
        {
            if (!Application.isPlaying) return;
            var voice = Voice();
            if (!voice) return;
            voice.clip = Clip(sound);
            voice.volume = Mathf.Clamp01(volume * Volume);
            voice.pitch = pitch * (1 + UnityEngine.Random.Range(-pitchJitter, pitchJitter));
            // Respecto a la cámara (en los mapas grandes se mueve con las personas).
            float cameraX = Camera.main ? Camera.main.transform.position.x : 0;
            voice.panStereo = Mathf.Clamp((position.x - cameraX) / 12f, -1, 1) * .55f;
            voice.ignoreListenerPause = false;
            voice.Play();
            PlayCounts[(int)sound]++;
        }

        /// <summary>Corta todos los sonidos en curso (al reiniciar una ronda).</summary>
        public static void StopAll()
        {
            if (voices == null) return;
            foreach (var voice in voices) if (voice) voice.Stop();
        }

        /// <summary>Fuentes de sonido creadas (deben ser siempre las mismas 14 por arena).</summary>
        public static int VoiceCount => voices == null ? 0 : voices.Length;

        public static void Play(Sfx sound, float volume = 1) => Play(sound, Vector3.zero, volume, .03f);

        /// <summary>Sonido de interfaz que suena también con el juego en pausa (para oír el volumen elegido).</summary>
        public static void PlayUi(Sfx sound, float volume = 1)
        {
            Play(sound, Vector3.zero, volume, 0);
            if (voices == null) return;
            foreach (var voice in voices)
                if (voice && voice.isPlaying && voice.clip == Clip(sound)) voice.ignoreListenerPause = true;
        }

        static AudioSource Voice()
        {
            if (voices == null || voices.Length == 0 || !voices[0] || !voices[0].gameObject.activeInHierarchy)
            {
                if (!ArenaWorld.Runtime) return null;
                var obj = new GameObject("Sonido");
                obj.transform.SetParent(ArenaWorld.Runtime, false);
                voices = new AudioSource[14];
                for (int i = 0; i < voices.Length; i++)
                {
                    voices[i] = obj.AddComponent<AudioSource>();
                    voices[i].playOnAwake = false;
                    voices[i].spatialBlend = 0;
                }
                if (!UnityEngine.Object.FindAnyObjectByType<AudioListener>() && Camera.main) Camera.main.gameObject.AddComponent<AudioListener>();
            }
            // Usa la primera voz libre; si no hay, reemplaza la más antigua.
            for (int i = 0; i < voices.Length; i++)
            {
                int index = (next + i) % voices.Length;
                if (!voices[index].isPlaying) { next = (index + 1) % voices.Length; return voices[index]; }
            }
            var oldest = voices[next];
            next = (next + 1) % voices.Length;
            return oldest;
        }

        public static AudioClip Clip(Sfx sound)
        {
            clips ??= new AudioClip[Enum.GetValues(typeof(Sfx)).Length];
            int i = (int)sound;
            if (!clips[i]) clips[i] = Build(sound);
            return clips[i];
        }

        // ---------- Síntesis ----------

        static AudioClip Build(Sfx sound)
        {
            var random = new System.Random(17 + (int)sound * 31);
            float duration = sound switch
            {
                Sfx.Fire => .2f, Sfx.Impact => .22f, Sfx.HitTarget => .2f, Sfx.SealCast => .7f, Sfx.SealBoom => .75f,
                Sfx.Dash => .22f, Sfx.Hurt => .26f, Sfx.Defeat => .45f, Sfx.Respawn => .5f, Sfx.SentinelCharge => .7f,
                Sfx.SentinelShot => .18f, Sfx.Death => 1.1f, Sfx.Windup => .4f, Sfx.Countdown => .14f, Sfx.Go => .45f,
                Sfx.Victory => 1.1f, Sfx.Loss => 1.2f,
                Sfx.IceCast => .2f, Sfx.IceHit => .3f, Sfx.Slowed => .45f, Sfx.WallRise => .45f, Sfx.WallHit => .22f,
                Sfx.WallMelt => .55f, Sfx.WallShatter => .75f, Sfx.WallFade => .45f, Sfx.Denied => .22f,
                Sfx.WaterCast => .24f, Sfx.WaterHit => .3f, Sfx.PuddleSplash => .5f, Sfx.Freeze => .5f, Sfx.Thaw => .55f,
                Sfx.Extinguish => .85f, Sfx.Bump => .2f, _ => .18f
            };
            int count = (int)(duration * Rate);
            var data = new float[count];
            float low = 0, low2 = 0, phase = 0, phase2 = 0;
            for (int n = 0; n < count; n++)
            {
                float t = n / (float)Rate, u = t / duration;
                float noise = (float)(random.NextDouble() * 2 - 1);
                float s = 0;
                switch (sound)
                {
                    case Sfx.Fire:
                    {
                        // Soplido: ruido filtrado que se abre y se cierra, con un pequeño golpe grave.
                        float cutoff = Mathf.Lerp(.05f, .35f, Mathf.Sin(u * Mathf.PI));
                        low += (noise - low) * cutoff;
                        phase += Mathf.Lerp(220, 90, u) / Rate;
                        s = low * Env(u, .08f, 1.4f) * .9f + Mathf.Sin(phase * Mathf.PI * 2) * Env(u, .02f, 4) * .35f;
                        break;
                    }
                    case Sfx.Impact:
                    case Sfx.HitTarget:
                    {
                        low += (noise - low) * (sound == Sfx.HitTarget ? .45f : .25f);
                        phase += Mathf.Lerp(sound == Sfx.HitTarget ? 260 : 150, 50, u) / Rate;
                        s = low * Env(u, .005f, 5) * .8f + Mathf.Sin(phase * Mathf.PI * 2) * Env(u, .005f, 3.5f) * .7f;
                        break;
                    }
                    case Sfx.SealCast:
                    {
                        // Zumbido que sube de tono durante el aviso del sello.
                        phase += Mathf.Lerp(180, 520, u * u) / Rate;
                        phase2 += Mathf.Lerp(270, 780, u * u) / Rate;
                        float tremolo = .6f + .4f * Mathf.Sin(t * Mathf.Lerp(18, 60, u) * Mathf.PI * 2);
                        s = (Tri(phase) * .5f + Mathf.Sin(phase2 * Mathf.PI * 2) * .25f) * tremolo * Mathf.Lerp(.25f, .7f, u) * Env(u, .05f, .2f);
                        break;
                    }
                    case Sfx.SealBoom:
                    case Sfx.Death:
                    {
                        low += (noise - low) * Mathf.Lerp(.35f, .03f, u);
                        low2 += (low - low2) * .3f;
                        phase += Mathf.Lerp(sound == Sfx.Death ? 300 : 110, 38, Mathf.Sqrt(u)) / Rate;
                        s = low2 * Env(u, .004f, 2.6f) * 1.6f + Mathf.Sin(phase * Mathf.PI * 2) * Env(u, .004f, 2.2f) * .85f;
                        break;
                    }
                    case Sfx.Dash:
                    {
                        float cutoff = Mathf.Lerp(.08f, .55f, u);
                        low += (noise - low) * cutoff;
                        low2 += (low - low2) * .5f;
                        s = (low - low2) * Env(u, .15f, 1.8f) * 2.2f;
                        break;
                    }
                    case Sfx.Hurt:
                    {
                        phase += Mathf.Lerp(330, 120, u) / Rate;
                        low += (noise - low) * .3f;
                        s = (Square(phase) * .35f + low * .5f) * Env(u, .005f, 3);
                        break;
                    }
                    case Sfx.Defeat:
                    {
                        phase += Mathf.Lerp(520, 1250, Mathf.Sqrt(u)) / Rate;
                        low += (noise - low) * .4f;
                        s = Mathf.Sin(phase * Mathf.PI * 2) * Env(u, .01f, 2.5f) * .45f + low * Env(u, .002f, 9) * .6f;
                        break;
                    }
                    case Sfx.Respawn:
                    case Sfx.Ready:
                    {
                        float freq = sound == Sfx.Ready ? (u < .45f ? 880 : 1320) : (u < .35f ? 523 : u < .7f ? 659 : 784);
                        phase += freq / Rate;
                        s = (Mathf.Sin(phase * Mathf.PI * 2) * .6f + Mathf.Sin(phase * Mathf.PI * 4) * .15f) * Env(u, .01f, 1.6f) * .45f;
                        break;
                    }
                    case Sfx.SentinelCharge:
                    {
                        phase += Mathf.Lerp(240, 620, u) / Rate;
                        float pulse = Mathf.Sin(t * Mathf.Lerp(10, 34, u) * Mathf.PI * 2) > 0 ? 1 : .35f;
                        s = Square(phase) * pulse * Mathf.Lerp(.08f, .22f, u) * Env(u, .03f, .1f);
                        break;
                    }
                    case Sfx.Windup:
                    {
                        // Carga breve y aguda: el rival está a punto de disparar.
                        phase += Mathf.Lerp(420, 980, u) / Rate;
                        phase2 += Mathf.Lerp(630, 1470, u) / Rate;
                        s = (Tri(phase) * .35f + Mathf.Sin(phase2 * Mathf.PI * 2) * .2f) * Mathf.Lerp(.3f, 1, u) * Env(u, .1f, .15f);
                        break;
                    }
                    case Sfx.Countdown:
                    {
                        phase += 660f / Rate;
                        s = Mathf.Sin(phase * Mathf.PI * 2) * Env(u, .02f, 2.5f) * .5f;
                        break;
                    }
                    case Sfx.Go:
                    {
                        phase += 990f / Rate;
                        phase2 += 1320f / Rate;
                        low += (noise - low) * .2f;
                        s = (Mathf.Sin(phase * Mathf.PI * 2) * .4f + Mathf.Sin(phase2 * Mathf.PI * 2) * .25f) * Env(u, .01f, 1.8f) + low * Env(u, .005f, 6) * .4f;
                        break;
                    }
                    case Sfx.Victory:
                    case Sfx.Loss:
                    {
                        // Arpegio de cuatro notas: subiendo (victoria) o bajando (derrota).
                        float[] notes = sound == Sfx.Victory ? new[] { 523f, 659f, 784f, 1047f } : new[] { 392f, 330f, 277f, 220f };
                        int step = Mathf.Min(3, (int)(u * 4.5f));
                        float local = u * 4.5f - step;
                        phase += notes[step] / Rate;
                        float env = step == 3 ? Mathf.Exp(-(u - .67f) * 4) : Mathf.Exp(-local * 2.5f);
                        s = (Mathf.Sin(phase * Mathf.PI * 2) * .45f + Tri(phase * 2) * .12f) * env * Env(u, .01f, 0);
                        break;
                    }
                    case Sfx.SentinelShot:
                    {
                        phase += Mathf.Lerp(950, 260, u) / Rate;
                        s = (Square(phase) * .3f + Tri(phase * 1.5f) * .3f) * Env(u, .005f, 3);
                        break;
                    }
                    case Sfx.IceCast:
                    {
                        // Silbido cristalino: tono agudo que sube y un soplo fino.
                        phase += Mathf.Lerp(1700, 2600, u) / Rate;
                        low += (noise - low) * .6f;
                        low2 += (low - low2) * .5f;
                        s = Mathf.Sin(phase * Mathf.PI * 2) * Env(u, .01f, 3.2f) * .35f + (low - low2) * Env(u, .02f, 2.5f) * 1.2f;
                        break;
                    }
                    case Sfx.IceHit:
                    case Sfx.WallShatter:
                    {
                        // Tintineo de vidrio: varias notas agudas que se apagan y un golpe de ruido.
                        bool big = sound == Sfx.WallShatter;
                        float bell = Mathf.Sin(t * 2100 * Mathf.PI * 2) * Mathf.Exp(-u * 9) + Mathf.Sin(t * 3170 * Mathf.PI * 2) * Mathf.Exp(-u * 12) * .7f
                                   + Mathf.Sin(t * 4430 * Mathf.PI * 2) * Mathf.Exp(-u * 16) * .5f;
                        if (big) bell += Mathf.Sin(t * 1480 * Mathf.PI * 2) * Mathf.Exp(-u * 5) * .6f + Mathf.Sin(t * 2760 * Mathf.PI * 2) * Mathf.Exp(-(u - .15f) * 8) * (u > .15f ? .5f : 0);
                        low += (noise - low) * (big ? .5f : .7f);
                        s = bell * .25f * Env(u, .002f, 0) + low * Env(u, .002f, big ? 4 : 10) * (big ? .9f : .5f);
                        break;
                    }
                    case Sfx.Slowed:
                    {
                        // Escarcha: soplo que baja de tono con un temblor.
                        phase += Mathf.Lerp(700, 260, u) / Rate;
                        low += (noise - low) * Mathf.Lerp(.4f, .08f, u);
                        float tremolo = .65f + .35f * Mathf.Sin(t * 28 * Mathf.PI * 2);
                        s = (Mathf.Sin(phase * Mathf.PI * 2) * .3f + low * .6f) * tremolo * Env(u, .03f, 1.6f);
                        break;
                    }
                    case Sfx.WallRise:
                    {
                        // Crujido que sube: chasquidos sueltos sobre un tono grave ascendente.
                        phase += Mathf.Lerp(160, 420, u) / Rate;
                        float crackle = random.NextDouble() < .012 ? (float)(random.NextDouble() * 2 - 1) * 2 : 0;
                        low += (crackle + noise * .2f - low) * .5f;
                        s = (Tri(phase) * .3f * Mathf.Lerp(.3f, 1, u) + low) * Env(u, .15f, .6f);
                        break;
                    }
                    case Sfx.WallHit:
                    {
                        phase += Mathf.Lerp(190, 70, u) / Rate;
                        low += (noise - low) * .55f;
                        s = Mathf.Sin(phase * Mathf.PI * 2) * Env(u, .004f, 3.5f) * .6f + low * Env(u, .002f, 7) * .7f;
                        break;
                    }
                    case Sfx.WallMelt:
                    {
                        // Siseo de vapor: ruido agudo que tiembla y se apaga.
                        low += (noise - low) * .85f;
                        low2 += (low - low2) * .12f;
                        float flutter = .6f + .4f * Mathf.Sin(t * 47 * Mathf.PI * 2) * Mathf.Sin(t * 13 * Mathf.PI * 2);
                        s = (low - low2) * flutter * Env(u, .03f, 1.3f) * 1.1f;
                        break;
                    }
                    case Sfx.WallFade:
                    {
                        low += (noise - low) * Mathf.Lerp(.3f, .05f, u);
                        phase += Mathf.Lerp(900, 500, u) / Rate;
                        s = low * Env(u, .05f, 1.4f) * .7f + Mathf.Sin(phase * Mathf.PI * 2) * Env(u, .02f, 3) * .15f;
                        break;
                    }
                    case Sfx.Denied:
                    {
                        // Dos pitidos graves: no se puede colocar.
                        phase += 185f / Rate;
                        float gate = u < .4f || (u > .55f && u < .95f) ? 1 : 0;
                        s = (Square(phase) * .25f + Tri(phase * 2) * .2f) * gate * Env(u, .01f, .8f);
                        break;
                    }
                    case Sfx.WaterCast:
                    {
                        // «Blup»: tono que sube rápido (burbuja) con un soplo húmedo.
                        phase += Mathf.Lerp(260, 720, Mathf.Sqrt(u)) / Rate;
                        low += (noise - low) * .18f;
                        s = Mathf.Sin(phase * Mathf.PI * 2) * Env(u, .01f, 3.5f) * .6f + low * Env(u, .02f, 2.5f) * .5f;
                        break;
                    }
                    case Sfx.WaterHit:
                    case Sfx.PuddleSplash:
                    {
                        // Salpicadura: ruido que se cierra, gotas sueltas y un golpe grave (más grande en el charco).
                        bool big = sound == Sfx.PuddleSplash;
                        low += (noise - low) * Mathf.Lerp(.5f, .08f, u);
                        phase += Mathf.Lerp(big ? 150 : 420, big ? 55 : 160, u) / Rate;
                        phase2 += (900 + 600 * Mathf.Sin(t * 37)) / Rate;
                        float drops = Mathf.Repeat(t * (big ? 19 : 26), 1) < .08f ? Mathf.Sin(phase2 * Mathf.PI * 2) * .25f : 0;
                        s = low * Env(u, .005f, 2.2f) * .8f + Mathf.Sin(phase * Mathf.PI * 2) * Env(u, .005f, 4) * .55f + drops * (1 - u);
                        break;
                    }
                    case Sfx.Freeze:
                    {
                        // Crujido de escarcha: chasquidos agudos que se apagan y un tono que sube.
                        low += (noise - low) * .9f;
                        low2 += (low - low2) * .3f;
                        float crackle = Mathf.Repeat(t * 61 + Mathf.Sin(t * 13) * 3, 1) < .18f ? 1 : .15f;
                        phase += Mathf.Lerp(1100, 2300, u) / Rate;
                        s = (low - low2) * crackle * Env(u, .005f, 1.6f) * 1.3f + Mathf.Sin(phase * Mathf.PI * 2) * Env(u, .05f, 2.2f) * .2f;
                        break;
                    }
                    case Sfx.Thaw:
                    {
                        // Siseo con goteo: el hielo vuelve a ser agua.
                        low += (noise - low) * .8f;
                        low2 += (low - low2) * .15f;
                        phase += Mathf.Lerp(700, 380, u) / Rate;
                        float drip = Mathf.Repeat(t * 9, 1) < .06f ? Mathf.Sin(phase * Mathf.PI * 2) : 0;
                        s = (low - low2) * Env(u, .03f, 1.4f) * .9f + drip * .45f;
                        break;
                    }
                    case Sfx.Extinguish:
                    {
                        // Vapor: siseo largo y fuerte que tiembla, con un soplo grave al principio.
                        low += (noise - low) * .9f;
                        low2 += (low - low2) * .1f;
                        float flutter = .7f + .3f * Mathf.Sin(t * 31 * Mathf.PI * 2);
                        phase += Mathf.Lerp(120, 70, u) / Rate;
                        s = (low - low2) * flutter * Env(u, .04f, .9f) * 1.1f + Mathf.Sin(phase * Mathf.PI * 2) * Env(u, .01f, 5) * .5f;
                        break;
                    }
                    case Sfx.Bump:
                    {
                        // Choque sordo contra un obstáculo.
                        phase += Mathf.Lerp(150, 55, u) / Rate;
                        low += (noise - low) * .2f;
                        s = Mathf.Sin(phase * Mathf.PI * 2) * Env(u, .003f, 5) * .9f + low * Env(u, .002f, 8) * .6f;
                        break;
                    }
                }
                data[n] = s;
            }
            // Normaliza: el pico de cada sonido queda en 0,9 como máximo, sin recortar la onda (evita distorsión).
            float peak = 0;
            foreach (float v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
            float gain = peak > .9f ? .9f / peak : 1;
            for (int n = 0; n < count; n++) data[n] *= gain;
            var clip = AudioClip.Create(sound.ToString(), count, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Envolvente: ataque corto y caída exponencial.</summary>
        static float Env(float u, float attack, float decay)
        {
            float a = attack > 0 ? Mathf.Clamp01(u / attack) : 1;
            float tail = Mathf.Clamp01((1 - u) * 12); // termina en silencio para evitar chasquidos
            return a * Mathf.Exp(-u * decay * 2.3f) * tail;
        }

        static float Square(float phase) => (phase % 1) < .5f ? 1 : -1;
        static float Tri(float phase) { float p = phase % 1; return 4 * Mathf.Abs(p - .5f) - 1; }

        public static void Reset() { voices = null; next = 0; }

        /// <summary>Guarda cada sonido como .wav para poder escucharlo fuera del juego.</summary>
        public static void ExportWavs(string folder)
        {
            System.IO.Directory.CreateDirectory(folder);
            foreach (Sfx sound in Enum.GetValues(typeof(Sfx)))
            {
                var clip = Clip(sound);
                var data = new float[clip.samples];
                clip.GetData(data, 0);
                using var stream = new System.IO.FileStream(System.IO.Path.Combine(folder, sound + ".wav"), System.IO.FileMode.Create);
                using var writer = new System.IO.BinaryWriter(stream);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + data.Length * 2);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16); writer.Write((short)1); writer.Write((short)1);
                writer.Write(Rate); writer.Write(Rate * 2); writer.Write((short)2); writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                writer.Write(data.Length * 2);
                foreach (float v in data) writer.Write((short)(Mathf.Clamp(v, -1, 1) * 32767));
            }
        }

        /// <summary>Pico y valor eficaz de un clip (para comprobar que no está en silencio ni satura).</summary>
        public static (float peak, float rms, float seconds) Analyze(Sfx sound)
        {
            var clip = Clip(sound);
            var data = new float[clip.samples];
            clip.GetData(data, 0);
            float peak = 0, sum = 0;
            foreach (float v in data) { peak = Mathf.Max(peak, Mathf.Abs(v)); sum += v * v; }
            return (peak, Mathf.Sqrt(sum / Mathf.Max(1, data.Length)), clip.length);
        }
    }
}
