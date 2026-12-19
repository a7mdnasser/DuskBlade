namespace Duskblade
{
    /// <summary>
    /// Data that survives between scenes (score, current level, objectives).
    /// Static, so no object needs to be carried across scene loads.
    /// </summary>
    public static class GameSession
    {
        public static int LevelIndex;
        public static int Score;
        public static int SigilsThisLevel;
        public static int SigilsTotal;
        public static int Takedowns;
        public static bool HasKey;
        public static float RunTime;

        public static void ResetRun()
        {
            LevelIndex = 0;
            Score = 0;
            SigilsThisLevel = 0;
            SigilsTotal = 0;
            Takedowns = 0;
            HasKey = false;
            RunTime = 0f;
        }

        public static void BeginLevel(int index)
        {
            LevelIndex = index;
            SigilsThisLevel = 0;
            HasKey = false;
        }

        public static string CurrentLevelScene
        {
            get
            {
                if (LevelIndex < 0 || LevelIndex >= GameConfig.LevelScenes.Length)
                {
                    return GameConfig.Level1;
                }
                return GameConfig.LevelScenes[LevelIndex];
            }
        }

        public static bool HasNextLevel
        {
            get { return LevelIndex + 1 < GameConfig.LevelScenes.Length; }
        }
    }
}
