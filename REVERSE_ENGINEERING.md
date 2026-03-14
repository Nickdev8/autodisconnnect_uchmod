# Reverse Engineering Targets

This file captures the strongest candidate types and methods discovered from `Assembly-CSharp.dll` and `MorePlayersMod.dll` for the `AutoDisconnectInactivePlayers` mod.

## High-Confidence Gameplay Types
- `Controller`
  - `AddPlayer`
  - `RemovePlayer`
  - `ClearPlayers`
  - `Disconnect`
- `PlayerManager`
  - `AddPlayer`
  - `RemovePlayer`
  - `ClearAllPlayers`
  - `get_NumPlayers`
- `GamePlayer`
  - `InitPlayer`
  - `RemovePlayer`
  - `CmdRemovePlayer`
  - `RpcRemovePlayer`
  - `RpcKillPlayer`
  - `SetInPhase`
- `Character`
  - `KillCharacter`
  - `SetupDeath`
  - `SetDead`
  - `SetDying`
  - `Respawn`
  - `get_IsControllerAFK`
  - `get_HasExceededAFKLimit`
  - `get_TimeSpentAFK`
- `Cursor`
  - `get_IsControllerAFK`
  - `get_TimeSpentAFK`
  - `ResetInput`
  - `Pause`
  - `Hide`
  - `Freeze`
  - `Disable`
- `PiecePlacementCursor`
  - `ClearCurrentPiece`
  - `PickupPiece`
  - `SetPiece`
  - `WaitForPlacement`

## Gameplay Phase Detection
- `GameControl`
  - `get_Phase`
  - `set_Phase`
  - `DoPlaceMode`
  - `DoPlayMode`
  - `RpcStartPhase`
  - `ReceiveEvent`
  - `resetTurnOrders`
  - `get_CurrentPlayerQueue`
- `VersusControl`
  - `ChangeToPlayPhaseDelayed`
  - `DoPlaceMode`
  - `DoPlayMode`
  - `SetupPlacementCursors`
  - `OnRemainingPlacementsChanged`
  - `resetTurnOrders`

## Lobby/Treehouse Exclusion Surfaces
- `LevelSelectController`
  - `setupLobby`
  - `SetupLobbyAfterWait`
  - `TryAddLocalPlayer`
  - `AddLocalPlayer`
  - `RpcRemovePlayer`
  - `ResetCharacter`
  - `IsCharacterTaken`
- `LobbyManager`
  - `GetLobbyPlayers`
  - `RemoveLobbyPlayer`
  - `OnServerRemovePlayer`
- `Matchmaker`
  - `IsInLobby`
  - `get_InTreehouse`
  - `LeaveLobby`
  - `JoinLobby`

## Score and Rejoin Targets
- `ScoreKeeper`
  - `GetPlayerTotal`
  - `AddPointsDirectly`
  - `MarkPlayerDisconnected`
  - `ClearScore`
- `Scoreboard`
  - `GetPlayerScore`
  - `SetPlayerScore`
  - `IncrementPlayerScore`
- `GraphScoreBoard`
  - `MarkPlayerDisconnected`
  - `SetPlayerCount`
  - `SetPlayerCharacter`

## Network Membership Targets
- `NetworkPlayerTracker`
  - `AddGamePlayer`
  - `RemoveGamePlayer`
  - `AddLobbyPlayer`
  - `RemoveLobbyPlayer`
  - `RemovePlayer`
  - `GetGamePlayer`
  - `GetLobbyPlayer`
  - `GetPlayerInfo`

## EvenMorePlayers Collision Surfaces
These are the highest-risk places to patch carelessly because `MorePlayersMod.dll` already modifies them:
- `MorePlayers.ControllerRemovePlayerPatch`
- `MorePlayers.ControllerClearPlayersPatch`
- `MorePlayers.GameControlReceiveEventDropInputPlayerNumber0Patch`
- `MorePlayers.VersusControlHandleEventCtorPatch`
- `MorePlayers.GraphScoreBoardMarkPlayerDisconnectedCtorPatch`
- `MorePlayers.LevelSelectControllerSetupLobbyAfterWaitCtorPatch`
- `MorePlayers.LevelSelectControllerIsCharacterTakenCtorPatch`
- `MorePlayers.LevelSelectControllerSetupControllerCtorPatch`
- `MorePlayers.LevelSelectControllerStartCtorPatch`
- `MorePlayers.LobbyPlayerCmdRequestPickCharacterCtorPatch`
- `MorePlayers.LobbyPlayerDoCharacterPickedEventCtorPatch`
- `MorePlayers.LobbyPlayerRpcRequestPickResponseCtorPatch`
- `MorePlayers.CharacterCtorPatch`
- `MorePlayers.InputManagerCtorPatch`
- `MorePlayers.PlayerStatusDisplaySetSlotCountCtorPatch`
- `MorePlayers.NetworkManagerCtorPatch`
- `MorePlayers.VersusControlCtorPatch`
- `MorePlayers.GameControlCtorPatch`

## Recommended Reading Order
1. `Character.KillCharacter`, `Character.SetDead`, `Character.SetupDeath`
2. `GamePlayer.RemovePlayer`, `CmdRemovePlayer`, `RpcRemovePlayer`
3. `Controller.RemovePlayer`, `Controller.AddPlayer`
4. `PlayerManager.RemovePlayer`, `PlayerManager.AddPlayer`
5. `NetworkPlayerTracker.RemoveGamePlayer`, `AddGamePlayer`
6. `GameControl.get_Phase`, `ReceiveEvent`, `RpcStartPhase`
7. `VersusControl.ChangeToPlayPhaseDelayed`, `SetupPlacementCursors`, `resetTurnOrders`
8. `Cursor.get_IsControllerAFK`, `get_TimeSpentAFK`
9. `ScoreKeeper.GetPlayerTotal`, `AddPointsDirectly`, `MarkPlayerDisconnected`
10. Compare the matching MorePlayers patches before patching those same methods.

## Working Theory
The removal chain most likely needs to follow this shape:
- detect AFK or missing input from controller/character/cursor state
- kill through `Character`
- remove gameplay presence through `GamePlayer`
- sync controller ownership through `Controller`
- sync global rosters through `PlayerManager` and `NetworkPlayerTracker`
- clean scoreboard and player count displays through `ScoreKeeper` and `GraphScoreBoard`
- update placement/turn-order through `VersusControl` or related cursor systems
