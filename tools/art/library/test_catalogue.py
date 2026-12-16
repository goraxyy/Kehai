import json
import os
from pathlib import Path
import tempfile
import unittest

from catalogue import publish, scan, verify


class CatalogueTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.project = Path(self.temp.name) / "project"
        self.assets = self.project / "Assets"
        self.review = self.project / "Builds/Design Review"
        self.output = self.project / "Builds/Model Library"
        self.related = Path(self.temp.name) / "Related"
        for root in (self.assets, self.review, *(self.related / name for name in ("Products", "Props", "archive"))):
            root.mkdir(parents=True)

    def put(self, path, content="", guid=None):
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(content)
        if guid:
            Path(str(path) + ".meta").write_text(f"guid: {guid}\n")
        return path

    def build(self):
        rows, roots, missing = scan(self.project, self.related)
        publish(self.output, rows, roots, missing)
        return rows

    def test_unity_filters_and_nested_models(self):
        folder = self.assets / "!_Project"
        model_guid, prefab_guid, variant_guid, code_guid = (c * 32 for c in "abcd")
        self.put(folder / "model.fbx", guid=model_guid)
        self.put(folder / "A.prefab", f"  m_SourcePrefab: {{fileID: 1, guid: {prefab_guid}}}", variant_guid)
        self.put(folder / "Z.prefab", f"  m_SourcePrefab: {{fileID: 1, guid: {model_guid}}}", prefab_guid)
        self.put(folder / "Primitive.prefab", "  m_Mesh: {fileID: 10202}")
        self.put(folder / "Invisible.prefab", "  m_Mesh: {fileID: 0}")
        self.put(folder / "Lamp.asset", "%YAML 1.1\n--- !u!43 &1\nMesh:\n")
        binary = self.put(folder / "Binary.asset", "binary")
        self.put(Path(str(binary) + ".meta"), "NativeFormatImporter:\n  mainObjectFileID: 4300000\n")
        self.put(folder / "Navigation.asset", "%YAML 1.1\n--- !u!238 &1\n")
        self.put(folder / "Store.cs", "var go = GameObject.CreatePrimitive(type);", code_guid)
        self.put(folder / "Endless.unity", f"  m_Script: {{fileID: 11500000, guid: {code_guid}}}")
        self.put(folder / "Notes.cs", "// GameObject.CreatePrimitive(type);")
        self.put(self.assets / "BrokenVector/Crate.dae")
        entries = {row["name"]: row for row in self.build()}
        self.assertEqual(set(entries), {"model", "A", "Z", "Primitive", "Lamp", "Binary", "Store", "Endless", "Crate"})
        self.assertEqual(entries["Endless"]["kind"], "Unity scene")
        self.assertEqual(entries["Crate"]["status"], "Vendor")

    def test_exchange_links_canonical_names_and_rebuild(self):
        name = "KH_Stock_Carton_Sealed_01"
        source = self.put(self.review / "Shop Props/Exports" / (name + ".fbx"))
        self.put(self.related / "Props/KehaiProps.blend1")
        self.put(self.related / "archive/Removed.fbx")
        for folder in ("M2", "Earlier"):
            self.put(self.review / folder / "geometry.bin")
            self.put(self.review / folder / "market.json", json.dumps(
                {"meshes":[{"name":"Retail_Chiller", "role":"Module", "tri":9}]}))
        entries = self.build()
        found = next(item for item in entries if item["name"] == name)
        self.assertEqual(found["id"], name)
        self.assertEqual(Path(found["link"]).name, name + ".fbx")
        self.assertEqual(found["category"], "Stock and storage")
        members = [item for item in entries if item["kind"] == "Exchange member"]
        self.assertEqual(len(members), 2)
        self.assertNotEqual(members[0]["link"], members[1]["link"])
        self.assertEqual(sum(item["status"] == "Archive" for item in entries), 2)
        self.assertEqual(self.build(), entries)
        self.assertEqual(source.read_text(), "")
        keep = self.put(self.output / "Models/Personal note.txt", "owner")
        source.unlink()
        remaining = self.build()
        verify(self.output, remaining)
        self.assertFalse(os.path.lexists(self.output / found["link"]))
        self.assertEqual(keep.read_text(), "owner")

    def test_verify_and_preserve_replaced_files(self):
        self.put(self.related / "Props/Pump.fbx")
        entries = self.build()
        link = self.output / entries[0]["link"]
        link.unlink()
        self.put(link, "user data")
        with self.assertRaises(ValueError):
            verify(self.output, entries)
        with self.assertRaises(ValueError):
            self.build()
        self.assertEqual(link.read_text(), "user data")


if __name__ == "__main__":
    unittest.main()
