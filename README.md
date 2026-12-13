<div align="center">

# 🔧 RepairGame

**Take over your dad's run-down phone repair shop and turn it into the best repair business in town.**

[![CI](https://github.com/Jakob-johansson/RepairGame/actions/workflows/ci.yml/badge.svg)](https://github.com/Jakob-johansson/RepairGame/actions/workflows/ci.yml)
![Godot](https://img.shields.io/badge/Godot-4.8-478CBF?logo=godotengine&logoColor=white)
![.NET](https://img.shields.io/badge/.NET-9%20%7C%2010-512BD4?logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-14-239120?logo=csharp&logoColor=white)
![Status](https://img.shields.io/badge/status-early%20development-orange)

</div>

---

## About

RepairGame is a 2D repair and management game built in Godot with C#. You start with a single workbench, worn-out tools and overdue rent. Customers come in with broken phones and vague complaints, and it is up to you to diagnose the fault, take the device apart, replace the right part and put it back together before their patience runs out.

The game mixes two moods: calm, hands-on repairs at the bench, and the pressure of a growing queue, limited stock and a business to keep afloat.

## Concept art

<table>
  <tr>
    <td><img src="docs/concept-art/shop-side-view.jpg" alt="Shop side view" /></td>
    <td><img src="docs/concept-art/repair-bench.jpg" alt="Repair bench" /></td>
  </tr>
  <tr> 
    <td align="center"><b>Shop view</b> – customers queue, the counter and the bench</td>
    <td align="center"><b>Repair bench</b> – diagnose and replace parts</td>
  </tr>
</table>

*AI-generated concept art used as a mood board. In-game art will be original.*
See [docs/game-design.md](docs/game-design.md) for the full design direction.

## Gameplay

- **Diagnose** – test components and rule out causes until you find the real fault
- **Repair** – unscrew, disconnect and replace parts in the right order
- **Manage stock** – order parts in time, choose between new and cheaper used ones
- **Grow the business** – upgrade tools, renovate the shop, hire staff and move to a bigger location
- **Build a reputation** – fast, correct repairs bring better reviews and harder jobs

## Roadmap

| Stage | Description | Status |
|---|---|---|
| 1. Dad's old shop | One bench, a few customers, end-of-day cash count | 🚧 In progress |
| 2. Fixing up the place | Tool upgrades, renovation, reputation | ⏳ Planned |
| 3. First employees | Staff with skills, wages and moods | ⏳ Planned |
| 4. New location | Bigger shop, more customers, higher rent | ⏳ Planned |
| 5. Chain | Multiple shops and a competitor across the street | 💭 Idea |

## Tech stack

| Area | Technology |
|---|---|
| Engine | Godot 4.8 (.NET) |
| Language | C# 14 |
| Game logic | .NET 9 class library (engine-independent) |
| Tests | xUnit |
| CI | GitHub Actions |

## Architecture

The game logic lives in `RepairGame.Core`, a plain .NET library with no dependency on Godot. Godot is only the presentation layer: it draws the world and forwards player input to the core.

This keeps the rules fast to test without starting the engine, and lets the same domain model be shared with [RepairDesk](https://github.com/Jakob-johansson/RepairDesk), a business system for repair shops.

```
RepairGame/
├── game/                          # Godot project (presentation, scenes, assets)
│   ├── scenes/
│   └── scripts/
├── src/
│   └── RepairGame.Core/           # Engine-independent game logic
├── tests/
│   └── RepairGame.Core.Tests/     # xUnit tests for the core
├── docs/
│   ├── game-design.md             # Design direction and core loop
│   └── concept-art/               # Mood board images
└── RepairGame.slnx
```

## Getting started

### Requirements

- [Godot 4.8 – .NET version](https://godotengine.org/download)
- [.NET 10 SDK](https://dotnet.microsoft.com/download) or newer
- .NET 9 runtime (for the core library and tests)

### Run the game

```bash
git clone https://github.com/Jakob-johansson/RepairGame.git
cd RepairGame
dotnet build
```

Open `game/project.godot` in Godot and press **F5**.

### Run the tests

```bash
dotnet test
```

## Contributing

`main` is protected. All changes go through a pull request from a feature branch and must pass CI before they are merged.

```bash
git checkout -b feature/short-description
```

Branch prefixes: `feature/`, `fix/`, `refactor/`, `docs/`, `chore/`.

## Author

**Jakob** – [GitHub](https://github.com/Jakob-johansson)
