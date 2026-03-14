using System;
using AutoDisconnectInactivePlayers.Config;
using AutoDisconnectInactivePlayers.Patching;
using AutoDisconnectInactivePlayers.Runtime;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

namespace AutoDisconnectInactivePlayers;

[BepInPlugin(PluginMetadata.Guid, PluginMetadata.Name, PluginMetadata.Version)]
public sealed class AutoDisconnectInactivePlayersPlugin : BaseUnityPlugin
{
    private PluginConfig? _config;
    private Harmony? _harmony;
    private PatchRegistrar? _patchRegistrar;
    private PhaseTracker? _phaseTracker;
    private PlayerTracker? _playerTracker;

    private new ManualLogSource Logger => base.Logger;

    private void Awake()
    {
        _config = new PluginConfig(Config);
        _phaseTracker = new PhaseTracker();
        _playerTracker = new PlayerTracker();
        _harmony = new Harmony(PluginMetadata.Guid);
        _patchRegistrar = new PatchRegistrar(_harmony, Logger);

        Logger.LogInfo($"{PluginMetadata.Name} {PluginMetadata.Version} loading.");
        Logger.LogInfo($"Config: inactivityTimeoutSeconds={_config.InactivityTimeoutSeconds.Value}, killBeforeRemoval={_config.KillBeforeRemoval.Value}, debugLogging={_config.DebugLogging.Value}");

        _patchRegistrar.Apply();
    }

    private void Update()
    {
        if (_config is null || _phaseTracker is null || _playerTracker is null)
        {
            return;
        }

        if (!_phaseTracker.IsGameplayPhase)
        {
            return;
        }

        var inactivePlayers = _playerTracker.GetInactivePlayers(DateTimeOffset.UtcNow, _config.InactivityTimeout);

        foreach (var inactivePlayer in inactivePlayers)
        {
            MarkInactive(inactivePlayer.ControllerId);
        }
    }

    private void OnDestroy()
    {
        _patchRegistrar?.Remove();
    }

    internal void DetectInput(object? controllerId, object? playerKey = null)
    {
        if (_config is null || _playerTracker is null || _phaseTracker is null)
        {
            return;
        }

        if (!TryNormalizeKey(controllerId, out var controllerKey))
        {
            return;
        }

        var normalizedPlayerKey = NormalizeKey(playerKey);
        var observedAtUtc = DateTimeOffset.UtcNow;

        _playerTracker.TrackInput(controllerKey, normalizedPlayerKey, observedAtUtc);

        if (_phaseTracker.IsGameplayPhase &&
            _playerTracker.TryConsumeRejoin(controllerKey, _phaseTracker.CurrentLevelToken, observedAtUtc, out var snapshot))
        {
            HandleRejoin(snapshot, isNewController: false);
            return;
        }

        if (_config.DebugLogging.Value)
        {
            Logger.LogInfo($"Input detected for controller={controllerKey}, playerKey={normalizedPlayerKey ?? "<unknown>"}, phase={_phaseTracker.CurrentPhase}");
        }
    }

    internal void MarkInactive(string controllerId)
    {
        if (_config is null || _playerTracker is null)
        {
            return;
        }

        if (!_playerTracker.TryMarkPendingRemoval(controllerId, out var trackedPlayer) || trackedPlayer is null)
        {
            return;
        }

        Logger.LogInfo($"Player inactivity detected: controller={trackedPlayer.ControllerId}, playerKey={trackedPlayer.PlayerKey ?? "<unknown>"}");

        if (_config.KillBeforeRemoval.Value && trackedPlayer.IsAlive)
        {
            KillPlayer(trackedPlayer.ControllerId);
            return;
        }

        RemovePlayer(trackedPlayer.ControllerId);
    }

    internal void KillPlayer(string controllerId)
    {
        if (_playerTracker is null)
        {
            return;
        }

        _playerTracker.UpdateIdentity(controllerId, playerKey: null, characterId: null, skinId: null, scoreSnapshot: null, isAlive: false);
        Logger.LogInfo($"Player killed for inactivity: controller={controllerId}");

        // This is intentionally conservative until exact player lifecycle methods are mapped.
        RemovePlayer(controllerId);
    }

    internal void RemovePlayer(string controllerId)
    {
        if (_playerTracker is null || _phaseTracker is null)
        {
            return;
        }

        if (!_phaseTracker.IsGameplayPhase)
        {
            Logger.LogDebug($"Skipped removal for controller={controllerId} because phase={_phaseTracker.CurrentPhase}");
            return;
        }

        if (_playerTracker.TryRemove(controllerId, _phaseTracker.CurrentLevelToken, DateTimeOffset.UtcNow, out var snapshot) && snapshot is not null)
        {
            Logger.LogInfo($"Player removed: controller={snapshot.ControllerId}, playerKey={snapshot.PlayerKey ?? "<unknown>"}, levelToken={snapshot.LevelToken}");
        }
    }

    internal void HandleRejoin(RejoinSnapshot? snapshot, bool isNewController)
    {
        if (snapshot is null)
        {
            return;
        }

        if (isNewController)
        {
            Logger.LogInfo($"New controller joined mid-level: controller={snapshot.ControllerId}, assignedRandomIdentity=true");
            return;
        }

        Logger.LogInfo($"Player rejoined: controller={snapshot.ControllerId}, playerKey={snapshot.PlayerKey ?? "<unknown>"}, scoreSnapshot={snapshot.ScoreSnapshot}, skin={snapshot.SkinId ?? "<unknown>"}");
    }

    internal void UpdatePlayerIdentity(object? controllerId, object? playerKey, object? characterId, object? skinId, int? scoreSnapshot, bool? isAlive)
    {
        if (_playerTracker is null)
        {
            return;
        }

        if (!TryNormalizeKey(controllerId, out var controllerKey))
        {
            return;
        }

        _playerTracker.UpdateIdentity(
            controllerKey,
            NormalizeKey(playerKey),
            NormalizeKey(characterId),
            NormalizeKey(skinId),
            scoreSnapshot,
            isAlive);
    }

    internal void SetPhase(GameLogicPhase phase, string? levelToken = null)
    {
        if (_phaseTracker is null || _playerTracker is null)
        {
            return;
        }

        if (phase == GameLogicPhase.LevelTransition)
        {
            _playerTracker.ClearRejoinSnapshots();
            Logger.LogInfo("Level transition detected; cleared stored rejoin score data.");
        }

        _phaseTracker.UpdatePhase(phase, levelToken);

        if (_config?.DebugLogging == null || !_config.DebugLogging.Value)
        {
            return;
        }

        Logger.LogInfo($"Phase updated: phase={_phaseTracker.CurrentPhase}, levelToken={_phaseTracker.CurrentLevelToken}");
    }

    internal void StartGameplayLevel(string levelToken)
    {
        if (_phaseTracker is null || _playerTracker is null)
        {
            return;
        }

        var isNewLevel = _phaseTracker.AdvanceToNewLevel(levelToken);

        if (isNewLevel)
        {
            _playerTracker.ClearRejoinSnapshots();
            Logger.LogInfo($"New level detected: levelToken={levelToken}. Cleared score restoration cache.");
        }
    }

    private static string? NormalizeKey(object? value)
    {
        return value?.ToString()?.Trim();
    }

    private static bool TryNormalizeKey(object? value, out string normalized)
    {
        normalized = NormalizeKey(value) ?? string.Empty;
        return normalized.Length > 0;
    }
}
