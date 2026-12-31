# Simagic Alpha EVO

USB `3670:0500`, interface 0. Layout from [simagic-ff](https://github.com/JacKeTUs/simagic-ff), compared with SimPro 3.2.7 on one base.
simagic-ff treats `3670:0501` and `3670:0502` as Alpha EVO bases too. They are not enabled here, because nobody has checked them:
do steps 2 and 3 of [add-wheel-base.md](add-wheel-base.md) on a real one, then accept its ID in `SimagicAlphaEvo.Find`.
Older Alpha bases (`0483:0522`) are a different device there and are not covered by this page.

All reports are 64 bytes (a larger read buffer fails with error 121). Numbers are little-endian.

**Status**, feature report `0x81`:

| Bytes | Value |
|---|---|
| 2-3 | Rotation range, full degrees |
| 16-17 | Hard stop, full degrees |
| 18 | Feedback detail |
| 20 | Stop firmness: 0 Soft, 1 Normal, 2 Firm |
| 22 | Mechanical inertia |
| 19, 21, 23 | Unknown |

**Set the stop**, feature report `0x80`, sub-id `0x02`:

| Bytes | Value |
|---|---|
| 0-1 | `80 02` |
| 2-3 | Hard stop |
| 4, 5 | Status bytes 18, 19 |
| 6 | Firmness |
| 7, 8, 9 | Status bytes 21, 22, 23 |

- The range and the hard stop are separate settings. Only the stop is written.
- Checked: setting the stop from 1440 to 540 changed only bytes 16-17, and the wheel stopped there. The stop has some give even on the base itself.
- Steering position: X axis of input report 1, scaled to the rotation range.
