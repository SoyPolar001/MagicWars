using UnityEngine;

namespace MagicWars
{

    /// <summary>Hace "respirar" una llama o ascua para que se lea como fuego.</summary>
    public sealed class Flicker : MonoBehaviour
    {
        Vector3 baseScale;
        float seed;
        void Start() { baseScale = transform.localScale; seed = Random.value * 10; }
        void Update()
        {
            float n = Mathf.PerlinNoise(seed, Time.time * 6) - .5f;
            transform.localScale = new Vector3(baseScale.x * (1 - n * .15f), baseScale.y * (1 + n * .3f), baseScale.z * (1 - n * .15f));
        }
    }
}
