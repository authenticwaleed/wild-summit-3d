using UnityEngine;

namespace WildSummit.Climbing
{
    public struct GrabHit
    {
        public Vector3 Point;
        public Vector3 Normal;
        public Collider Collider;
        public ClimbSurface Surface;
    }

    /// <summary>
    /// Allocation-free physics queries for climbing (master §5, Guide §6.2): reach-limited grab, first-hit rule
    /// (no grabbing through walls), slope limits, capsule clearance and ledge detection for mantles.
    /// </summary>
    public static class ClimbQuery
    {
        private static readonly RaycastHit[] Hits = new RaycastHit[16];
        private static readonly Collider[] Overlaps = new Collider[8];

        /// <summary>
        /// SphereCast from <paramref name="origin"/> along <paramref name="direction"/> against climbable + blocking layers.
        /// Succeeds only if the nearest hit is on the climbable layer and its normal is within the wall-angle window.
        /// </summary>
        public static bool TryFindGrab(Vector3 origin, Vector3 direction, float reach, float radius, int climbMask, int blockMask,
                                       float minWallAngle, float maxWallAngle, out GrabHit hit)
        {
            hit = default;
            int n = Physics.SphereCastNonAlloc(origin, radius, direction.normalized, Hits, reach, climbMask | blockMask, QueryTriggerInteraction.Ignore);
            if (n == 0) return false;

            int best = -1; float bestDist = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                // distance 0 means the sphere started overlapping; treat it as an obstruction only if it isn't climbable
                if (Hits[i].distance < bestDist) { bestDist = Hits[i].distance; best = i; }
            }
            var h = Hits[best];
            if (((1 << h.collider.gameObject.layer) & climbMask) == 0) return false;          // nearest thing is not climbable
            Vector3 normal = h.distance <= 0f ? -direction.normalized : h.normal;
            if (!AngleOk(normal, minWallAngle, maxWallAngle)) return false;

            // Obstruction ray: make sure nothing blocks the straight line from eye to the contact point.
            Vector3 point = h.distance <= 0f ? origin + direction.normalized * radius : h.point;
            Vector3 toPoint = point - origin;
            int m = Physics.RaycastNonAlloc(origin, toPoint.normalized, Hits, Mathf.Max(0f, toPoint.magnitude - 0.02f), blockMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < m; i++)
                if (Hits[i].collider != h.collider && ((1 << Hits[i].collider.gameObject.layer) & climbMask) == 0) return false;

            hit = new GrabHit { Point = point, Normal = normal, Collider = h.collider, Surface = h.collider.GetComponentInParent<ClimbSurface>() };
            return true;
        }

        /// <summary>Angle between the surface normal and world up must be within [min, max] degrees (walls ≈ 90°).</summary>
        public static bool AngleOk(Vector3 normal, float minDeg, float maxDeg)
        {
            float a = Vector3.Angle(normal, Vector3.up);
            return a >= minDeg && a <= maxDeg;
        }

        /// <summary>Probe from a chest point toward the wall; succeeds if a climbable surface with a valid angle is found.</summary>
        public static bool ProbeWall(Vector3 chest, Vector3 towardWall, float distance, int climbMask, int blockMask, float minDeg, float maxDeg, out GrabHit hit)
        {
            hit = default;
            if (!Physics.Raycast(chest, towardWall.normalized, out var h, distance, climbMask | blockMask, QueryTriggerInteraction.Ignore)) return false;
            if (((1 << h.collider.gameObject.layer) & climbMask) == 0) return false;
            if (!AngleOk(h.normal, minDeg, maxDeg)) return false;
            hit = new GrabHit { Point = h.point, Normal = h.normal, Collider = h.collider, Surface = h.collider.GetComponentInParent<ClimbSurface>() };
            return true;
        }

        /// <summary>True if a standing capsule (feet at <paramref name="feet"/>) overlaps nothing on <paramref name="mask"/>.</summary>
        public static bool CapsuleFits(Vector3 feet, float height, float radius, int mask)
        {
            float r = Mathf.Max(0.05f, radius);
            Vector3 bottom = feet + Vector3.up * (r + 0.03f);
            Vector3 top = feet + Vector3.up * Mathf.Max(r + 0.03f, height - r);
            return Physics.OverlapCapsuleNonAlloc(bottom, top, r, Overlaps, mask, QueryTriggerInteraction.Ignore) == 0;
        }

        /// <summary>
        /// Finds a walkable ledge top beyond a wall face (mantle target). <paramref name="aheadDir"/> points into the wall (−normal).
        /// The top must lie between <paramref name="minRise"/> and <paramref name="maxRise"/> above <paramref name="referenceY"/>,
        /// and a standing capsule must fit there (collision-tested clearance).
        /// </summary>
        public static bool TryFindLedge(Vector3 nearPoint, Vector3 aheadDir, float forward, float referenceY, float minRise, float maxRise,
                                        float bodyHeight, float bodyRadius, int blockMask, out Vector3 standFeet)
        {
            standFeet = default;
            Vector3 ahead = Vector3.ProjectOnPlane(aheadDir, Vector3.up);
            if (ahead.sqrMagnitude < 1e-4f) return false;
            ahead.Normalize();

            Vector3 origin = new Vector3(nearPoint.x, referenceY + maxRise + 0.25f, nearPoint.z) + ahead * forward;
            float castLen = (maxRise - minRise) + 0.5f;
            if (!Physics.Raycast(origin, Vector3.down, out var top, castLen, blockMask, QueryTriggerInteraction.Ignore)) return false;
            if (top.normal.y < 0.7f) return false;                                // not walkable
            float rise = top.point.y - referenceY;
            if (rise < minRise || rise > maxRise) return false;
            if (!CapsuleFits(top.point, bodyHeight, bodyRadius * 0.95f, blockMask)) return false; // no room (low ceiling)
            standFeet = top.point;
            return true;
        }
    }
}
