using UnityEngine;
using UnityEngine.Rendering;

namespace WildSummit.Core.Art
{
    /// <summary>
    /// Runtime-generated faceted rock/terrain visual for a level block (D-48). The mesh is rebuilt deterministically from
    /// size + seed + params on enable and is never saved to disk (keeps scenes and git small). Collision stays on the
    /// parent's BoxCollider; this mesh only displaces inward, so it never extends past the collider.
    /// Material slots follow <see cref="LowPolyShapes.BlockSlots"/>.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class FacetedBlockVisual : MonoBehaviour
    {
        public Vector3 size = Vector3.one;
        public int seed = 1;
        public LowPolyShapes.BlockParams parameters = new LowPolyShapes.BlockParams { cell = 1.5f, sideDepth = 0.15f, topDepth = 0.03f, jitter = 0.5f, altTopFromZ = 1e6f, skipBottom = true };
        [Tooltip("8 materials in BlockSlots order: sideA, sideB, sideC, topA, topB, accent, altA, altB")]
        public Material[] slotMaterials = new Material[8];
        public bool castShadows = true;

        private Mesh _mesh;

        public int TriangleCount { get; private set; }

        private void OnEnable() => Rebuild();

        private void OnDisable()
        {
            if (_mesh == null) return;
            if (Application.isPlaying) Destroy(_mesh); else DestroyImmediate(_mesh);
            _mesh = null;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (!isActiveAndEnabled) return;
            UnityEditor.EditorApplication.delayCall += () => { if (this != null && isActiveAndEnabled) Rebuild(); };
        }
#endif

        public void Rebuild()
        {
            var mb = LowPolyShapes.FacetedBlock(size, seed, parameters);
            var mesh = mb.Build("FacetedBlock_" + name, LowPolyShapes.BlockSlots);
            mesh.hideFlags = HideFlags.DontSave;
            if (_mesh != null) { if (Application.isPlaying) Destroy(_mesh); else DestroyImmediate(_mesh); }
            _mesh = mesh;
            TriangleCount = mb.TriangleCount;
            GetComponent<MeshFilter>().sharedMesh = _mesh;
            var mr = GetComponent<MeshRenderer>();
            mr.sharedMaterials = slotMaterials;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
        }
    }
}
