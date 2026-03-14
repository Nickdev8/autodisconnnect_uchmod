# Ultimate Chicken Horse AutoDisconnect Mod

## Goal
Build a BepInEx mod for Ultimate Chicken Horse that automatically removes inactive players during active gameplay without affecting the lobby.

## Hard Rules
- Do nothing in the lobby, treehouse, or any non-level state.
- Never auto-kick, auto-rejoin, auto-pick skins, or auto-pick characters in the lobby.
- In an active level, detect players who stop providing input for long enough to be considered inactive.
- If an inactive player is currently alive in the level, kill them first so the game state stays consistent.
- After they are out, fully remove them from the active player set so they no longer appear in gameplay, object selection, or placement flow.
- While the same level is still running, allow a previously removed player to rejoin by pressing input on the same controller.
- Rejoining during the same level should restore that player's prior identity data for that level, including skin and score snapshot.
- Do not carry a kicked player's prior score into a new level. Level transitions reset rejoin score restoration.
- If an entirely new controller joins during a level, assign a free player entry and a random available skin/player identity.

## Verified Compatibility Target
- BepInEx is already installed in the game directory:
  `/home/nick/.local/share/Steam/steamapps/common/Ultimate Chicken Horse/BepInEx`
- Active installed mod detected:
  `EvenMorePlayers 10.0.0` from `MorePlayersMod.dll`
- Config detected:
  `EvenMorePlayers.cfg` with `newPlayerLimit = 100`

This means the mod must not assume vanilla player counts or vanilla-only player slot handling.

## Implementation Approach
Create a standalone BepInEx plugin with Harmony patches and a small runtime state machine.

### Runtime States
- `Idle`: player is present and providing input normally
- `InactivePending`: timeout window reached, waiting to process removal safely
- `KilledForRemoval`: player was force-killed during an active round so the game can release them cleanly
- `Removed`: player/controller is detached from level participation
- `RejoinReady`: removed player can reclaim their slot during the current level

### Core Data To Track
- Last observed input time per controller/player
- Current game phase: lobby vs level
- Whether the player is alive, dead, placing, or selecting
- Cached rejoin data for the current level:
  controller id, player slot, skin/character, and score snapshot
- Current level/session id so rejoin data can be cleared on transitions

### Planned Behavior
1. Watch player input continuously, but only enforce inactivity rules during live level flow.
2. When a timeout is reached in-level:
   - If the player is alive, kill them first.
   - Wait until the game registers them as no longer active/alive.
   - Remove them from the active player roster and any build/select/placement participation lists.
3. Cache the removed player's level-local identity so rejoin is possible during that same level.
4. If the same controller sends input during that level, restore that player into an open slot with the cached identity data.
5. If a different controller sends input during that level, create a fresh player entry and assign a random available identity.
6. On level transition, clear any score restoration data from the prior level before the next level starts.

## Compatibility Strategy
- Patch against game systems that own player membership, not UI-only code.
- Read player collections dynamically instead of hardcoding four slots.
- Validate all removal and rejoin logic with `EvenMorePlayers` enabled.
- Prefer additive hooks and state syncing over replacing whole methods, to reduce conflicts with other BepInEx mods.

## Build Plan
1. Create a BepInEx plugin project targeting the game's runtime.
2. Reference the game's managed assemblies from the local Ultimate Chicken Horse install.
3. Decompile the player lifecycle flow:
   join, death, round participation, build phase participation, score storage, skin assignment.
4. Patch the minimum set of methods needed for:
   inactivity detection, forced death, roster removal, and same-level rejoin.
5. Add config values for inactivity timeout and debug logging.
6. Test first with vanilla player counts, then with `EvenMorePlayers` active and a high player limit.

## Testing Checklist
- No lobby behavior changes
- Inactive player is ignored until a level is active
- Inactive alive player dies before removal
- Removed player no longer appears in movement, traps, object selection, or placement
- Same controller can rejoin during the same level
- Rejoin restores same-level score and skin only during that level
- New controller can join mid-level with a random identity
- New level clears score restoration from the prior level
- Works with `EvenMorePlayers` enabled and with more than four players

## Immediate Next Step
Set up the plugin project, inspect the game's player/session classes, and identify the exact join/remove/score methods to patch before writing gameplay logic.
