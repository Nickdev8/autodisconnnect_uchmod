# AutoDisconnectInactivePlayers

BepInEx + Harmony scaffold for an Ultimate Chicken Horse mod that removes inactive players during gameplay while staying out of the lobby/treehouse and remaining compatible with EvenMorePlayers.

## Project Layout
```text
.
├── AGENT.md
├── README.md
├── REVERSE_ENGINEERING.md
└── src
    └── AutoDisconnectInactivePlayers
        ├── AutoDisconnectInactivePlayers.cs
        ├── AutoDisconnectInactivePlayers.csproj
        ├── PluginMetadata.cs
        ├── Config
        │   └── PluginConfig.cs
        ├── Patching
        │   ├── GameAssemblyProbe.cs
        │   └── PatchRegistrar.cs
        └── Runtime
            ├── GameLogicPhase.cs
            ├── PhaseTracker.cs
            ├── PlayerTracker.cs
            ├── RejoinSnapshot.cs
            └── TrackedPlayer.cs
```

## What The Scaffold Does Today
- Creates a BepInEx plugin entry point
- Adds config for inactivity timeout, kill-before-removal, and debug logging
- Tracks players by controller id with active, pending removal, and removed states
- Stores same-level rejoin snapshots for character, skin, and score
- Clears rejoin score data on level transition
- Probes `Assembly-CSharp` at runtime for likely player/input/gameplay types without assuming exact class names
- Initializes a Harmony layer in safe probe mode until the exact lifecycle methods are mapped

## What Still Needs Reverse Engineering
- The exact gameplay-only phase transitions
- The exact player lifecycle methods for death registration and active roster removal
- The exact join/rejoin methods and score restore path
- The exact controller/input ownership flow used by Ultimate Chicken Horse and EvenMorePlayers

## Build Instructions
1. Restore packages:
   `dotnet restore src/AutoDisconnectInactivePlayers/AutoDisconnectInactivePlayers.csproj`
2. Build:
   `dotnet build src/AutoDisconnectInactivePlayers/AutoDisconnectInactivePlayers.csproj -c Release`
3. If your game is not installed in the default path from the csproj, override it:
   `dotnet build src/AutoDisconnectInactivePlayers/AutoDisconnectInactivePlayers.csproj -c Release -p:UCHGameDir="/path/to/Ultimate Chicken Horse"`

## Run Instructions
1. Copy the built plugin DLL into:
   `~/.local/share/Steam/steamapps/common/Ultimate Chicken Horse/BepInEx/plugins/`
2. Start Ultimate Chicken Horse.
3. Check the BepInEx log at:
   `~/.local/share/Steam/steamapps/common/Ultimate Chicken Horse/BepInEx/LogOutput.log`
4. Confirm the plugin loads and the assembly probe prints candidate player/input/gameplay types.

## Config Entries
The plugin creates these BepInEx config values:
- `inactivityTimeoutSeconds = 90`
- `killBeforeRemoval = true`
- `debugLogging = true`

## Example Logs
```text
[Info   :AutoDisconnectInactivePlayers] AutoDisconnectInactivePlayers 0.1.0 loading.
[Info   :AutoDisconnectInactivePlayers] Config: inactivityTimeoutSeconds=90, killBeforeRemoval=True, debugLogging=True
[Info   :AutoDisconnectInactivePlayers] Assembly probe: player type candidates => ...
[Info   :AutoDisconnectInactivePlayers] Assembly probe: input type candidates => ...
[Info   :AutoDisconnectInactivePlayers] Harmony scaffold initialized. Exact gameplay patch targets remain in probe mode until Assembly-CSharp player lifecycle methods are mapped.
[Info   :AutoDisconnectInactivePlayers] Player inactivity detected: controller=3, playerKey=Player_3
[Info   :AutoDisconnectInactivePlayers] Player killed for inactivity: controller=3
[Info   :AutoDisconnectInactivePlayers] Player removed: controller=3, playerKey=Player_3, levelToken=IceBerg_12
[Info   :AutoDisconnectInactivePlayers] Player rejoined: controller=3, playerKey=Player_3, scoreSnapshot=42, skin=Raccoon_Blue
```

## Next Reverse-Engineering Step
Use [REVERSE_ENGINEERING.md](REVERSE_ENGINEERING.md) and inspect the real gameplay owners in this order:
- `Character.KillCharacter`, `Character.SetDead`, `Character.SetupDeath`
- `GamePlayer.RemovePlayer`, `CmdRemovePlayer`, `RpcRemovePlayer`
- `Controller.RemovePlayer`, `Controller.AddPlayer`
- `PlayerManager.RemovePlayer`, `PlayerManager.AddPlayer`
- `NetworkPlayerTracker.RemoveGamePlayer`, `AddGamePlayer`
- `GameControl.get_Phase`, `ReceiveEvent`, `RpcStartPhase`
- `VersusControl.ChangeToPlayPhaseDelayed`, `SetupPlacementCursors`, `resetTurnOrders`
- `ScoreKeeper.GetPlayerTotal`, `AddPointsDirectly`, `MarkPlayerDisconnected`

Do not touch `LevelSelectController`, `LobbyManager`, or `Matchmaker` for gameplay removal logic. Those are the main lobby/treehouse exclusion surfaces.
