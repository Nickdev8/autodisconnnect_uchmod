using System;

namespace AutoDisconnectInactivePlayers.Runtime;

internal sealed class PhaseTracker
{
    public GameLogicPhase CurrentPhase { get; private set; } = GameLogicPhase.Lobby;

    public string CurrentLevelToken { get; private set; } = string.Empty;

    public bool IsGameplayPhase => CurrentPhase == GameLogicPhase.GameplayPhase;

    public void UpdatePhase(GameLogicPhase phase, string? levelToken = null)
    {
        CurrentPhase = phase;

        if (!string.IsNullOrWhiteSpace(levelToken))
        {
            CurrentLevelToken = levelToken!;
        }

        if (phase == GameLogicPhase.Lobby)
        {
            CurrentLevelToken = string.Empty;
        }
    }

    public bool AdvanceToNewLevel(string levelToken)
    {
        if (string.Equals(CurrentLevelToken, levelToken, StringComparison.Ordinal))
        {
            CurrentPhase = GameLogicPhase.GameplayPhase;
            return false;
        }

        CurrentLevelToken = levelToken;
        CurrentPhase = GameLogicPhase.GameplayPhase;
        return true;
    }
}
