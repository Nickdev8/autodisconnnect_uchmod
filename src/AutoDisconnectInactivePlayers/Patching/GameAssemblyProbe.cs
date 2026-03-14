using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Logging;

namespace AutoDisconnectInactivePlayers.Patching;

internal sealed class ProbeReport
{
    public ProbeReport(IReadOnlyList<string> playerTypes, IReadOnlyList<string> inputTypes, IReadOnlyList<string> gamePhaseTypes, IReadOnlyList<string> lifecycleMethods)
    {
        PlayerTypes = playerTypes;
        InputTypes = inputTypes;
        GamePhaseTypes = gamePhaseTypes;
        LifecycleMethods = lifecycleMethods;
    }

    public IReadOnlyList<string> PlayerTypes { get; }

    public IReadOnlyList<string> InputTypes { get; }

    public IReadOnlyList<string> GamePhaseTypes { get; }

    public IReadOnlyList<string> LifecycleMethods { get; }

    public void Log(ManualLogSource logger)
    {
        logger.LogInfo($"Assembly probe: player type candidates => {Format(PlayerTypes)}");
        logger.LogInfo($"Assembly probe: input type candidates => {Format(InputTypes)}");
        logger.LogInfo($"Assembly probe: game phase candidates => {Format(GamePhaseTypes)}");
        logger.LogInfo($"Assembly probe: lifecycle method candidates => {Format(LifecycleMethods)}");
    }

    private static string Format(IReadOnlyList<string> values)
    {
        return values.Count == 0 ? "<none>" : string.Join(", ", values);
    }
}

internal static class GameAssemblyProbe
{
    private const int MaxCandidates = 10;

    public static ProbeReport Probe(ManualLogSource logger)
    {
        var assembly = AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(candidate => string.Equals(candidate.GetName().Name, "Assembly-CSharp", StringComparison.Ordinal));

        if (assembly is null)
        {
            logger.LogWarning("Assembly-CSharp is not loaded yet; patch target discovery is deferred.");
            return new ProbeReport(Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());
        }

        Type[] types;

        try
        {
            types = assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            types = exception.Types.Where(type => type is not null).Cast<Type>().ToArray();
        }

        return new ProbeReport(
            FindTypeCandidates(types, "player", "controller", "character", "skin"),
            FindTypeCandidates(types, "input", "controller", "rewired", "incontrol"),
            FindTypeCandidates(types, "game", "round", "level", "match", "treehouse", "build", "phase"),
            FindMethodCandidates(types, "join", "leave", "remove", "disconnect", "die", "kill", "death", "score", "build", "place"));
    }

    private static IReadOnlyList<string> FindTypeCandidates(IEnumerable<Type> types, params string[] keywords)
    {
        return types
            .Select(type => new
            {
                Type = type,
                Score = Score(type.FullName ?? type.Name, keywords) + ScoreMembers(type, keywords),
            })
            .Where(candidate => candidate.Score > 0)
            .OrderByDescending(candidate => candidate.Score)
            .ThenBy(candidate => candidate.Type.FullName, StringComparer.Ordinal)
            .Take(MaxCandidates)
            .Select(candidate => candidate.Type.FullName ?? candidate.Type.Name)
            .ToArray();
    }

    private static IReadOnlyList<string> FindMethodCandidates(IEnumerable<Type> types, params string[] keywords)
    {
        return types
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)
                .Select(method => new
                {
                    Method = method,
                    Score = Score($"{type.FullName}.{method.Name}", keywords),
                }))
            .Where(candidate => candidate.Score > 0)
            .OrderByDescending(candidate => candidate.Score)
            .ThenBy(candidate => candidate.Method.DeclaringType?.FullName, StringComparer.Ordinal)
            .ThenBy(candidate => candidate.Method.Name, StringComparer.Ordinal)
            .Take(MaxCandidates)
            .Select(candidate => $"{candidate.Method.DeclaringType?.FullName}.{candidate.Method.Name}")
            .ToArray();
    }

    private static int ScoreMembers(Type type, IEnumerable<string> keywords)
    {
        var score = 0;

        foreach (var member in type.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static))
        {
            score += Score(member.Name, keywords);
        }

        return score;
    }

    private static int Score(string value, IEnumerable<string> keywords)
    {
        var score = 0;

        foreach (var keyword in keywords)
        {
            if (value.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                score++;
            }
        }

        return score;
    }
}
