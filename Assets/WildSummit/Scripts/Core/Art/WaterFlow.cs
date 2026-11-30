using UnityEngine;

namespace WildSummit.Core.Art
{
    /// <summary>
    /// Moving water (D-61): scrolls the water material's streak texture across a flat water quad. The texture tiles
    /// every <see cref="tileMeters"/>; <see cref="velocity"/> is in metres per second along the quad's local X/Y.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class WaterFlow : MonoBehaviour
    {
        public Vector2 velocity = new Vector2(0.06f, 0f);
        public float tileMeters = 3f;

        private Material _mat;
        private Vector2 _offset;
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        private void Start()
        {
            var r = GetComponent<Renderer>();
            _mat = r.material;   // per-instance copy so each surface tiles to its own size
            Vector3 s = transform.lossyScale;
            _mat.SetTextureScale(BaseMap, new Vector2(Mathf.Max(0.1f, s.x / tileMeters), Mathf.Max(0.1f, s.y / tileMeters)));
        }

        private void Update()
        {
            if (_mat == null) return;
            _offset -= velocity / Mathf.Max(0.1f, tileMeters) * Time.deltaTime;
            _offset.x = Mathf.Repeat(_offset.x, 1f); _offset.y = Mathf.Repeat(_offset.y, 1f);
            _mat.SetTextureOffset(BaseMap, _offset);
        }

        private void OnDestroy() { if (_mat != null) Destroy(_mat); }
    }
}
