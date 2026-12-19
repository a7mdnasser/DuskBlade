namespace Duskblade
{
    /// <summary>
    /// Single place for scene names, sorting layer names and resource paths.
    /// </summary>
    public static class GameConfig
    {
        // ---- Scene names (must match the scenes in Build Settings)
        public const string MainMenu = "MainMenu";
        public const string Level1 = "Level1_Court";
        public const string Level2 = "Level2_Sanctum";
        public const string Level3 = "Level3_Vault";
        public const string Win = "WinScreen";
        public const string Lose = "LoseScreen";

        public static readonly string[] LevelScenes = { Level1, Level2, Level3 };

        // ---- Sorting layer names (created by the builder tool)
        public static class Sorting
        {
            public const string Background = "Background";
            public const string Midground = "Midground";
            public const string Ground = "Ground";
            public const string Props = "Props";
            public const string Characters = "Characters";
            public const string Effects = "Effects";
            public const string Foreground = "Foreground";
            public const string UI = "UI";
        }

        // ---- Resources paths (files live in Assets/Resources/Audio/...)
        public static class Res
        {
            public const string MusicMenu = "Audio/Music/music_menu";
            public const string MusicCourt = "Audio/Music/music_court";
            public const string MusicSanctum = "Audio/Music/music_sanctum";

            public const string Jump = "Audio/SFX/jump";
            public const string Land = "Audio/SFX/land";
            public const string Step = "Audio/SFX/footstep";
            public const string Throw = "Audio/SFX/throw";
            public const string DaggerHit = "Audio/SFX/dagger_hit";
            public const string Takedown = "Audio/SFX/takedown";
            public const string Detect = "Audio/SFX/detect";
            public const string Suspicious = "Audio/SFX/suspicious";
            public const string Alert = "Audio/SFX/alert";
            public const string Hurt = "Audio/SFX/hurt";
            public const string Sigil = "Audio/SFX/sigil";
            public const string Key = "Audio/SFX/key";
            public const string GateOpen = "Audio/SFX/gate_open";
            public const string Click = "Audio/SFX/click";
            public const string Win = "Audio/SFX/win";
            public const string Lose = "Audio/SFX/lose";
        }
    }
}
