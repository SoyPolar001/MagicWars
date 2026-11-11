using UnityEngine;

namespace MagicWars
{

    /// <summary>Agua de la fuente: ondas concéntricas lentas y el chorro del surtidor (el charco jugable es azul vivo y sin borde de piedra).</summary>
    public sealed class FountainWater : MonoBehaviour
    {
        public float Radius = 2f;
        float nextRing, nextSpray;
        void Update()
        {
            if (!Application.isPlaying || !Fx.Active) return;
            Vector3 c = transform.position;
            if (Time.time >= nextRing)
            {
                nextRing = Time.time + 1.1f;
                Fx.Pulse(c + Vector3.up * .03f, Fx.Ring, .45f, Radius * .95f, new Color(.55f, .9f, .9f, .45f), new Color(.55f, .9f, .9f, 0), 2.6f);
            }
            if (Time.time >= nextSpray)
            {
                nextSpray = Time.time + .12f;
                Fx.Sparks(c + Vector3.up * 1.1f, new Color(.8f, .97f, 1), 2, 1.6f, .08f, .5f, Vector3.up);
            }
        }
    }
}
