# Receiving and recycling props

The private delivery lives in `Builds/Design Review/Shop Props`. Open `Source/KH_ShopProps_01.blend` for the layout with its packed texture. The second stacked carton is a review instance. `Exports` holds eight individual FBX files, one shared base color atlas and `Models.json` with measured bounds, pivots and triangle counts. `Review` holds studio views.

| Identifier within the set | What distinguishes it |
|---|---|
| `Waste_PublicBin` | Wider body with an exterior pull |
| `Waste_GeneralBin` | Dark rim and an open liner |
| `Waste_PaperBin` | Blue rim and a narrow paper slot |
| `Waste_PlasticBin` | Gold rim and a round bottle opening |
| `Stock_Carton_Sealed` | Kraft board, packing tape, straps and a shipping label |
| `Stock_Carton_Open` | Hollow carton with four individually folded flaps |
| `Stock_ColdBox` | Insulated body with a raised lid, blue straps and cold-chain label |
| `Stock_ReturnCrate` | Open lattice sides, molded rim and handholds |

Names use `KH_<family>_<object>[_<variant>]_<two-digit revision>`. Keep the same identifier on the mesh, object and export. Module names used by the roadside importer and product SKUs keep their existing contracts. All dimensions use metres. Bin origins are at the bottom center. Carryable props use the bounds center. Blender's axes are X for width, Y for depth and Z for height. The front faces negative Y. Each FBX references the adjacent atlas and has one material slot. Keep them together.

## Repeat the build

From the repository root, use Blender 5.3, Python 3 with Pillow and NumPy, and the standard macOS Arial, DIN and Hiragino fonts. Use a fresh output folder to keep reviewed work. This example holds the project's shared heavy-job lock throughout the Blender work.

```bash
(
  set -eu
  dst="$PWD/Builds/Design Review/Shop Props Rebuild"
  test ! -e "$dst"
  tool="$PWD/tools/art/props"
  blender="$HOME/Library/Application Support/Steam/steamapps/common/Blender/Blender.app/Contents/MacOS/Blender"
  python3 "$tool/print_atlas.py" "$dst/Exports"
  python3 tools/run/lock.py take "Receiving props" --pid $$
  trap 'python3 tools/run/lock.py release --pid $$' EXIT
  "$blender" -b --factory-startup -noaudio --python-exit-code 8 --python "$tool/make_props.py" -- "$dst"
  "$blender" -b --factory-startup -noaudio --python-exit-code 8 --python "$tool/check_props.py" -- "$dst"
  "$blender" -b "$dst/Source/KH_ShopProps_01.blend" -noaudio --python-exit-code 8 --python "$tool/preview.py" -- "$dst" final
  "$blender" -b "$dst/Source/KH_ShopProps_01.blend" -noaudio --python-exit-code 8 --python "$tool/preview.py" -- "$dst" cards
)
```

The check imports every FBX into an empty file. It verifies the model name, pivot, size, nonzero triangles, UV coordinates and texture path. Check the [game-specific integration notes](../../../docs/agents/art/SHOP_ART.md) before replacing a live visual.
