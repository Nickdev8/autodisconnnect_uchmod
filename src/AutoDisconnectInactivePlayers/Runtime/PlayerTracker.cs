using System;
using System.Collections.Generic;
using System.Linq;

namespace AutoDisconnectInactivePlayers.Runtime;

internal sealed class PlayerTracker
{
    private readonly object _sync = new();
    private readonly Dictionary<string, TrackedPlayer> _playersByController = new(StringComparer.Ordinal);
    private readonly Dictionary<string, RejoinSnapshot> _rejoinSnapshotsByController = new(StringComparer.Ordinal);

    public TrackedPlayer TrackInput(string controllerId, string? playerKey, DateTimeOffset observedAtUtc)
    {
        lock (_sync)
        {
            if (!_playersByController.TryGetValue(controllerId, out var trackedPlayer))
            {
                trackedPlayer = new TrackedPlayer(controllerId, playerKey, observedAtUtc);
                _playersByController[controllerId] = trackedPlayer;
                return trackedPlayer;
            }

            trackedPlayer.Touch(observedAtUtc, playerKey);
            return trackedPlayer;
        }
    }

    public void UpdateIdentity(string controllerId, string? playerKey, string? characterId, string? skinId, int? scoreSnapshot, bool? isAlive)
    {
        lock (_sync)
        {
            if (!_playersByController.TryGetValue(controllerId, out var trackedPlayer))
            {
                trackedPlayer = new TrackedPlayer(controllerId, playerKey, DateTimeOffset.UtcNow);
                _playersByController[controllerId] = trackedPlayer;
            }

            trackedPlayer.UpdateIdentity(playerKey, characterId, skinId, scoreSnapshot, isAlive);
        }
    }

    public IReadOnlyList<TrackedPlayer> GetInactivePlayers(DateTimeOffset nowUtc, TimeSpan timeout)
    {
        lock (_sync)
        {
            return _playersByController.Values
                .Where(player => player.State == PlayerActivityState.Active && nowUtc - player.LastInputUtc >= timeout)
                .ToArray();
        }
    }

    public bool TryMarkPendingRemoval(string controllerId, out TrackedPlayer? trackedPlayer)
    {
        lock (_sync)
        {
            if (!_playersByController.TryGetValue(controllerId, out trackedPlayer))
            {
                return false;
            }

            return trackedPlayer.TryMarkPendingRemoval();
        }
    }

    public bool TryRemove(string controllerId, string levelToken, DateTimeOffset observedAtUtc, out RejoinSnapshot? snapshot)
    {
        lock (_sync)
        {
            if (!_playersByController.TryGetValue(controllerId, out var trackedPlayer))
            {
                snapshot = null;
                return false;
            }

            trackedPlayer.MarkRemoved();
            snapshot = trackedPlayer.CreateSnapshot(levelToken, observedAtUtc);
            _rejoinSnapshotsByController[controllerId] = snapshot;
            return true;
        }
    }

    public bool TryConsumeRejoin(string controllerId, string levelToken, DateTimeOffset observedAtUtc, out RejoinSnapshot? snapshot)
    {
        lock (_sync)
        {
            if (!_rejoinSnapshotsByController.TryGetValue(controllerId, out snapshot))
            {
                return false;
            }

            if (!string.Equals(snapshot.LevelToken, levelToken, StringComparison.Ordinal))
            {
                return false;
            }

            _rejoinSnapshotsByController.Remove(controllerId);

            if (_playersByController.TryGetValue(controllerId, out var trackedPlayer))
            {
                trackedPlayer.RestoreFromRejoin(observedAtUtc, snapshot);
            }
            else
            {
                trackedPlayer = new TrackedPlayer(controllerId, snapshot.PlayerKey, observedAtUtc);
                trackedPlayer.RestoreFromRejoin(observedAtUtc, snapshot);
                _playersByController[controllerId] = trackedPlayer;
            }

            return true;
        }
    }

    public void ClearRejoinSnapshots()
    {
        lock (_sync)
        {
            _rejoinSnapshotsByController.Clear();
        }
    }
}
