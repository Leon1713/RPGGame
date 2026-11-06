# Level 2 – The Frozen Lake

## Flow (player walks toward +Z)
| Zone | What happens | Mechanic |
|---|---|---|
| 1. Start bank + Ice Shrine | ICE orb sealed in a block of ice. Melt it with FIRE, touch the orb → FROST unlocked | fire melts ice, collect element |
| 2. Tutorial channel | 3 water tiles. Hit with FROST → walkable ice. FIRE melts them back | freeze to cross / melt |
| 3. Bank 2 + Thin ice | 2 Lake Pigmen (only FROST hurts them). 7 tiles that thaw after 7 s, crack 2 s before | melting ice + refreeze |
| 4. Heat puzzle | Lit brazier melts the channel every 3 s. Douse it with FROST, then freeze the channel | fire + ice combine |
| 5. Arena + gate | 3 guardians. Gate opens when all are dead AND both braziers are lit with FIRE | fire + ice combine |
| Exit | Loads `Level3` once the gate is open | |

Emergent combo: lure a Pigman onto ice and melt it with FIRE → it sinks (WaterHazard drowns enemies).

## Controls
Q = cycle element · 1 none · 2 fire · 3 frost · 4 thunder (only if unlocked) · attack as normal.

## Scripts (Assets/Scripts/Level2)
- `LakeIceTile` – freeze/melt tile, optional thaw timer + crack warning, traps enemies when freezing (uses FreezableWaterBridge + IceSurface).
- `MeltableIceBlock` – ice wall/seal; fire melts to a puddle, frost regrows (optional).
- `Brazier` – fire lights, frost douses, heat melts nearby ice. Puzzle condition (Lit/Unlit).
- `PuzzleGate` – opens when every condition is solved (Brazier, LakeIceTile, MeltableIceBlock, EnemyGroup).
- `EnemyGroup` – solved when all its Level2EnemyAI are dead.
- `Level2EnemyAI` – chase/leash/ledge-check melee enemy; immune flash + hint; Pigman animator params.
- `ElementPickup`, `WaterHazard`, `PlayerRespawn`, `Checkpoint`, `LevelExit`, `HintZone`, `Level2HUD`.
- `Editor/Level2Builder` – Tools > Level 2 > Build Frozen Lake Greybox / Configure Selected Player.

## Shared file changed
`Scripts/Systems/ElementSystem.cs`: `switchElement` now actually swaps the element tag (before it only changed the string, so the matching melee ability never activated). Added `startingElements`, Q / 1-4 switching, `onElementChanged` / `onElementLearned` events. Removed the debug "E → thunder" key because E also switches camera.

## Things to know
- Puzzle objects must be on layer **Interactables** (melee only hits Enemy + Interactables).
- Player `LocomotionController.groundLayer` must include **Ground + Interactables**, or frozen ice isn't ground.
- `HealthComponent` doesn't fill itself – set **Current Health** in the inspector (enemies/player start at 0 = invulnerable otherwise).
- "Weak to ice only" = HealthComponent `Must Specify Element To Damage` ✔ + `element.frost`.
- Existing `IcePuzzle.Awake` calls `OnDamaged(fire)` as a test, so IcePuzzle tiles always start melted. Level 2 uses `LakeIceTile` instead and leaves IcePuzzle untouched.
