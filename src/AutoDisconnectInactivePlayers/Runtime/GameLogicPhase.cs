namespace AutoDisconnectInactivePlayers.Runtime;

internal enum GameLogicPhase
{
    Unknown = 0,
    Lobby = 1,
    BuildPhase = 2,
    GameplayPhase = 3,
    LevelTransition = 4,
}
