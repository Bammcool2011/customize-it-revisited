# Customize It Revisited

A Cities: Skylines (1) mod that edits the values of service, park and other placed buildings while you play.
It is a rewrite of Customize It! Extended by Ryan Macham (Celisuis), used under the MIT License.

**In development.** There is no build to install yet. `docs/spec.md` says what it will do.

To remove the mod from a city, reset the changed campus values first, or the campus keeps the surplus.

## Build and test

- `dotnet test tests` runs the Core tests.
- `CS_MANAGED=/path/to/game/managed dotnet build src/Mod -c Release` builds the net35 mod DLL into
  `src/Mod/bin/Release/net35/`.
- `CS_MANAGED` must point to the folder holding the game's managed DLLs (`Assembly-CSharp.dll`,
  `ColossalManaged.dll`, `ICities.dll`, `UnityEngine.dll`, `UnityEngine.UI.dll`). Without it the Mod build stops
  with a message naming `CS_MANAGED`; the tests still run.
