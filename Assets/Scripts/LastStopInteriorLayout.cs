using UnityEngine;

namespace LastStop
{
    /// <summary>
    /// Interior layout and combat-judgment values in one place (Docs/Specs/InteriorTopDown.md 6.3).
    /// PR-2 (top-down movement): layout A from InteriorTopDown 2.2 (approved 2026-11-30), 8-way movement
    /// and bat arcs. Enemy reach (0.58 / 0.70) stays the side-view value until PR-3. Positions are local to
    /// the interior root. Unless a comment says "approved", a value is a current, tunable number pending
    /// director review (GameDesign.md section 1).
    /// </summary>
    public static class LastStopInteriorLayout
    {
        // ---- layout A: straight aisle, fixed camera, driver on the right (approved 2026-11-30) ----
        /// <summary>World x offset of the interior root, keeping it away from the exterior world.</summary>
        public const float WorldOffsetX = 100f;
        public static readonly Vector2 PlayerStart = new(4f, 0f);
        public static readonly Vector2 CorePosition = new(2f, 0f);
        /// <summary>Where an enemy appears when it enters the bus. The +-0.6 y jitter arrives with PR-3.
        /// Spec values: the door point (-8.25) sits 0.05 left of EnemyArea.xMin (-8.2), so knockback clamps it there.</summary>
        public static readonly Vector2 DoorEntry = new(-8.25f, 0f);
        /// <summary>Walkable aisle (InteriorTopDown 2.2): x -8.5 to +6.5, y -1.75 to +1.75.</summary>
        public static readonly Rect Aisle = Rect.MinMaxRect(-8.5f, -1.75f, 6.5f, 1.75f);
        /// <summary>Body radii (InteriorTopDown 2.1, proposal adopted 2026-12-01, tunable).</summary>
        public const float PlayerBodyRadius = 0.35f;
        public const float EnemyBodyRadius = 0.30f;
        /// <summary>Core floor ellipse half extents; the player cannot walk into it (proposal adopted 2026-12-01).</summary>
        public static readonly Vector2 CoreFootprint = new(0.85f, 0.45f);
        /// <summary>Player feet stay inside the aisle shrunk by the player radius: x [-8.15, 6.15], y [-1.4, 1.4].</summary>
        public static Rect PlayerArea => Shrink(Aisle, PlayerBodyRadius);
        /// <summary>Knocked-back enemies stay inside the aisle shrunk by the enemy radius.</summary>
        public static Rect EnemyArea => Shrink(Aisle, EnemyBodyRadius);
        // Player speed stays LastStopContentCatalog.RookieGuard.MoveSpeed (5 wu/s, director 2026-12-01).

        // Placeholder colour blocks until the Art A4 tiles arrive (director 2026-12-01).
        public static readonly Rect FloorBlock = Rect.MinMaxRect(-9f, -3.85f, 9f, 4.5f);
        public static readonly Rect UpperWallBlock = Rect.MinMaxRect(-9f, 3.5f, 9f, 4.5f);
        public static readonly Rect LowerWallBlock = Rect.MinMaxRect(-9f, -3.85f, 9f, -3.5f);
        public static readonly Rect UpperSeatBlock = Rect.MinMaxRect(-8.5f, 1.75f, 6.5f, 3.5f);
        public static readonly Rect LowerSeatBlock = Rect.MinMaxRect(-8.5f, -3.5f, 6.5f, -1.75f);
        public static readonly Rect DoorBlock = Rect.MinMaxRect(-9.25f, -1f, -8.75f, 1f);
        public static readonly Rect DriverBlock = Rect.MinMaxRect(6.5f, -3.5f, 9f, 3.5f);

        private static Rect Shrink(Rect area, float by) =>
            Rect.MinMaxRect(area.xMin + by, area.yMin + by, area.xMax - by, area.yMax - by);

        // ---- intrusion ----
        /// <summary>An exterior enemy touches the bus when |dx| and |dy| from the bus centre are below these.</summary>
        public const float BusContactHalfWidth = 2.15f;
        public const float BusContactHalfHeight = 0.85f;
        /// <summary>Entry stagger; approved until the difficulty system sets 2 / 1 / 0 s (GameDesign 1.4).</summary>
        public const float DoorwayStaggerSeconds = 0.6f;

        // ---- interior enemy attacks on the shared HP pool ----
        /// <summary>Centre-distance reach (side view). Approved top-down values: player 0.75, core edge 0.35.</summary>
        public const float EnemyPlayerReach = 0.58f;
        public const float EnemyCoreReach = 0.70f;
        public const float EnemyAttackIntervalSeconds = 0.8f;
        public const float EnemyHitDamage = 7f;

        // ---- player bat attacks ----
        /// <summary>Approved ranges 1.35 / 1.55 / 2.0 and arcs 120 / 120 / 180 degrees (InteriorTopDown section 8, item 6).</summary>
        public const float StrikeOneRange = 1.35f;
        public const float StrikeTwoRange = 1.55f;
        public const float StrikeHalfAngleDegrees = 60f;
        public const float SweepHalfAngleDegrees = 90f;
        public const float StrikeDamage = 1f;
        /// <summary>First-strike knockback, approved 2026-11-30 (InteriorTopDown section 8, item 6).</summary>
        public const float StrikeOneKnockback = 0.15f;
        public const float StrikeTwoKnockback = 0.25f;
        /// <summary>Third-strike sweep range, approved (InteriorTopDown section 8, item 6). Hits the nearest targets first.</summary>
        public const float SweepRange = 2f;
        public const int SweepMaxTargets = 3;
        public const float SweepDamage = 2f;
        public const float SweepKnockback = 1f;
        /// <summary>Knockback when the player hits an enemy still in its entry stagger (doorway counter).</summary>
        public const float DoorwayCounterKnockback = 1.15f;

        // ---- flame skewer (interior) ----
        public const float FlameSkewerReadySeconds = 0.7f;
        public const float FlameSkewerRadius = 2.4f;
    }
}
