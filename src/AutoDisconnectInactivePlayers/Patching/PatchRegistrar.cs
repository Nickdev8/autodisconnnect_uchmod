using BepInEx.Logging;
using HarmonyLib;

namespace AutoDisconnectInactivePlayers.Patching;

internal sealed class PatchRegistrar
{
    private readonly Harmony _harmony;
    private readonly ManualLogSource _logger;

    public PatchRegistrar(Harmony harmony, ManualLogSource logger)
    {
        _harmony = harmony;
        _logger = logger;
    }

    public void Apply()
    {
        var report = GameAssemblyProbe.Probe(_logger);
        report.Log(_logger);
        _logger.LogInfo("Harmony scaffold initialized. Exact gameplay patch targets remain in probe mode until Assembly-CSharp player lifecycle methods are mapped.");
    }

    public void Remove()
    {
        _harmony.UnpatchAll(_harmony.Id);
    }
}
