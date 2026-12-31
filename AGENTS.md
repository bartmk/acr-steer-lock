# ACR Steer Lock

Sets a wheel base's hard stop to the steering angle of the car driven in Assetto Corsa Rally.
Data flow: `mod/` (UE4SS Lua, in the game) → `%LOCALAPPDATA%\AcrSteerLock\state.txt` → `plugin/` (SimHub) → the base.

## Read first, by task

- Adding or changing a wheel base: [docs/add-wheel-base.md](docs/add-wheel-base.md)
- What is known about Moza, Fanatec, Simucube, Thrustmaster and Logitech: [docs/other-bases.md](docs/other-bases.md)
- The mod reports no car or a wrong angle, or the game was updated: [docs/game-data.md](docs/game-data.md)
- Bytes sent to or read from the Simagic Alpha EVO: [docs/simagic-alpha-evo.md](docs/simagic-alpha-evo.md)

## Boundaries

- Brand names and device details live only in `plugin/Bases/` and `docs/`. `Controller`, `Plugin` and `SettingsView` go through `IWheelBase`.
- `Controller` gets the time, telemetry and bases passed in and does no I/O of its own, so every rule can be tested offline.
- The mod only reads game data. The `state.txt` line is a contract between `main.lua` and `LiveCar.Parse`: change both together.
- Saved settings use `IWheelBase.Name` and the property names in `Settings` as keys. Renaming one loses a user's original stop.

## Safety: this moves real hardware

A limit set inside the wheel's current position can stop the force feedback until the base is reconnected.

- Every write goes through `Controller` (the installer only reads), which waits until the wheel is less than half way to the new stop, and saves the original stop before the first write.
- Write only the stop and its firmness. Copy every other value from what was just read.
- Running anything that writes to a connected base needs the owner's go-ahead, with the wheel centred and hands off.
  `dotnet run --project test -- read` is read-only and always fine.

## Done means

1. `dotnet build plugin -c Release` gives 0 warnings. It needs SimHub installed; for another folder add `-p:SimHub=<folder>\`.
2. `dotnet run --project test` ends with `ALL OK`, with a check added for each changed rule. It needs no hardware.
3. `plugin/bin/Release/net48/AcrSteerLock.dll` is copied to `dist/` if plugin code changed: users install that file.
4. The report says what was tried on a real base and in the game, and what wasn't. The README's status note and known issues match.

`install.ps1` runs in Windows PowerShell 5.1, in ASCII only. Try changes with `-CheckOnly`, then with `-SimHub` and `-Game` pointing at
throwaway folders that hold empty `SimHubWPF.exe` and `acr.exe` files.

To release: finish the list above, then push a tag such as `v0.1.0` with the owner's go-ahead.
`.github/workflows/release.yml` publishes the zip with the committed `dist/` DLL. `v0.*` is marked as a pre-release.
Once the zip is up, change the version in the README's download links (three places).

The plugin is C# 7.3 on .NET Framework 4.8, because SimHub loads it. Keep it free of extra packages: it ships as one DLL.
Keep personal names, emails and local user paths out of the files; the repo is public.
