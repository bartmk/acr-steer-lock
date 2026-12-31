# Where the angle comes from in the game

Assetto Corsa Rally runs on Unreal Engine 5.6. Found with UE4SS 4.0.0 (`30afe5ff`); names can change with a game update.

`LocalPlayer` → `PlayerController` → `Pawn` → `p_car_data` → `SteerData.SteerLock`

- `SteerLock` is degrees to **one side**. The full angle is twice that.
- `p_car_data` also gives the asset name (`GetFName`), used as the car's key, and `ScreenName`, used for display.
- The pawn has no `p_car_data` when it isn't a car, such as a film camera. That is normal and gives `none|end`.
- The game's menu shows another number for some cars (Alpine: 1152 in the menu, 900 from `SteerLock`). `SteerLock` is the one used.

Expected half angles: Skoda Fabia RS Rally2 270, Hyundai i20 N 226, Lancia Stratos 598, Mini 420.
The first three match what the mod reported in the game. The Mini comes from the game's files only.

## The file

`%LOCALAPPDATA%\AcrSteerLock\state.txt`, one line: `car|<asset>|<name>|<degrees to one side>|end` or `none|end`.
The final `end` marks a complete write. The plugin ignores a file older than the game's current run. The mod can't create the folder.

## When it stops working

1. Read the `[AcrSteerLock]` lines in `ue4ss\UE4SS.log`. None at all: UE4SS or the mod isn't loading.
2. Only `none|end` while in a car: a name in the chain has changed. The `pcall` around `car_line` hides the error, so log its
   message there while you look.
3. Find the new name in a UE4SS object dump, and check it against the expected angles above for two cars.
