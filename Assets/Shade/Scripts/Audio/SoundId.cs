namespace Shade.Audio
{
    /// <summary>
    /// Every sound the game can play. Values are explicit and append-only: the SoundBank asset stores the number,
    /// so reordering or renaming the enum would silently remap clips.
    /// </summary>
    public enum SoundId
    {
        None = 0,
        // player movement
        Footstep = 1, Jump = 2, DoubleJump = 3, WallJump = 4, WallSlideLoop = 5, Dash = 6, LandSoft = 7, LandHard = 8,
        // combat
        KatanaSwing = 10, EnemyHit = 11, EnemyDeath = 12, EnemyKill = 13, PlayerHurt = 14, PlayerDeath = 15,
        HeartLost = 16, Block = 17,
        // level
        CheckpointIgnite = 20, GoalReached = 21, TrapWarn = 22, TrapExtend = 23, TrapRetract = 24,
        CrumbleShake = 25, CrumbleFall = 26, SawLoop = 27,
        // enemy voices
        BoarSnort = 30, CrowCaw = 31, ToadJump = 32, ToadLand = 33,
        // interface
        UiSelect = 40, UiConfirm = 41, UiBack = 42, UiOpen = 43, UiClose = 44, TitleStart = 45,
        // music and ambience
        MusicTheme = 50, AmbWind = 51, AmbCrickets = 52,
    }
}
