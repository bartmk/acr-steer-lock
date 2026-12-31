# Add a wheel base

One class in `plugin/Bases/` that implements `IWheelBase`. The contract is in the comments of
[IWheelBase.cs](../plugin/Bases/IWheelBase.cs); [SimagicAlphaEvo.cs](../plugin/Bases/SimagicAlphaEvo.cs) is a full example.

1. **Find the protocol.** Look for a documented or open-source way to read and set the stop on this exact model.
   Done when you have a source for: the USB ID, reading the stop, setting it, and what else the same command changes.
   Without a way to read the stop back, stop here: the original can't be restored.
2. **Write the read half**: `Name`, `FirmnessLevels`, `IsConnected`, `Read`, `WheelDegrees`. Throw if an answer is out of range.
   Let `WriteStop` throw `NotImplementedException` for now, and add the class to `WheelBases.All`.
   Done when `dotnet run --project test -- read` matches the base's own software at two different settings, and the wheel angle
   follows the wheel to both sides.
3. **Write `WriteStop`.** Done when, with the owner's go-ahead and the wheel centred, one write changes only the stop and firmness,
   `Read` shows it, the wheel stops there, and writing the old values puts everything back.
4. **Finish**: the "Done means" list in [AGENTS.md](../AGENTS.md), the README changed to name the base in your copy, and a
   `docs/<base>.md` with the protocol, its source, and the model and firmware it was checked on.

## Cases to handle

- **Only a rotation range, no separate stop:** first check whether changing it rescales the steering in the game. If it does, this
  project can't use it as it is: see [other-bases.md](other-bases.md). If it doesn't, `MaxAngle` is the largest range the base takes.
- **No firmness setting:** return an empty `FirmnessLevels`. `Firmness` is always 0, and the setting is hidden.
- **Firmness as a percentage:** offer a few named levels, softest first, and have `Read` return the nearest one.
  The controller compares levels, so a written level must read back as the same level.
- **USB HID:** use `Hid.cs`. For another connection, such as a serial port, put its helper next to it.

## Starting points

[other-bases.md](other-bases.md) lists what open-source projects know about Moza, Fanatec, Simucube, Thrustmaster and Logitech.
