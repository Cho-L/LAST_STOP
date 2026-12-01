using UnityEngine;

namespace LastStop
{
    /// <summary>
    /// Interior layout and combat-judgment values in one place (Docs/Specs/InteriorTopDown.md 6.3, PR-1).
    /// Every value is the current side-view value, unchanged; the top-down rework (PR-2, PR-3) replaces
    /// them here. Positions are local to the interior root. Unless a comment says "approved", a value is a
    /// current, tunable number pending director review (GameDesign.md section 1).
    /// </summary>
    public static class LastStopInteriorLayout
    {
        // ---- layout (side view) ----
        /// <summary>World x offset of the interior root, keeping it away from the exterior world.</summary>
        public const float WorldOffsetX = 100f;
        public static readonly Vector2 PlayerStart = new(5.8f, -1.55f);
        public static readonly Vector2 CorePosition = new(4.75f, -1.45f);
        /// <summary>Where an enemy appears when it enters the bus.</summary>
        public static readonly Vector2 DoorEntry = new(-5.75f, -1.55f);
        public const float PlayerMinX = -5.8f;
        public const float PlayerMaxX = 5.8f;
        /// <summary>The side-view player walks on a single line at this height.</summary>
        public const float PlayerLaneY = -1.55f;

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
        /// <summary>Approved ranges 1.35 / 1.55 / 2.0 (InteriorTopDown section 8, item 6). The approved 120/120/180 degree
        /// arcs and the 0.15 first-strike knockback arrive with the top-down PR-2; side view still uses the half-plane test.</summary>
        public const float StrikeOneRange = 1.35f;
        public const float StrikeTwoRange = 1.55f;
        public const float StrikeDamage = 1f;
        public const float StrikeTwoKnockback = 0.25f;
        /// <summary>Third-strike sweep range, approved (InteriorTopDown section 8, item 6).</summary>
        public const float SweepRange = 2f;
        public const int SweepMaxTargets = 3;
        public const float SweepDamage = 2f;
        public const float SweepKnockback = 1f;
        /// <summary>Knockback when the player hits an enemy still in its entry stagger (doorway counter).</summary>
        public const float DoorwayCounterKnockback = 1.15f;
        /// <summary>Side-view facing test: an enemy counts as in front when delta.x * facing is at least this.</summary>
        public const float FacingTolerance = -0.1f;

        // ---- flame skewer (interior) ----
        public const float FlameSkewerReadySeconds = 0.7f;
        public const float FlameSkewerRadius = 2.4f;
    }
}
