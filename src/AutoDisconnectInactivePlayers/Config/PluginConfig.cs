using System;
using BepInEx.Configuration;

namespace AutoDisconnectInactivePlayers.Config;

internal sealed class PluginConfig
{
    public PluginConfig(ConfigFile configFile)
    {
        InactivityTimeoutSeconds = configFile.Bind(
            "General",
            "inactivityTimeoutSeconds",
            90d,
            new ConfigDescription("Seconds without controller input before a player is marked inactive during gameplay."));

        KillBeforeRemoval = configFile.Bind(
            "General",
            "killBeforeRemoval",
            true,
            new ConfigDescription("If true, alive players are killed before they are removed from the active level roster."));

        DebugLogging = configFile.Bind(
            "General",
            "debugLogging",
            true,
            new ConfigDescription("Emit verbose logging for input detection, inactivity transitions, and reverse-engineering probes."));
    }

    public ConfigEntry<double> InactivityTimeoutSeconds { get; }

    public ConfigEntry<bool> KillBeforeRemoval { get; }

    public ConfigEntry<bool> DebugLogging { get; }

    public TimeSpan InactivityTimeout => TimeSpan.FromSeconds(Math.Max(1d, InactivityTimeoutSeconds.Value));
}
