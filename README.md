# ACR Steer Lock

Sets the hard stop of your wheel base to the real steering angle of the car you drive in
**Assetto Corsa Rally**. The base makes the stop, so the game's own soft lock can stay off.

**Supported bases:** Simagic Alpha EVO. [Others can be added](#add-another-wheel-base).

> **Status: early.** The offline tests pass, and setting the stop has been tried by hand on one Alpha EVO.
> The mod and the plugin have not yet been tried together in the game.

## How it works

1. A small [UE4SS](https://github.com/UE4SS-RE/RE-UE4SS) Lua mod reads `SteerLock` from your car's data. It only reads.
2. It writes the angle to `%LOCALAPPDATA%\AcrSteerLock\state.txt`.
3. A SimHub plugin reads that file and sets the base's hard stop over USB.

`SteerLock` is the angle to one side, so the stop is set to twice that: 270 in the Skoda Fabia RS Rally2 gives 540°.
For some cars the game's menu shows a different number from the car's physics data. The physics data is used.

The plugin:

- changes only the stop and its firmness, not the rotation range or the force feedback settings
- writes only when the car stands still and the wheel is within 20° of centre
- sets the stop again if the base's own software overwrites it, and gives up with a warning if that keeps happening on a stage
- puts your original stop back when you close the game or SimHub
- remembers each car's angle, and uses it if the mod stops working after a game update

## What you need

- A supported wheel base. For the Simagic Alpha EVO: USB ID `3670:0500`. To see yours: Device Manager > the base >
  Properties > Details > Hardware Ids (`VID_3670&PID_0500`).
- Assetto Corsa Rally with UE4SS installed. Developed with UE4SS 4.0.0 (`30afe5ff`).
- SimHub. Developed with 9.13.9.

## Install

Download the zip from [Releases](../../releases). Before you extract it, right-click it > Properties > **Unblock** if that is shown,
or Windows may keep SimHub from loading the plugin. Then close the game and SimHub.

1. Copy the folder `mod\AcrSteerLock` to
   `...\Assetto Corsa Rally\acr\Binaries\Win64\ue4ss\Mods\`
2. Copy `AcrSteerLock.dll` (in the repo: `dist\`) to the SimHub folder, usually `C:\Program Files (x86)\SimHub\`
3. Create the folder `%LOCALAPPDATA%\AcrSteerLock`. The mod can't create it itself.
4. Start SimHub and enable **ACR Steer Lock** when it reports a new plugin.
5. In the game's wheel settings, turn **soft lock off** and set the wheel rotation to the same value as in the base's software (SimPro for Simagic).

## Use

1. Start a stage and stand still with the wheel centred for a few seconds.
2. The plugin's page in SimHub shows `Stop set to 540°`, or what it is waiting for.

On the same page you can change the firmness, add a few extra degrees, or type your own angle for a car.
The angle can't be larger than the rotation range set in the base's software.

## If something goes wrong

| What you see | What to do |
|---|---|
| Force feedback is gone | Switch the base off and on, and untick the plugin's checkbox |
| "Waiting for a car" while on a stage | Look for `[AcrSteerLock]` lines in `ue4ss\UE4SS.log` |
| "the game mod isn't reporting" | Check that the mod folder and `%LOCALAPPDATA%\AcrSteerLock` exist |
| "keeps changing the stop" | Another program, such as the base's own software, is setting the hard stop |
| The stop feels springy | The motor makes the stop, so some give is normal. Check that firmness is set to Firm |

## Uninstall

Close the game and SimHub, then delete `AcrSteerLock.dll`, the mod folder and `%LOCALAPPDATA%\AcrSteerLock`.

## Add another wheel base

The game mod, the SimHub plugin, its page and the safety rules know no brand. Only one class per base does.
[docs/add-wheel-base.md](docs/add-wheel-base.md) has the steps, for people and coding agents.
Agents start at [AGENTS.md](AGENTS.md).

## Build and test

Needs the .NET 10 SDK, and SimHub in its usual folder (otherwise change `SimHub` in the `.csproj`).

```
dotnet build plugin -c Release
dotnet run --project test            # the rules, against a fake base
dotnet run --project test -- read    # reads the real base, changes nothing
```

## Credits and warning

The USB report layout comes from [simagic-ff](https://github.com/JacKeTUs/simagic-ff) by JacKeTUs.

This is unofficial and not connected with any wheel base maker, SimHub or Kunos Simulazioni. It uses an undocumented USB command,
so a firmware update may break it. Use it at your own risk, and keep your thumbs clear of the spokes at the stop.

## License

[MIT](LICENSE)
