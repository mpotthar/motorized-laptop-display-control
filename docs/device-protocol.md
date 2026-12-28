# <img src="images/app-icon.png" width="32" alt=""> Device protocol

[Home](../README.md) · [Contributing](../CONTRIBUTING.md) · **Device protocol**

How the app talks to the hinge controller of the ThinkBook Plus G7 Auto Twist. This page describes what [`src/Motor.cs`](../src/Motor.cs) and [`src/Safety.cs`](../src/Safety.cs) send and read, tested with hinge firmware V24. It is not an official specification.

> [!WARNING]
> No command to stop a movement in progress is known. Commands sent directly bypass every check of the app.

## Connection

| | |
|---|---|
| Interface | USB HID, vendor `17EF`, product `F010` |
| Collection | usage page `0x00FF`, usage `0x0000` |
| Input report | at least 10 bytes |
| Output report | at least 8 bytes, unused bytes are `0` |

Every message starts with `0x56`, followed by the command byte. Numbers are little-endian. Angles are signed 10-bit values in degrees.

| Angle | Meaning |
|---|---|
| Rotation `X` | `0` faces the user, positive is left (up to `180`), negative is right (down to `-90`) |
| Lid `Y` | opening angle, `0` is closed |

## Commands

| Bytes | Action |
|---|---|
| `56 01` | Read status |
| `56 02` + 4 bytes | Move to an angle |
| `56 04 52 00` | Open lid |
| `56 04 53 00` | Close lid |
| `56 04 54 00` | Laptop mode |
| `56 04 55 00` | Share mode |
| `56 04 60 00` | Tablet mode |

### Move to an angle

The four bytes form a 32-bit value:

| Bits | Content |
|---|---|
| 0–3 | `2` |
| 4–13 | target rotation `X` |
| 15 | `1` |
| 16–19 | `2` move the lid to `Y`, `3` leave the lid as it is |
| 20–29 | target lid angle `Y`, `0` if the lid stays |
| 31 | `1` |

Example: rotation 15°, lid 111° is `0x86F280F2`, sent as `56 02 F2 80 F2 86`.

## Responses

Bytes 2–5 (`A`) and 6–9 (`B`) are two 32-bit values.

### Status `56 01`

| Bits | Content |
|---|---|
| `A` 0–3 | rotation state, `2` means moving |
| `A` 4–13 | rotation `X` |
| `A` 28–31 | lid state, `2` means moving |
| `B` 0–9 | lid angle `Y` |

### Result of a command `56 02`, `56 04`

| Bits | Content |
|---|---|
| `A` 26–27 | rotation error |
| `B` 22–23 | lid error |
| `A` 0–3 | only for `56 04`: `0` done, `4` already there, `5` not executed |

| Error | Meaning |
|---|---|
| `0` | none |
| `1` | stopped on the way, usually blocked |
| `2` | command refused |

Some commands are confirmed late or not at all. The app therefore also reads the status every 250 ms while the display moves.

## What the app does with it

| Situation | Reaction |
|---|---|
| Error `1`, or the display moved before the error | Blockage: no retry, motor lock |
| Error `2` without any movement | One retry with the lid setting `3`, unless the lid was meant to move |
| Display stops before the target | Blockage |
| Target not reached after 25 seconds | Error message |
| Lid at 145° or more | No rotation, no share or tablet mode, only laptop mode |
