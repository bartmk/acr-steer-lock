# ACR Steer Lock

Sets the hard stop of your wheel base to the real steering angle of the car you drive in
**Assetto Corsa Rally**. The base makes the stop, so the game's own soft lock can stay off.

**Supported bases:** Simagic Alpha EVO. [Others can be added](#add-another-wheel-base).

> **Status: early.** Tried in the game with one Alpha EVO and six cars. See the [known issues](#known-issues).

## How it works

1. A small [UE4SS](https://github.com/UE4SS-RE/RE-UE4SS) Lua mod reads `SteerLock` from your car's data. It only reads.
2. It writes the angle to `%LOCALAPPDATA%\AcrSteerLock\state.txt`.
3. A SimHub plugin reads that file and sets the base's hard stop over USB.

`SteerLock` is the angle to one side, so the stop is set to twice that: 270 in the Skoda Fabia RS Rally2 gives 540°.
For some cars the game's menu shows a different number from the car's physics data. The physics data is used.

The plugin:

- changes only the stop and its firmness, not the rotation range or the force feedback settings
- writes only when the wheel has been less than half way to the new stop for a second, also while driving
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

1. Start a stage and centre the wheel for a few seconds.
2. The plugin's page in SimHub shows `Stop set to 540°`, or what it is waiting for.

On the same page you can change the firmness, or type your own angle for a car and press Enter.
The angle can't be larger than the rotation range set in the base's software.

## If something goes wrong

| What you see | What to do |
|---|---|
| Force feedback is gone | Switch the base off and on, and untick the plugin's checkbox |
| "Waiting for a car" while on a stage | Look for `[AcrSteerLock]` lines in `ue4ss\UE4SS.log` |
| "the game mod isn't reporting" | Check that the mod folder and `%LOCALAPPDATA%\AcrSteerLock` exist |
| "keeps changing the stop" | Another program, such as the base's own software, is setting the hard stop |
| The stop feels springy | The motor makes the stop, so some give is normal. Check that firmness is set to Firm |

## Known issues

**In use**

- The stop is set after the stage has loaded, not in the menu: the mod can't see the car before that.
- If the wheel is still turned from the last car, there is no new stop until it is less than half way to it.
- At full lock, pulling away from standstill, the steering wheel on screen can jump for a moment. It also happens without the
  plugin. Whether it changes the car's steering has not been measured.
- With the game's soft lock on, both stops act at the same angle and the wheel can bounce. Keep it off.
- A car that turns further than the base's rotation range is limited to that range.
- An angle typed for a car is only saved when you press Enter.
- If SimHub is killed while driving, the base keeps the car's stop until SimHub starts again.
  Before you uninstall, check the hard stop in the base's own software.

**Not tested**

- Setting the stop while driving. Go slowly the first time.
- Any base but one Alpha EVO (`3670:0500`). `3670:0501` and `3670:0502` are not enabled.
- Online play. Check the rules on mods before you use UE4SS there.

**Can break later**

- A game update can rename the data the mod reads. Cars you have driven before then use their saved angle.
- New base firmware can change the USB command. The plugin stops with a warning if the base's answer looks wrong.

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
