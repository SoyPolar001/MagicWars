using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Materiales y texturas guardados como archivos del proyecto (<c>Assets/MagicWars/Materials</c>).
    /// Al exportar el juego, Unity solo incluye los shaders y variantes que usan los archivos; por eso
    /// los materiales no pueden crearse solo por código. Se generan con
    /// <b>Magic Wars → Generar recursos del prototipo</b> y se cargan desde <c>Resources/ArenaAssets</c>.
    /// Si faltan (por ejemplo, justo después de copiar scripts), el juego los crea por código en el editor.
    /// </summary>
    public sealed class ArenaAssets : ScriptableObject
    {
        public Material Stone, DarkStone, Gold, Fire, Robe, Skin, Teal, Red, RivalRobe, RivalFire;
        public Material IceRobe, IceCrystal, IceRobe2, IceCrystal2, WallIce;
        public Material WaterRobe, WaterOrb, WaterRobe2, WaterOrb2;
        public Material FxSolid, FxSoft;
        public Texture2D SoftGlow;

        static ArenaAssets cached;
        static bool searched;

        public static ArenaAssets Load()
        {
            if (cached) return cached;
            if (searched && Application.isPlaying) return null;
            searched = true;
            cached = Resources.Load<ArenaAssets>("ArenaAssets");
            return cached;
        }

        public static void Forget() { cached = null; searched = false; }

        public bool Complete =>
            Stone && DarkStone && Gold && Fire && Robe && Skin && Teal && Red && RivalRobe && RivalFire &&
            IceRobe && IceCrystal && IceRobe2 && IceCrystal2 && WallIce && WaterRobe && WaterOrb && WaterRobe2 && WaterOrb2 &&
            FxSolid && FxSoft && SoftGlow;
    }
}
