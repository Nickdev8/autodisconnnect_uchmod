using System;

namespace AutoDisconnectInactivePlayers.Runtime;

internal sealed class RejoinSnapshot
{
    public RejoinSnapshot(
        string controllerId,
        string? playerKey,
        string? characterId,
        string? skinId,
        int scoreSnapshot,
        string levelToken,
        DateTimeOffset capturedAtUtc)
    {
        ControllerId = controllerId;
        PlayerKey = playerKey;
        CharacterId = characterId;
        SkinId = skinId;
        ScoreSnapshot = scoreSnapshot;
        LevelToken = levelToken;
        CapturedAtUtc = capturedAtUtc;
    }

    public string ControllerId { get; }

    public string? PlayerKey { get; }

    public string? CharacterId { get; }

    public string? SkinId { get; }

    public int ScoreSnapshot { get; }

    public string LevelToken { get; }

    public DateTimeOffset CapturedAtUtc { get; }
}
