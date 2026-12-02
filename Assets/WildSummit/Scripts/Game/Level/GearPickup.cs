using UnityEngine;
using UnityEngine.Rendering;
using WildSummit.Core.Definitions;

namespace WildSummit.Game.Level
{
    /// <summary>
    /// One piece of collectable climbing gear (D-81): the owner's picture on a floating badge that bobs and turns slowly above a
    /// pulsing gold ring. The level runtime collects it when the player walks into it (distance check, so it also works after
    /// a mantle or teleport) and restores it from checkpoints. Purely visual: no collider.
    /// D-83: a piece the player forgot can show a tall red light beam (switched on once the locked exit refuses).
    /// </summary>
    public sealed class GearPickup : MonoBehaviour
    {
        public const float CollectRadius = 1.5f;   // metres between the player's centre and the badge's pickup point
        public string Id { get; private set; }
        public string NameKey { get; private set; }
        public int Section { get; private set; }
        public Sprite Icon { get; private set; }
        public bool Collected { get; private set; }
        /// <summary>Where the player's body centre must come close (ground point + 0.9 m).</summary>
        public Vector3 PickupPoint => transform.position + Vector3.up * 0.9f;

        /// <summary>Metres the red beam rises above the badge: tall enough to show over cliffs and trees from anywhere.</summary>
        public const float BeamHeight = 70f;
        /// <summary>Beam width up close (metres); it widens with distance (3 cm per metre, up to 5.5 m) so it stays bold far away.</summary>
        public const float MinBeamWidth = 1.4f;
        /// <summary>The beam is switched on (it draws while the piece is still missing).</summary>
        public bool BeaconOn { get; private set; }
        /// <summary>For tests: the beam is drawing right now.</summary>
        public bool BeamVisible => _beam != null && BeaconOn && !Collected && _beam.gameObject.activeInHierarchy;
        public Transform Beam => _beam;

        private Transform _card, _ring, _beam;
        private float _height, _size, _t, _pop = -1f;

        public static GearPickup Create(LevelGearSet.Entry e, Mesh ringMesh, Material ringMaterial, Material beamMaterial = null)
        {
            var go = new GameObject("Gear_" + e.id);
            go.transform.position = e.position;
            var g = go.AddComponent<GearPickup>();
            g.Id = e.id; g.NameKey = e.nameKey; g.Section = e.section; g.Icon = e.icon;
            g._height = e.height; g._size = e.size;
            g._t = Mathf.Abs(e.id.GetHashCode() % 100) * 0.07f;   // badges do not bob in sync

            var card = new GameObject("Card");
            card.transform.SetParent(go.transform, false);
            card.AddComponent<MeshFilter>().sharedMesh = CardMesh();
            var mr = card.AddComponent<MeshRenderer>();
            mr.sharedMaterial = e.card;
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            g._card = card.transform;

            if (ringMesh != null && ringMaterial != null)
            {
                var ring = new GameObject("Ring");
                ring.transform.SetParent(go.transform, false);
                ring.transform.localPosition = Vector3.up * 0.04f;
                ring.AddComponent<MeshFilter>().sharedMesh = ringMesh;
                var rr = ring.AddComponent<MeshRenderer>();
                rr.sharedMaterial = ringMaterial;
                rr.shadowCastingMode = ShadowCastingMode.Off; rr.receiveShadows = false;
                g._ring = ring.transform;
            }

            if (beamMaterial != null)
            {
                var beam = new GameObject("Beam");
                beam.transform.SetParent(go.transform, false);
                beam.transform.localPosition = Vector3.up * (e.height + e.size * 0.5f + 0.15f);   // starts just above the badge
                beam.AddComponent<MeshFilter>().sharedMesh = BeamMesh();
                var br = beam.AddComponent<MeshRenderer>();
                br.sharedMaterial = beamMaterial;
                br.shadowCastingMode = ShadowCastingMode.Off; br.receiveShadows = false;
                br.lightProbeUsage = LightProbeUsage.Off; br.reflectionProbeUsage = ReflectionProbeUsage.Off;
                beam.SetActive(false);
                g._beam = beam.transform;
            }
            g.Animate(0f);
            return g;
        }

