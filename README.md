# 🏰 Tiny Kingdom Manager

> Build a tiny village into a legendary kingdom, survive nightly monster invasions, recruit heroes, research technology, and ultimately defeat the Dark King.

## Tech Stack
- **Engine:** Unity 6 LTS (2D)
- **Language:** C#
- **Platform:** Android
- **Packages:** DOTween, TextMeshPro, Newtonsoft.Json, Firebase

## Getting Started
1. Open this project in Unity 6 (6000.3.x)
2. Install required packages via Package Manager
3. Open `Assets/Scenes/Game.unity`
4. Press Play

## Project Structure
```
Assets/
├── Scripts/        # All C# game logic
│   ├── Core/       # GameManager, TimeManager, SaveManager, EventSystem
│   ├── Resources/  # ResourceManager, OfflineRewards, Modifiers
│   ├── Buildings/  # Building base class + all building types
│   ├── Population/ # Workers, happiness
│   ├── Combat/     # Night battles, army, monsters, heroes
│   ├── Research/   # Tech tree
│   ├── Map/        # Territory, fog of war
│   ├── Quests/     # Quest system
│   ├── Events/     # Random events
│   └── UI/         # All UI controllers
├── Art/            # Sprites, animations
├── Audio/          # Music, SFX
├── Data/           # ScriptableObjects
└── Scenes/         # Unity scenes
```

## Development Phases
- **Phase 1:** Core Systems (GameManager, Resources, Time, Save)
- **Phase 2:** Economy (Buildings, Workers, Happiness, Market)
- **Phase 3:** Combat (Night attacks, Army, Bosses)
- **Phase 4:** Heroes & Research
- **Phase 5:** Map & Exploration
- **Phase 6:** Quests & Events
- **Phase 7:** Art & Polish
- **Phase 8:** Monetization
- **Phase 9:** Testing & Launch
