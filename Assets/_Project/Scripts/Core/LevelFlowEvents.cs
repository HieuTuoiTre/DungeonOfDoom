using System;

namespace DungeonOfDoom
{
    /// <summary>
    /// Level outcome events decoupled from UI and GameManager.
    /// </summary>
    public static class LevelFlowEvents
    {
        public static event Action OnPlayerDefeated;
        public static event Action OnLevelCompleted;

        public static void RaisePlayerDefeated() => OnPlayerDefeated?.Invoke();
        public static void RaiseLevelCompleted() => OnLevelCompleted?.Invoke();
    }
}