        private static Mesh s_beam;
        /// <summary>A 1 m wide, 1 m tall quad standing on its bottom edge (x across, y up; uv matches).</summary>
        public static Mesh BeamMesh()
        {
            if (s_beam != null) return s_beam;
            s_beam = new Mesh { name = "GearBeam" };
            s_beam.vertices = new[] { new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f), new Vector3(0.5f, 1f, 0f), new Vector3(-0.5f, 1f, 0f) };
            s_beam.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            s_beam.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            s_beam.RecalculateBounds();
            return s_beam;
        }

        /// <summary>Switches the red beam on or off (it only draws while the piece is still missing).</summary>
        public void SetBeacon(bool on)
        {
            BeaconOn = on;
            if (_beam == null) return;
            _beam.gameObject.SetActive(on && !Collected);
            if (on) FaceBeam();
        }

        private static Mesh s_card;
        /// <summary>A 1×1 quad facing +Z (the badge material is double-sided).</summary>
        public static Mesh CardMesh()
        {
            if (s_card != null) return s_card;
            s_card = new Mesh { name = "GearCard" };
            s_card.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) };
            s_card.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            s_card.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            s_card.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            s_card.RecalculateBounds();
            return s_card;
        }

        /// <summary>Collected now (pop) or restored from a checkpoint (instant).</summary>
        public void SetCollected(bool collected, bool animate)
        {
            Collected = collected;
            if (_beam != null) _beam.gameObject.SetActive(BeaconOn && !collected);
            if (collected && animate) { _pop = 0f; return; }
            _pop = -1f;
            gameObject.SetActive(!collected);
            if (!collected) { _card.localScale = Vector3.one * _size; Animate(0f); }
        }

        private void Update()
        {
            if (_beam != null && _beam.gameObject.activeSelf) FaceBeam();
            if (_pop >= 0f)
            {
                // quick friendly pop: grow, spin fast, shrink away
                _pop += Time.deltaTime;
                float k = _pop / 0.35f;
                _card.localScale = Vector3.one * _size * (k < 0.4f ? 1f + k * 1.2f : Mathf.Max(0f, 1.48f * (1f - (k - 0.4f) / 0.6f)));
                _card.Rotate(0f, 900f * Time.deltaTime, 0f, Space.World);
                _card.localPosition += Vector3.up * Time.deltaTime * 1.5f;
                if (_ring != null) _ring.localScale = Vector3.one * (1f + k);
                if (k >= 1f) { _pop = -1f; gameObject.SetActive(false); }
                return;
            }
            Animate(Time.deltaTime);
        }

        /// <summary>The beam turns to face the camera and widens with distance, so far away it is still a few pixels wide.</summary>
        private void FaceBeam()
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 d = cam.transform.position - _beam.position; d.y = 0f;
            float dist = d.magnitude;
            if (dist > 0.01f) _beam.rotation = Quaternion.LookRotation(d / dist, Vector3.up);
            _beam.localScale = new Vector3(Mathf.Clamp(dist * 0.03f, MinBeamWidth, 5.5f), BeamHeight, 1f);
        }

        private void Animate(float dt)
        {
            _t += dt;
            _card.localPosition = Vector3.up * (_height + Mathf.Sin(_t * 2.2f) * 0.12f);
            _card.localRotation = Quaternion.Euler(0f, _t * 70f, 0f);
            _card.localScale = Vector3.one * _size;
            if (_ring != null)
            {
                float s = 0.9f + Mathf.Sin(_t * 4f) * 0.08f;
                _ring.localScale = new Vector3(s, 1f, s);
            }
        }
    }
}
