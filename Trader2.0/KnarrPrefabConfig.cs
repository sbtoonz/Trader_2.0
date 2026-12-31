namespace Trader20
{
    /// <summary>
    /// Configuration for switching between Knarr prefab versions via compile-time defines
    /// </summary>
    public static class KnarrPrefabConfig
    {
#if USE_KNARR_REFACTOR
        // Debug build: Uses refactored Knarr with Odin UI
        private const string PREFAB_NAME = "Knarr_Refactor";
        private const string VERSION_NAME = "REFACTORED";
#else
        // Release build: Uses original Knarr with NewTrader
        private const string PREFAB_NAME = "Knarr";
        private const string VERSION_NAME = "ORIGINAL";
#endif

        /// <summary>
        /// Gets the prefab name based on build configuration
        /// Debug builds use "Knarr_Refactor", Release builds use "Knarr"
        /// </summary>
        public static string GetPrefabName()
        {
            Trader20.knarrlogger.LogInfo($"[KnarrPrefabConfig] Loading {VERSION_NAME} prefab: {PREFAB_NAME}");
            return PREFAB_NAME;
        }

        /// <summary>
        /// Check if refactored version is being used
        /// </summary>
        public static bool IsUsingRefactored()
        {
#if USE_KNARR_REFACTOR
            return true;
#else
            return false;
#endif
        }
    }
}
