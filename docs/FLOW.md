# The flow: what is tradition, what is simulated

**A teaching aid, not airflow engineering.** It says nothing about draughts, heating, smoke or ventilation.

## Tradition

Feng shui pictures *chi* entering a house by the front door. The advice this project shows:

- **It should wander.** Chi that can run straight from the front door to a back door or window leaves before it does any good. The red lines mark such straight runs, with inside doors open.
- **It should reach everywhere.** Corners and rooms it never reaches go stale.
- **The commanding position.** For a bed, desk or stove: you can see the door, you are not in line with it, you have a solid wall behind you, and your back is not to the door.

Schools differ, and many use compass directions and birth dates. None of that is here. These rules are pure geometry: lines of sight on the plan, with doors shut (`HBAdvice.cs`).

## Simulation

The coloured floor is ordinary arithmetic (`HBFlow.cs`), borrowed from how water spreads in a shallow pool:

- The floor is cut into squares of about 25 cm.
- Something enters at the **front door** on the ground floor, and at the **top of the stairs** on upper floors.
- It leaves at **back doors**, **windows** and up the **stairs**. A back door pulls much harder than a window, because the tradition says chi leaks at windows and escapes at doors.
- Walls stop it. Low furniture slows it, tall furniture nearly stops it. All doors count as open.
- What enters a square must leave it again. Repeating that rule until nothing changes gives the flow.

Colours compare the speed in each square with an even spread over the whole floor, so they mean the same in a cabin and in a mansion:

| Colour | Meaning |
|---|---|
| orange | rushing: hurries past |
| green | lively |
| blue | calm |
| purple | dead zone: barely moves |
| grey | sealed: no way in |

## Where the two meet, and where they do not

The link between them is ours, not the tradition's: "chi moves like slow water" is a picture that makes the advice visible. How hard a window pulls and where "dead" begins are choices, picked so that ordinary houses show a useful spread. They are constants at the top of `HBFlow.cs`.
