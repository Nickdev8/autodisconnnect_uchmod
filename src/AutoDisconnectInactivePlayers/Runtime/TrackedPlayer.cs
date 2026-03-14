using System;

namespace AutoDisconnectInactivePlayers.Runtime;

internal enum PlayerActivityState
{
    Active = 0,
    PendingRemoval = 1,
    Removed = 2,
}

internal sealed class TrackedPlayer
{
    public TrackedPlayer(string controllerId, string? playerKey, DateTimeOffset observedAtUtc)
    {
        ControllerId = controllerId;
        PlayerKey = playerKey;
        LastInputUtc = observedAtUtc;
        State = PlayerActivityState.Active;
    }

    public string ControllerId { get; }

    public string? PlayerKey { get; private set; }

    public string? CharacterId { get; private set; }

    public string? SkinId { get; private set; }

    public int ScoreSnapshot { get; private set; }

    public bool IsAlive { get; private set; } = true;

    public DateTimeOffset LastInputUtc { get; private set; }

    public PlayerActivityState State { get; private set; }

    public void Touch(DateTimeOffset observedAtUtc, string? playerKey = null)
    {
        LastInputUtc = observedAtUtc;
        State = PlayerActivityState.Active;

        if (!string.IsNullOrWhiteSpace(playerKey))
        {
            PlayerKey = playerKey;
        }
    }

    public void UpdateIdentity(string? playerKey, string? characterId, string? skinId, int? scoreSnapshot, bool? isAlive)
    {
        if (!string.IsNullOrWhiteSpace(playerKey))
        {
            PlayerKey = playerKey;
        }

        if (!string.IsNullOrWhiteSpace(characterId))
        {
            CharacterId = characterId;
        }

        if (!string.IsNullOrWhiteSpace(skinId))
        {
            SkinId = skinId;
        }

        if (scoreSnapshot.HasValue)
        {
            ScoreSnapshot = scoreSnapshot.Value;
        }

        if (isAlive.HasValue)
        {
            IsAlive = isAlive.Value;
        }
    }

    public bool TryMarkPendingRemoval()
    {
        if (State != PlayerActivityState.Active)
        {
            return false;
        }

        State = PlayerActivityState.PendingRemoval;
        return true;
    }

    public void MarkRemoved()
    {
        State = PlayerActivityState.Removed;
        IsAlive = false;
    }

    public void MarkAlive(bool isAlive)
    {
        IsAlive = isAlive;
    }

    public void RestoreFromRejoin(DateTimeOffset observedAtUtc, RejoinSnapshot snapshot)
    {
        PlayerKey = snapshot.PlayerKey;
        CharacterId = snapshot.CharacterId;
        SkinId = snapshot.SkinId;
        ScoreSnapshot = snapshot.ScoreSnapshot;
        LastInputUtc = observedAtUtc;
        State = PlayerActivityState.Active;
        IsAlive = true;
    }

    public RejoinSnapshot CreateSnapshot(string levelToken, DateTimeOffset observedAtUtc)
    {
        return new RejoinSnapshot(
            ControllerId,
            PlayerKey,
            CharacterId,
            SkinId,
            ScoreSnapshot,
            levelToken,
            observedAtUtc);
    }
}
