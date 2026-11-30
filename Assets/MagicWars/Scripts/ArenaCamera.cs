using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Cámara ortográfica inclinada que encuadra toda la arena en cualquier proporción de pantalla,
    /// deja margen para la interfaz y añade temblor en golpes fuertes. En los mapas grandes sigue a las personas: encuadra a todas
    /// las que siguen en pie con el mismo tamaño que una arena pequeña (más si están lejos entre sí), sin salirse del mapa.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class ArenaCamera : MonoBehaviour
    {
        public const float Pitch = 45f;
        const float Distance = 34f;
        // Esquinas de la arena pequeña (incluye la altura de muros y columnas): es también el encuadre mínimo en los mapas grandes.
        public const float ViewHalfX = 11.4f, ViewHalfZ = 9.4f;
        const float FollowMargin = 3.5f;
        Vector3 viewCenter;
        Vector2 viewHalf;
        bool hasView;
        ArenaMapId viewMap;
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

        /// <summary>
        /// Caja que hay que encuadrar. Arena pequeña: la arena entera. Mapa grande (jugando): las personas en pie (si no queda
        /// ninguna, quienes siguen luchando), con margen, como mínimo del tamaño de una arena pequeña y sin salirse del mapa.
        /// </summary>
        void Focus(bool snap, out Vector3 min, out Vector3 max)
        {
            float hx = ArenaMaps.HalfX + .73f, hz = ArenaMaps.HalfZ + .73f;
            min = new Vector3(-hx, 0, -hz);
            max = new Vector3(hx, 1.9f, hz);
            if (!Application.isPlaying || !ArenaMaps.Def.Big) { hasView = false; return; }
            Vector3 lo = Vector3.one * float.MaxValue, hi = Vector3.one * float.MinValue;
            int count = 0;
            for (int pass = 0; pass < 2 && count == 0; pass++)
                foreach (var w in ArenaWorld.Wizards)
                {
                    if (!w || w.IsDead || !w.gameObject.activeInHierarchy || pass == 0 && !w.IsLocalPlayer) continue;
                    lo = Vector3.Min(lo, w.transform.position);
                    hi = Vector3.Max(hi, w.transform.position);
                    count++;
                }
            Vector3 center;
            Vector2 half;
            if (count == 0) { center = Vector3.zero; half = new Vector2(hx, hz); }
            else
            {
                center = (lo + hi) * .5f;
                half = new Vector2(Mathf.Clamp((hi.x - lo.x) * .5f + FollowMargin, ViewHalfX, hx), Mathf.Clamp((hi.z - lo.z) * .5f + FollowMargin, ViewHalfZ, hz));
                center.x = Mathf.Clamp(center.x, -hx + half.x, hx - half.x);
                center.z = Mathf.Clamp(center.z, -hz + half.y, hz - half.y);
            }
            center.y = 0;
            if (snap || !hasView || viewMap != ArenaMaps.Current)
            {
                viewCenter = center;
                viewHalf = half;
                hasView = true;
                viewMap = ArenaMaps.Current;
            }
            else
            {
                float k = 1 - Mathf.Exp(-Time.unscaledDeltaTime * 3.5f);
                viewCenter = Vector3.Lerp(viewCenter, center, k);
                viewHalf = Vector2.Lerp(viewHalf, half, k);
            }
            min = new Vector3(viewCenter.x - viewHalf.x, 0, viewCenter.z - viewHalf.y);
            max = new Vector3(viewCenter.x + viewHalf.x, 1.9f, viewCenter.z + viewHalf.y);
        }

        public void Frame(bool snap)
        {
            if (!view) view = GetComponent<Camera>();
            view.backgroundColor=new Color(.12f,.18f,.23f);
            Focus(snap, out var Min, out var Max);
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
            float mapMinU = 0, mapMaxU = 0, mapMinV = 0, mapMaxV = 0;
            if (hasView)
            {
                float hx = ArenaMaps.HalfX + .73f, hz = ArenaMaps.HalfZ + .73f;
                mapMinU = mapMinV = float.MaxValue;
                mapMaxU = mapMaxV = float.MinValue;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? -hx : hx, (i & 2) == 0 ? 0 : 1.9f, (i & 4) == 0 ? -hz : hz);
                    float u = Vector3.Dot(corner, right), v = Vector3.Dot(corner, up);
                    mapMinU = Mathf.Min(mapMinU, u); mapMaxU = Mathf.Max(mapMaxU, u);
                    mapMinV = Mathf.Min(mapMinV, v); mapMaxV = Mathf.Max(mapMaxV, v);
                }
                // En pantallas apaisadas el mapa puede ser un poco más estrecho que la vista: se acerca hasta un 15 % para no
                // dejar franjas vacías a los lados (si hiciera falta más, el mapa queda centrado).
                float fit = (mapMaxU - mapMinU) * .5f / aspect;
                if (fit < size && fit > size * .85f) size = fit;
            }
            // Desplaza el centro para que la arena quede entre las dos barras de interfaz.
            float centerV = (minV + maxV) * .5f + (TopHud - BottomHud) * size;
            float centerU = (minU + maxU) * .5f;
            if (hasView)
            {
                // Mapa grande: lo que de verdad cabe en pantalla (más ancho que la caja si la pantalla es apaisada) no se sale del
                // mapa; las barras de interfaz de arriba y abajo sí pueden quedar sobre el borde. Si el mapa es más estrecho que la
                // pantalla en un sentido, queda centrado en ese sentido.
                float halfU = size * aspect, lowV = mapMinV - BottomHud * 2 * size + size, highV = mapMaxV + TopHud * 2 * size - size;
                centerU = mapMaxU - mapMinU <= 2 * halfU ? (mapMinU + mapMaxU) * .5f : Mathf.Clamp(centerU, mapMinU + halfU, mapMaxU - halfU);
                centerV = lowV >= highV ? (lowV + highV) * .5f : Mathf.Clamp(centerV, lowV, highV);
            }
            Vector3 center = right * centerU + up * centerV;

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
