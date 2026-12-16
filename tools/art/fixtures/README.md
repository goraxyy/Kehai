# Cold case revision 02

These scripts work on a **private copy** of the complete M2 library. The original full-store and mini-store files stay untouched. The models keep the two module names, the original three deck heights and the Ceramic and Lamp atlas slots. Doors, labels, lighting controls, collision and stock remain in the game. The two temperature displays are decorative.

## Rebuild

Run from the repository root with the private Game Ready directory available. Point `source_dir` at that directory and choose an **unused** output directory. Each Blender run requires the [shared heavy-job lock](../../run/README.md#runner-settings). The commands below hold it through the export and render.

```bash
(
  set -e
  source_dir="Builds/Design Review/Karen Mini Store/Night Market/Roadside Market/Game Ready"
  destination="$source_dir/Cold Cases 02"
  blender="$HOME/Library/Application Support/Steam/steamapps/common/Blender/Blender.app/Contents/MacOS/Blender"
  scripts="tools/art/fixtures"
  python3 tools/run/lock.py take "Cold case art" --pid $$
  trap 'python3 tools/run/lock.py release --pid $$' EXIT
  "$blender" -b -noaudio --factory-startup "$source_dir/Kehai - Roadside Market Full Store.blend" \
    --python-exit-code 8 --python "$scripts/cold_cases.py" -- "$destination"
  python3 "$scripts/verify_cold_cases.py" "$source_dir/Transfer Kit/Exchange-full-store" \
    "$destination/Exchange-full-store"
  "$blender" -b -noaudio --factory-startup "$destination/Kehai - Roadside Market Full Store - Cold Cases 02.blend" \
    --python-exit-code 8 --python "$scripts/preview_cold_cases.py" -- "$destination"
)
```

The generator expects the existing private M2 exporter in `Transfer Kit/export_market.py`. It writes the full exchange to preserve the mini store. The verifier reads the binary geometry, checks bounds, normals, UVs, triangle counts and indices, compares each unchanged mesh byte for byte and checks textures and material descriptions. It expects the December M2 source count. Review the expected counts when a later source revision adds assets.

## Review

Open the saved Blender file and switch to **M2 • Full store fixture library**. The two case bodies use the original gameplay pivots. The PNG is a Cycles studio view with the production color atlas and temporary lights. It does not show runtime doors or products.

For Unity, follow the [M2 brief](../../../docs/agents/art/M2_BRIEF.md). Check that the game hides the old stationary cabinet while retaining the moving door assembly. Inspect door clearance and stocked shelves in Play mode, then measure frame time in the private build.
