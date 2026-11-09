using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Cámara ortográfica inclinada que encuadra toda la arena en cualquier proporción de pantalla,
    /// deja margen para la interfaz y añade temblor en golpes fuertes.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class ArenaCamera : MonoBehaviour
    {
        public const float Pitch = 55f;
        const float Distance = 34f;
        // Esquinas de la arena (incluye la altura de muros y columnas).
        static readonly Vector3 Min = new Vector3(-11.4f, 0, -9.4f), Max = new Vector3(11.4f, 1.9f, 9.4f);
        // Fracción vertical de pantalla que ocupan las barras de interfaz arriba y abajo.
        const float TopHud = .1f, BottomHud = .13f, SideMargin = .03f;

        public static ArenaCamera Instance { get; private set; }
        Camera view;
        float trauma, seed;
        /// <summary>Desplazamiento del temblor en el último fotograma, en metros (lo comprueban las pruebas).</summary>
        public float LastShakeOffset { get; private set; }
        /// <summary>Amplitud del temblor en el último fotograma (antes del ruido aleatorio), en metros: escala exacta con el ajuste.</summary>
        public float LastShakeAmplitude { get; private set; }

        void Awake() { Instance = this; seed = Random.value * 100; }
        void OnEnable() { Instance = this; }

        public static void Shake(float amount)
        {
            if (Instance && Application.isPlaying) Instance.trauma = Mathf.Min(1, Instance.trauma + amount);
        }

        void LateUpdate() { Frame(false); }

        public void Frame(bool snap)
        {
            if (!view) view = GetComponent<Camera>();
            var rotation = Quaternion.Euler(Pitch, 0, 0);
            Vector3 right = rotation * Vector3.right, up = rotation * Vector3.up, forward = rotation * Vector3.forward;
            float minU = float.MaxValue, maxU = float.MinValue, minV = float.MaxValue, maxV = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? Min.x : Max.x, (i & 2) == 0 ? Min.y : Max.y, (i & 4) == 0 ? Min.z : Max.z);
                float u = Vector3.Dot(corner, right), v = Vector3.Dot(corner, up);
                minU = Mathf.Min(minU, u); maxU = Mathf.Max(maxU, u);
                minV = Mathf.Min(minV, v); maxV = Mathf.Max(maxV, v);
            }
            float aspect = Mathf.Max(.3f, view.aspect);
            float usableHeight = 1 - TopHud - BottomHud;
            float halfHeight = (maxV - minV) * .5f / usableHeight;
            float halfWidth = (maxU - minU) * .5f / (1 - SideMargin * 2);
            float size = Mathf.Max(halfHeight, halfWidth / aspect);
            // Desplaza el centro para que la arena quede entre las dos barras de interfaz.
            float centerV = (minV + maxV) * .5f + (TopHud - BottomHud) * size;
            Vector3 center = right * ((minU + maxU) * .5f) + up * centerV;

            Vector3 offset = Vector3.zero;
            if (Application.isPlaying && !snap)
            {
                trauma = Mathf.Max(0, trauma - Time.unscaledDeltaTime * 2.2f);
                // GameSettings.Shake = 0 elimina el temblor por completo (ajuste del jugador).
                float shake = trauma * trauma * .45f * GameSettings.Shake;
                LastShakeAmplitude = shake;
                float t = Time.unscaledTime * 28;
                offset = right * (Mathf.PerlinNoise(seed, t) - .5f) * 2 * shake + up * (Mathf.PerlinNoise(seed + 7, t) - .5f) * 2 * shake;
            }
            LastShakeOffset = offset.magnitude;
            view.orthographic = true;
            view.orthographicSize = size;
            transform.SetPositionAndRotation(center - forward * Distance + offset, rotation);
        }
    }
}
