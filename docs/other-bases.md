# What is known about other bases

Read from open-source code. **None of it has been tried here.** Check it on a real base before relying on it.

| Base | USB vendor | What can be set | Read back? | Source |
|---|---|---|---|---|
| Moza | serial port | `limit` and `max-angle`, `soft-limit-strength`, `soft-limit-stiffness` | Yes | [boxflat](https://github.com/Lawstorant/boxflat/blob/main/data/serial.yml), [protocol](https://github.com/Lawstorant/boxflat/blob/main/moza-protocol.md) |
| Fanatec | `0EB7` | Range (`SEN` in the tuning menu of newer bases) | Newer bases | [hid-fanatecff](https://github.com/gotzl/hid-fanatecff) |
| Simucube 1 and 2 | `16D0` | A temporary angle, and a command that ends it | Not in this code | [acc-steering-lock](https://github.com/Havner/acc-steering-lock/blob/master/Implementations/SimuCube.cs) |
| Thrustmaster T300, T500, TS, TX, TMX, T-GT | `044F` | Range, up to 1080° on the T300 | Not in this code | [hid-tmff2](https://github.com/Kimplul/hid-tmff2), [acc-steering-lock](https://github.com/Havner/acc-steering-lock/tree/master/Implementations) |
| Logitech G25, G27, G29 | `046D` | Range, 40 to 900° | Not in this code | [hid-lg4ff](https://github.com/torvalds/linux/blob/master/drivers/hid/hid-lg4ff.c) |
| Logitech G920, G923 | `046D` | Range, 180 to 900° | Yes | [hid-logitech-hidpp](https://github.com/torvalds/linux/blob/master/drivers/hid/hid-logitech-hidpp.c) |

Nothing usable was found for Asetek, VRS and Cammus in a short search. Moza also offers an [SDK](https://mozaracing.com/pages/sdk); not looked into.

## The two open questions for each

1. **Does the setting change the steering scale?** The Alpha EVO has a stop that is separate from its range, so the game still sees the
   same degrees. A plain range usually rescales the axis: with a 540° range and the game set to 1440°, turning 270° would count as
   720° in the game. Such a base also needs a way to keep the game's rotation equal to the range, which this project doesn't have.
2. **Can the current value be read?** `IWheelBase.Read` needs it to restore the original and to notice other programs' changes.
   A base with a temporary setting that ends by command could restore without it, but the interface would have to change for that.

Moza looks like the closest fit, if one of its two angles turns out to be a stop that leaves the scale alone.

The code in these projects has its own licenses (GPL, MS-PL). Use it to learn the commands, and write the class from scratch.
