# Customize It Revisited

A Cities: Skylines 1 mod in C#. The game runs Unity 5.6 on an old Mono, so the mod targets .NET Framework 3.5.

- `docs/spec.md` says what the mod does. `docs/design/mock.html` is the approved look of the windows.
- `src/Core` holds the rules and never references the game or Unity; the tests compile it directly. `src/Mod` holds everything that touches the game.
- Game files are copyrighted. Never commit a game DLL, decompiled game code or a save. The build reads the DLLs from the folder in `CS_MANAGED`.
- The UI is English only, with the labels of the original mod.
- Commits carry no AI attribution.
