# RoguelikeToolkit.Shared

[![CI](https://github.com/myarichuk/RoguelikeToolkit.Shared/actions/workflows/ci.yml/badge.svg?branch=master)](https://github.com/myarichuk/RoguelikeToolkit.Shared/actions/workflows/ci.yml)
[![codecov](https://codecov.io/gh/myarichuk/RoguelikeToolkit.Shared/branch/master/graph/badge.svg)](https://codecov.io/gh/myarichuk/RoguelikeToolkit.Shared)

Small .NET building blocks for roguelike (and other) games. Apache-2.0.

- `RoguelikeToolkit.Actions` — parts for game rules: actions, damage and stat modifiers, status effects with ticks, inventories. The formulas stay yours.
- `RoguelikeToolkit.EventAggregator` — synchronous in-process pub/sub (`EventAggregator`). Thread-safe; publishing allocates nothing.
- `RoguelikeToolkit.DungeonGeneration` — seeded dungeons of hexagonal rooms, corridors and doors, with every room reachable. Uses `HexGrid` and `Determinism`.
- `RoguelikeToolkit.Determinism` — building blocks for replayable simulations: a seeded snapshot-able RNG whose `Derive` streams don't depend on how far the parent advanced, and a thread-safe sequenced queue with a single-thread drain.
- `RoguelikeToolkit.HexGrid` — hex coordinates, rectangular map storage, symmetric field of view, A* and goal maps for turn-based games. Knows nothing about any engine.
- `RoguelikeToolkit.StateMachine` — FSM with shared context, ordered guarded branches, entry/exit actions. Thread-safe; `Post` from any thread and `Pump` on yours (e.g. Unity's main thread) without the machine knowing about Unity.
- `RoguelikeToolkit.Turns` — turn scheduler: who acts next when actions take different amounts of time. Deterministic and snapshot-able.

All target `netstandard2.1` (Unity 2021.2+) and depend on nothing outside this repo. Language is capped at C# 9 in `src/` so the shipped DLLs stay runnable on older Unity runtimes. Tests are xUnit under `tests/`.

## Use

Unity (UPM), via git URL for now. **Experimental:** the packages ship no `.meta` files yet, which Unity may need to import them from an immutable package folder, so this path is unverified:

- `https://github.com/myarichuk/RoguelikeToolkit.Shared.git?path=/src/RoguelikeToolkit.Actions`
- `https://github.com/myarichuk/RoguelikeToolkit.Shared.git?path=/src/RoguelikeToolkit.Determinism`
- `https://github.com/myarichuk/RoguelikeToolkit.Shared.git?path=/src/RoguelikeToolkit.DungeonGeneration` (add `Determinism` and `HexGrid` too: Unity does not fetch dependencies of a git package from git)
- `https://github.com/myarichuk/RoguelikeToolkit.Shared.git?path=/src/RoguelikeToolkit.EventAggregator`
- `https://github.com/myarichuk/RoguelikeToolkit.Shared.git?path=/src/RoguelikeToolkit.HexGrid`
- `https://github.com/myarichuk/RoguelikeToolkit.Shared.git?path=/src/RoguelikeToolkit.StateMachine`
- `https://github.com/myarichuk/RoguelikeToolkit.Shared.git?path=/src/RoguelikeToolkit.Turns`

(OpenUPM takes over once the packages are registered there. For plain .NET, grab them from NuGet.)

## Sample

[`samples/GodotDungeon`](samples/GodotDungeon) is a small Godot 4.8 project: explore generated hex dungeons while goblins chase you, and find potions, a sword and armor to survive them.

## Build

Needs the [.NET 10 SDK](https://dotnet.microsoft.com/download):

```powershell
dotnet build
dotnet test
```

## Conventions

- **Public API is tracked.** Anything public must appear in the package's `PublicAPI.Unshipped.txt`, or the build fails (RS0016).
  Add it with `dotnet format analyzers src/<Package> --diagnostics RS0016`. Everything is still "unshipped" while the packages are 0.x.
- **Sources must compile the way Unity compiles them** (C# 9, nullable context off): keep `#nullable enable` at the top of every `src/` file.
  CI builds `eng/UnityCompat` to prove it.
- **Every Unity-visible file in a package has a `.meta`** (deterministic GUIDs). `python3 eng/packages.py meta --fix` creates them.
- **Package versions live in `Directory.Packages.props`;** workflow actions are pinned to commit SHAs (Dependabot keeps both fresh).

- **Never name a public type like a package namespace** (`RoguelikeToolkit.Foo.Foo`): from any `RoguelikeToolkit.*` namespace the simple name
  binds to the sibling namespace first (CS0118). `eng/packages.py check` rejects it. That is also why the RNG package is `Determinism`, not `Random`.
  The one accepted exception is `EventAggregator` (see its README); it is listed in `eng/packages.py`.

### Adding a package

Create `src/RoguelikeToolkit.<Name>/` with a `package.json` (name `com.rogueliketoolkit.<component>`), then run
`python3 eng/packages.py check`. It lists everything else that needs an entry: csproj (`PackageId`, `MinVerTagPrefix`), asmdef,
README, API files, `.npmignore`, solution, release-please config and manifest, and the tests project. CI and the publish workflow
discover the package from the folder, so they need no edit.

To use another package of this repo, add a `ProjectReference` with a `MinimumVersion`, the lowest released version that has what
you need. Raise it when you start using something newer. Repeat it in `package.json` under `dependencies` and in the asmdef under
`references` (the check compares all three), and add the reference to `eng/UnityCompat/UnityCompat.csproj`.

## Releases

Automatic per package, nothing to do by hand. Push `feat:`/`fix:` commits to `master`, release-please opens a release PR, merge it and the tag + publish (NuGet, UPM tarball) happen on their own. Unchanged packages get no release.

One-time setup (already done here, noted for forks): `PUBLISH_ENABLED=true` repo variable, nuget.org trusted publisher for `publish.yml`, OpenUPM registration, and the `RELEASE_PLEASE_TOKEN` secret. How to create, check and rotate that token, and why it is not the default `GITHUB_TOKEN`: [docs/RELEASING.md](docs/RELEASING.md).

## License

[Apache-2.0](LICENSE).
