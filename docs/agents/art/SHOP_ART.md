# Store art handoff · 16 December 2026

Open `Builds/Model Library/index.html` in the **main private project**. Pick a preview or search by name, then expand a result for its path, source and preview. The same catalogue is browsable in Finder under `Builds/Model Library/Models`, grouped by category, status and file type. [Refresh and naming rules](../../../tools/art/library/README.md)

## What's modeled

| Area | State |
|---|---|
| Full store in private builds | M1 uses the [roadside products and gondolas](../../you/plans/full-store-art.md). Products outside that set keep their existing look. |
| Mini store | The private master includes the shop shell, entrance, road and parking area, checkout, signage, shelf bays, packaging and lighting. Its building still follows the smaller floor plan. |
| Remaining full-store fixtures | The 1 December private review includes all 15 types. End pieces, corners, wall runs and checkout racks carry forward. The new chiller and freezer keep the original case sizes, pivots, shelves and powered strips. |
| Receiving and waste | New freestanding review models with one shared material. See [the prop list and rebuild steps](../../../tools/art/props/README.md). |
| Characters | Karen, Mori and Nao have private rigged studies. Their models are on hold. Use the [character study](CHARACTER_STUDY.md) for the next review. |

## Private integration notes

The full exchange is in `Builds/Design Review/Karen Mini Store/Night Market/Roadside Market/Game Ready/Cold Cases 02/Exchange-full-store`. The revised master and studio view sit beside it. [Rebuild and verify the cabinets](../../../tools/art/fixtures/README.md)

- **Earlier review.** The [original brief](M2_BRIEF.md) estimated 138 replacements. The inventory adds up to 140 instances. In the December 1 review, all 137 active fixtures received modules. Three single-sided shelves under the tills were disabled. Count active fixtures in the build being checked.
- **Known issue.** The original `FurnitureDoor.assembly` sometimes points to the entire cabinet. In that case `StoreRoadside.Moves` can keep both the old and the replacement shells visible. The review-only fix is in `Game Ready/Full store M2 review/Cabinet body visibility.patch`. Apply the descendant check when integrating, preserve the hinge and moving leaves, and test open and closed doors. The previous visual check covered the old models.
- **This revision.** The binary comparison permits changes only to the two cabinet bodies. Import the complete exchange in a private review project. Check shelf and product alignment, power loss and restoration, door clearance, the mini store, and the [paired frame test](../../you/plans/full-store-art.md). The studio renders cannot answer those questions.
- **Freestanding props.** These exports are separate from the exchange. Keep the game's interaction, bag positions, colliders, return spots and product labels. The cartons are individual parcels, smaller than the game’s rack-sized pickup volumes. Fit a group to each volume before replacing those visuals. The waste station already draws stream labels. Show just one label per bin.

The main Unity project, private masters and the full-size building work are independent of this delivery. Keep art, scenes, preview images and generated catalogues out of the public repository.
