# The store's shell, for the art

**Generated** by `Kehai → Art → Export store shell` (`StoreShellExport.cs`) from the store scene as saved on
2026-11-26 23:08: do not edit by hand. Everything here, and more, is in [`store_shell.json`](store_shell.json), for tools.
What Codex builds from it (M3): [`M3_BRIEF.md`](M3_BRIEF.md).

Metres, Unity axes: x east, y up, z north (the street). Blender: X = x, Y = z, Z = y.
The rooms and wall lines are the layout the mini store is built from (`MiniStore.cs`), so Codex's mini store follows
them at half the distance. Heights, thicknesses, doorways, doors and lamps are measured in the scene.

## Rooms

| Room | x | z | Size (m) | Outdoors | Floor y | Ceiling y | Lamps |
|---|---|---|---|---|---|---|---|
| Lobby | 25.00..85.00 | -120.00..-110.00 | 60.00 × 10.00 |  | 0.02 | 3.65 | 24 |
| Sales floor | 25.00..85.00 | -175.00..-120.00 | 60.00 × 55.00 |  | 0.02 | 8.00 | 132 |
| WC | 10.00..25.00 | -123.33..-110.00 | 15.00 × 13.33 |  | 0.02 | 3.65 | 9 |
| Office | 10.00..25.00 | -136.67..-123.33 | 15.00 × 13.34 |  | 0.02 | 3.65 | 6 |
| Staff room | 10.00..25.00 | -150.00..-136.67 | 15.00 × 13.33 |  | 0.02 | 3.65 | 9 |
| Backstreet | 10.00..25.00 | -175.00..-150.00 | 15.00 × 25.00 | yes | 0.02 | open | 3 |
| Stockroom | 10.00..55.00 | -190.00..-175.00 | 45.00 × 15.00 |  | 0.00 | 8.00 | 27 |
| Cold storage | 55.00..85.00 | -190.00..-175.00 | 30.00 × 15.00 |  | 0.00 | 8.00 | 18 |

## Walls

Thickness and top from the colliders on the line (what plays); "look" from the renderers on it (linings both sides, parapets).
Openings are where nothing stands at 1 m: (from..to along the wall, the head's height, the door in it).

| Wall | Thickness (collider / look) | Top (collider / look) | Openings |
|---|---|---|---|
| (10.00, -110.00) → (85.00, -110.00) | 0.15 / 0.28 | 9.09 / 9.09 | 41.01..44.01, head 2.50, `Auto_Double_Door_01`; 66.01..69.01, head 2.50, `Auto_Double_Door_03` |
| (10.00, -190.00) → (85.00, -190.00) | 0.08 / 0.22 | 9.09 / 9.09 | none |
| (10.00, -190.00) → (10.00, -110.00) | 0.13 / 0.36 | 9.09 / 9.09 | -175.00..-149.93, head 4.00 |
| (85.00, -190.00) → (85.00, -110.00) | 0.08 / 0.28 | 9.09 / 9.09 | none |
| (25.00, -120.00) → (85.00, -120.00) | 0.03 / 0.15 | 8.00 / 8.00 | 41.01..44.01, head 2.50, `Auto_Double_Door_02`; 66.01..69.01, head 2.50, `Auto_Double_Door_04` |
| (25.00, -175.00) → (25.00, -110.00) | 0.18 / 0.73 | 8.00 / 8.00 | -143.25..-141.75, head 2.52, `Hinge_Staff_Door_01`; -130.75..-129.25, head 2.52, `Hinge_Staff_Door_01`; -117.45..-115.95, head 2.52, `Hinge_Staff_Door_01` |
| (10.00, -123.33) → (25.00, -123.33) | 0.08 / 0.15 | 8.00 / 8.00 | none |
| (10.00, -136.67) → (25.00, -136.67) | 0.05 / 0.15 | 8.00 / 8.00 | 22.75..24.25, head 2.52, `Hinge_Staff_Door_01` |
| (10.00, -150.00) → (25.00, -150.00) | 0.18 / 0.15 | 8.00 / 8.00 | 16.75..18.25, head 2.52, `Hinge_Staff_Door_01` |
| (10.00, -175.00) → (85.00, -175.00) | 0.08 / 0.03 | 8.00 / 8.00 | 16.56..18.44, head 2.50, `Door_04`; 41.56..43.44, head 2.50, `Door_03`; 66.56..68.44, head 2.50, `Door_05` |
| (55.00, -190.00) → (55.00, -175.00) | 0.08 / 0.15 | 8.00 / 8.00 | -183.44..-181.56, head 2.50, `Door_06` |

## Where the scene and the layout differ

- Wall (10.00, -190.00) → (10.00, -110.00): an opening the layout doesn't have: -175.00..-149.93 (25.08 m).
- Wall (10.00, -136.67) → (25.00, -136.67): the doorway at 22.60 is 22.75..24.25 (1.50 m) in the scene, 1.70 m in the layout.

## Doors, lamps, outside

- **Doors:** 4 automatic pairs and 9 hinged doors. They stay the game's.
- **Lamps:** 254 lights in the building and outside, by area: Sales floor 132, Stockroom 27, Lobby 24, Cold storage 18, Street 18, Staff room 9, WC 9, Pavement 8, Office 6, Backstreet 3.
- **Parking_Floor_01:** x 0.00..98.00, z -105.50..-53.50.
- **Public_Approach_Road_Floor_01:** x -7.00..105.00, z -53.50..-43.50.
- **Backstreet_Floor_01:** x 10.08..24.93, z -174.93..-150.08.

## The building's renderers (what M3's art takes over)

| Kind | Renderers | By area |
|---|---|---|
| wall | 480 | Sales floor 100, South yard 91, West alley 84, Lobby 77, Pavement 67, Cold storage 20, Backstreet 18, WC 9, Stockroom 7, Office 4, Staff room 3 |
| floor | 8 | Street 2, Lobby 1, Office 1, Sales floor 1, Staff room 1, WC 1, Backstreet 1 |
| ceiling | 5 | Lobby 1, Office 1, Sales floor 1, Staff room 1, WC 1 |
| facade | 14 | Pavement 5, Sales floor 3, South yard 3, Street 3 |

Each one's path, box, turn, mesh and materials are in the JSON's `building_renderers`. "patch" is the rooms' floor and
ceiling patches (`RoomLighting`), which the game builds at load (0 in the scene as saved).

Kept in the building's folders but not taken as building (they stay the game's look), by count:
`White_Jamb` 16, `Stream_Colour` 9, `White_Header` 8, `Sales_Floor_Security_Antenna` 4, `PAPER` 3, `Paper_Bin` 3, `PLASTIC` 3, `Plastic_Bin` 3, `WASTE` 3, `Waste_Bin` 3, `Kitchen_Wall_Shelf` 1.
