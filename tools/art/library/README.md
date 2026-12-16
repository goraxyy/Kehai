# Kehai model library

Open `Builds/Model Library/index.html` in the main project, or browse `Builds/Model Library/Models` in Finder. Search by object name, product SKU, brand, source folder or filename. Select a result to see its original path, available preview and file links. Everything works offline.

## Refresh after an art delivery

Run from the checkout containing this tool. Pass the path of the main Unity project, which holds the local art. Python 3.9 or later on macOS is sufficient.

```sh
python3 tools/art/library/catalogue.py --project ~/Developer/Kehai
python3 tools/art/library/catalogue.py --project ~/Developer/Kehai --verify
python3 -B -m unittest discover -s tools/art/library
```

The generator scans the project’s entire `Assets` tree, `Builds/Design Review` and the `Products`, `Props` and `archive` folders under `~/Desktop/KehaiRelated`. Pass `--related /path/to/KehaiRelated` to override that last root. A refresh lists any missing roots. The manifest records the source folders it scanned.

## What each entry represents

| Status | Meaning |
| --- | --- |
| Runtime | Art present in the Unity project's own Assets, including generated meshes. A scene can use a subset. |
| Vendor | Imported third-party content in Assets. |
| Review | Local design work, including editable Blender files, FBX exports, Unity packages and exchange meshes. |
| Source | Product and prop authoring files and exports from the external library. |
| Archive | Archived work, recovery files and Blender backups. |

Finder groups links by category, status and entry type. Existing `KH_` identifiers retain their spelling, for example `KH_Stock_Carton_Sealed_01.fbx`. Other links use `KH_<category>_<original name>.<extension>`. Roadside and base-game product prefabs have separate folders, as do each of the review exchanges. Files still sharing the same Finder name in the same folder get a suffix derived from their source path. A mesh, its prefab and its authoring file can all have entries. Use the entry type and status when counting a particular kind of asset.

A Unity mesh entry is a serialized Mesh object (class 43) or a binary native asset whose importer identifies the main object as a mesh. Model-prefab detection follows YAML mesh references and nested prefab chains. Scene entries identify scenes with detected geometry, prefab/model references or a geometry builder. Geometry-code entries point to scripts containing recognized mesh-building or primitive-creation calls. These are static references. Objects made only at runtime can be inspected in the linked builder and their instance counts depend on the game.

Each M2 exchange member links to its shared `market.json`. Its name, role, triangle count and companion geometry path are in `manifest.json`. Open the original folder for the binary and textures. Unity packages and Blender scenes are listed as containers. A standard Python install cannot enumerate all of their embedded meshes. Only the catalogue and links live under `Builds/Model Library`; open the original source folder for external texture and material dependencies.

The generator checks every link, preview and exchange geometry path when refreshing. A rerun updates its own links and files. It leaves unrelated files in place and stops if a named link has been replaced with someone’s file. The original Unity files, GUIDs and model source paths stay intact.
