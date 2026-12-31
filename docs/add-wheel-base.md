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
4. **Finish**: the "Done means" list in [AGENTS.md](../AGENTS.md), the base added to the README's supported list, and a
   `docs/<base>.md` with the protocol, its source, and the model and firmware it was checked on.

## Cases to handle

- **Only a rotation range, no separate stop:** use the range as the stop. `MaxAngle` is then the largest range the base takes, not
  the current one. If the wheel's axis scales with the range, `WheelDegrees` must use the current range.
- **No firmness setting:** return an empty `FirmnessLevels`. `Firmness` is always 0, and the setting is hidden.
- **Firmness as a percentage:** offer a few named levels, softest first, and have `Read` return the nearest one.
  The controller compares levels, so a written level must read back as the same level.
- **USB HID:** use `Hid.cs`. For another connection, such as a serial port, put its helper next to it.

## Starting points

Found in open-source projects, not tried here:

- Moza: serial commands `limit`, `max-angle`, `soft-limit-strength` and `soft-limit-stiffness` in
  [boxflat's serial.yml](https://github.com/Lawstorant/boxflat/blob/main/data/serial.yml)
- Fanatec: `range` in [hid-fanatecff](https://github.com/gotzl/hid-fanatecff), a Linux driver
