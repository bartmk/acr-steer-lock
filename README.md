# ACR Steer Lock for Simagic Alpha EVO

Sets the hard stop of a **Simagic Alpha EVO** wheel base to the real steering angle of the car you drive in
**Assetto Corsa Rally**. The base makes the stop, so the game's own soft lock can stay off.

## [⬇ Download v0.1.1 (zip)](https://github.com/bartmk/acr-steer-lock/releases/download/v0.1.1/AcrSteerLock-v0.1.1.zip)

Then follow the [install steps](#install): unblock, extract, double-click `Install.cmd`. [All versions](https://github.com/bartmk/acr-steer-lock/releases)

**Only for the Simagic Alpha EVO.** Other bases are not supported or tested. [Have another one?](#other-wheel-bases)

> **Status: early.** Tried in the game with one Alpha EVO and six cars. See the [known issues](#known-issues).

## What you need

| | |
|---|---|
| Wheel base | Simagic Alpha EVO, USB ID `3670:0500` (Device Manager > the base > Properties > Details > Hardware Ids) |
| Game | Assetto Corsa Rally on Steam |
| [UE4SS v4.0.0](https://github.com/UE4SS-RE/RE-UE4SS/releases/tag/v4.0.0) | Free. Loads mods into the game. The installer can get it for you |
| [SimHub](https://www.simhubdash.com/) | Must be running while you play. Tried with 9.13.9 |
| ACR Steer Lock | [Download the zip](https://github.com/bartmk/acr-steer-lock/releases/download/v0.1.1/AcrSteerLock-v0.1.1.zip) |

No other mods are needed.

## Install

1. Install [SimHub](https://www.simhubdash.com/) if you don't have it, and close it and the game. Switch the base on.
2. [Download the zip](https://github.com/bartmk/acr-steer-lock/releases/download/v0.1.1/AcrSteerLock-v0.1.1.zip). Right-click it > Properties > **Unblock** if shown, then extract all of it.
3. Double-click **`Install.cmd`** and follow what it says.
4. Start SimHub and enable **ACR Steer Lock** when it reports a new plugin.
5. Set the rotation to the same large value, such as 1440°, in SimPro and in the game. In the game, turn **soft lock off**.

The installer checks the base by reading from it and never writes to it. It finds SimHub and the game, offers to download UE4SS if it is
missing, and copies the files. Run it again to update. To only check and change nothing, run `Install.cmd -CheckOnly` from a
command prompt.

<details><summary>Install by hand instead</summary>

Close the game and SimHub, and unblock each downloaded zip before you extract it. Otherwise Windows may keep SimHub from loading the plugin.

1. **UE4SS** (skip this if you already have it). In Steam: right-click the game > Manage > Browse local files, then open
   `acr\Binaries\Win64`. Copy `dwmapi.dll` and the `ue4ss` folder from `UE4SS_v4.0.0.zip` (not the `zDEV` one) there, next to `acr.exe`.
2. **Game mod.** Copy `mod\AcrSteerLock` from this project's zip into `ue4ss\Mods`.
3. **SimHub plugin.** Copy `AcrSteerLock.dll` into the SimHub folder, usually `C:\Program Files (x86)\SimHub`.
4. **Data folder.** Press Win+R, paste `cmd /c mkdir "%LOCALAPPDATA%\AcrSteerLock"` and press Enter.

Then do steps 4 and 5 above.

</details>

## Use

1. Start SimHub, then the game, and load a stage.
2. Straighten the wheel for a second or two. The plugin's page in SimHub shows `Stop set to 540°`, or what it is waiting for.

That's all: each car gets its own stop, and your original one comes back when you quit.
On the plugin's page you can change the firmness, or type your own angle for a car and press Enter.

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

## If something goes wrong

| What you see | What to do |
|---|---|
| Force feedback is gone | Switch the base off and on, and untick the plugin's checkbox |
| `No supported wheel base found` | Run `Install.cmd -CheckOnly`. It shows the USB ID it found |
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

## Other wheel bases

Not supported, and none are planned here. The code is split so that you can add your own base on your own PC, for example with a
coding agent such as Claude Code. You need the base connected, because every step has to be checked on it.

1. Clone this repo and open it in your agent. It starts from [AGENTS.md](AGENTS.md).
2. Ask it: `Add support for my <brand and model>, following docs/add-wheel-base.md`
3. Let it only read from the base first. Allow a write only with the wheel centred and your hands off it.

[docs/other-bases.md](docs/other-bases.md) has what is publicly known about Moza, Fanatec, Simucube, Thrustmaster and Logitech.
Some of them may not work this way at all.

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
