# Rogue Dice Dungeon - Unity Setup Guide

## Prerequisites
- Unity 2023.2+ (or Unity 6) with iOS and Android build support modules
- Xcode (for iOS builds)
- Android SDK/NDK (installed via Unity Hub)

## Project Setup

### 1. Open in Unity
1. Open Unity Hub
2. Click "Open" and select the `Rogue/` directory
3. Unity will import assets and generate the Library folder
4. If prompted about render pipeline, select **Universal 2D**

### 2. TextMeshPro
When first opening, Unity will prompt to import TMP Essentials:
- Click **Window > TextMeshPro > Import TMP Essential Resources**

### 3. Scene Setup

#### Main Menu Scene (`Assets/Scenes/MainMenu.unity`)
1. Create new scene, save as `Assets/Scenes/MainMenu.unity`
2. Add empty GameObject named `GameManager`
   - Add component: `GameManager` (from RogueDice.Core)
   - The CombatManager and DungeonManager will be auto-added
3. Add Canvas (Screen Space - Overlay, Canvas Scaler: Scale With Screen Size, 1080x1920)
   - Add `MainMenuUI` component to a panel child
   - Create New Game button, 3 Load Slot buttons, labels, and delete buttons
   - Wire up serialized fields in Inspector

#### Game Scene (`Assets/Scenes/Game.unity`)
1. Create new scene, save as `Assets/Scenes/Game.unity`
2. Main Camera:
   - Add `CameraFollow` component
   - Set Background color to dark (0.1, 0.08, 0.18)
   - Size: 8 (for top-down 2D view)
3. Canvas (Screen Space - Overlay):
   - **HUD Panel** → Add `HUD` component, wire up health/stamina/exp bars
   - **Combat Panel** → Add `CombatUI` component (hidden by default, shown during combat)
   - **Shop Panel** → Add `ShopUI` component (hidden by default)
   - **Skills Panel** → Add `SkillsUI` component (opened via button)
   - **Fusion Panel** → Add `FusionUI` component (opened via button)
   - **Inventory Panel** → Add `InventoryUI` component (opened via button)
   - **Game Over Panel** → Add `GameOverUI` component (hidden by default)
   - **Victory Panel** → Add `VictoryUI` component (hidden by default)
   - **Virtual Joystick** → Add `VirtualJoystick` component (bottom-left corner)
4. Note: GameManager persists from MainMenu scene via DontDestroyOnLoad

### 4. Build Settings
1. **File > Build Settings**
2. Add both scenes (MainMenu first, Game second)
3. **iOS**: Switch platform, set Bundle Identifier: `com.vacantsanity.roguedicedungeon`
4. **Android**: Switch platform, set Package Name: `com.vacantsanity.roguedicedungeon`

## Architecture Overview

```
GameManager (Singleton, DontDestroyOnLoad)
├── CombatManager
│   └── DiceSystem
├── DungeonManager
│   └── Generates rooms, corridors, encounters
└── SaveSystem (static)

UI Layer (Canvas)
├── HUD           → always visible stats
├── CombatUI      → dice selection, attack, combat log
├── ShopUI        → buy dice and potions
├── SkillsUI      → spend skill points
├── FusionUI      → fuse/upgrade dice
├── InventoryUI   → view dice collection
├── GameOverUI    → death screen
├── VictoryUI     → final boss victory
└── VirtualJoystick → mobile movement input

Player (in world space)
├── PlayerController → 2D movement
├── Rigidbody2D
└── SpriteRenderer

Dungeon (generated each floor)
├── Rooms (floor tiles + walls + colliders)
├── Corridors
└── EncounterTriggers (combat, shop, exit)
```

## Game Flow
1. **Main Menu** → New Game / Load
2. **Exploring** → Walk around dungeon, hit triggers
3. **Combat** → Turn-based dice rolling (player → enemy)
4. **Rest** → Recovery between encounters
5. **Shop** → Buy dice/potions
6. **Level Up** → New floor generated
7. **Victory/GameOver** → End states

## Next Steps (Art & Polish)
- [ ] Replace placeholder sprites with real 2D art
- [ ] Add Animator controllers for player walk cycle
- [ ] Create enemy prefabs with animated sprites
- [ ] Add dice rolling 3D/2D animations
- [ ] Add dice fusion collision particle effects
- [ ] Add screen shake and hit effects
- [ ] Add background music and SFX
- [ ] Add tilemap-based dungeon art
- [ ] Implement proper mobile UI scaling
- [ ] Add tutorial/onboarding flow
