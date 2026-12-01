namespace LastStop.Tests
{
    /// <summary>
    /// Test categories for the rule baseline (decided 2026-12-01):
    /// Rule = director-approved rule that must survive the rework; a failure is a regression.
    /// CurrentBuild = current side-view build behaviour that the approved design will replace;
    ///   rewrite or delete these in the rework PRs (Docs/Specs/InteriorTopDown.md 6.6, Docs/Specs/BusCapacity.md).
    /// Tuning = a current number that is not director-approved (7 damage, 0.8 s interval, +25 HP, ...).
    /// A test carries exactly one category; Rule tests never assert Tuning numbers.
    /// Run in batchmode: the game reads the real keyboard, so key presses in an interactive Editor run
    /// (1-3, Tab, Space, R) can change the result.
    /// </summary>
    public static class TestCategories
    {
        public const string Rule = "Rule";
        public const string CurrentBuild = "CurrentBuild";
        public const string Tuning = "Tuning";
    }
}
