"""Build a read-only index of Kehai's editable and imported 3D art."""
import argparse
from collections import Counter
import fcntl
import hashlib
import json
import os
from pathlib import Path
import re
import tempfile

MODELS = set(".fbx .dae .blend .obj .glb .gltf .3ds .3dm .max .ma .mb .abc .usd .usda .usdc .usdz .ply .stl .dxf .c4d .lwo .lws .x3d .vrm".split())
GROUPS = {
    "Waste and cleaning": r"^dirt$|trash|waste|recycl|cleaning|mop|public\s?bin|sanitary\s?bin|binbag|caution\s?sign",
    "Stock and storage": r"carton|crate|pallet|car[d]?board|stock|storage|locker|workbench|cabinet|barrel|electricbox",
    "Checkout": r"checkout|till\b|register|queue|service\s?counter",
    "Shelving and refrigeration": r"shel(f|v)|chiller|freezer|fridge|^bay[_ ]",
    "Security and electronics": r"camera|security|microphone|cctv|radio|monitor|laptop|keyboard|pa[_ ]box|alarm",
    "Lighting and signs": r"light|lamp|lantern|poster|sign|marquee|screen|pylon",
    "Parking and exterior": r"parking|parked|outdoor|bollard|downpipe|bike|evcharger|yard|asphalt|street|forecourt",
    "Architecture": r"shell|wall|pillar|roof|door|floor|ceiling|stair",
}
GENERATOR = re.compile(r"\b(?:GameObject\.CreatePrimitive|new\s+Mesh\s*[({]|Mesh\.CombineMeshes|SandboxKit\.(?:Box|Cube|Cylinder|Sphere))")
GUID = re.compile(rb"^guid: ([0-9a-f]{32})", re.M)
MESH = re.compile(rb"^\s*m_Mesh: \{fileID: (-?\d+)", re.M)
SOURCE = re.compile(rb"^\s*m_SourcePrefab: \{[^}]*guid: ([0-9a-f]{32})", re.M)
PROJECT_ROOTS = {"!_Project", "KehaiRoadsideArt", "_Recovery"}
ROLENAMES = {"Product":"Products", "Dressing":"Store dressing", "Shelf":"Shelving and refrigeration",
             "Shell":"Architecture", "Checkout":"Checkout", "Module":"Store fixtures"}
MARKER = "kehai-model-library-v1"


def safe_name(value):
    clean = re.sub(r'[^\w.+-]+', '_', value, flags=re.UNICODE).strip('._')
    return clean[:130] or "Untitled"


def friendly(value):
    value = re.sub(r"^KH_", "", value)
    value = re.sub(r"(?<=[a-z])(?=[A-Z])", " ", value)
    return " ".join(value.replace("_", " ").split())


def category(name, path, collection):
    lower = path.as_posix().lower()
    if name == "Art" or name.startswith(("KH_ShopProps", "KehaiProps", "Kehai - Roadside Market", "Kehai - Night Market", "Kehai - Karen Mini Store")):
        return "Collections"
    if re.search(r"coffee.?machine|vending.?machine", name, re.I):
        return "Store fixtures"
    if "/characters/" in lower:
        return "Characters"
    if re.search(r"product catalogue|supermarketproducts|bag_chips|pipisi_can|^noodles$|^item_|^breakfast_cereal$", name, re.I):
        return "Products"
    if collection == "Products" or any(s in lower for s in ("/models/stylized/", "pandazole kitchen food", "food and groceries", "/items/products/", "/prefabs/products/")) or name.lower().startswith("sku_"):
        return "Products"
    for group, pattern in GROUPS.items():
        if re.search(pattern, name, re.I):
            return group
    for key, group in (("/staffroom/", "Staff room"), ("/office/", "Office"), ("/publicinteriors/", "Public interior"), ("/brokenvector/", "Stock and storage")):
        if key in lower:
            return group
    if "cold cases" in lower or re.search(r"(retail_)?(chiller|freezer)", name, re.I):
        return "Shelving and refrigeration"
    if "dress_cell" in name.lower():
        return "Store dressing"
    return "Store fixtures" if "storefinish" in lower else "Other models"


def read_meta(path):
    meta = Path(str(path) + ".meta")
    return meta.read_bytes() if meta.exists() else b""


def status(collection, path, relative):
    if collection == "Archive" or re.search(r"\.blend\d+$|\.before[-.]|/archive/", path.as_posix(), re.I):
        return "Archive"
    if collection == "Unity":
        if relative.parts[0] == "_Recovery":
            return "Archive"
        if relative.parts[0] not in PROJECT_ROOTS or "_ThirdParty" in relative.parts:
            return "Vendor"
        return "Runtime"
    return "Review" if collection == "Design Review" else "Source"


def scan(project, related):
    roots = {"Unity":project / "Assets", "Design Review":project / "Builds/Design Review",
             "Products":related / "Products", "Props":related / "Props", "Archive":related / "archive"}
    entries, pending, known = [], {}, set()
    products_file = roots["Products"] / "products.json"
    products = {p["id"].lower(): p for p in json.loads(products_file.read_text())["products"]} if products_file.is_file() else {}
    images = {}
    for collection in ("Products", "Props"):
        for p in sorted((roots[collection] / "thumbs").glob("*.png")):
            images[p.stem.lower()] = p
    shots = {}
    review = roots["Design Review"]
    shop_dir = review / "Shop Props"
    shop_index = shop_dir / "Exports/Models.json"
    shop_specs = {item["name"]:item for item in json.loads(shop_index.read_text())} if shop_index.is_file() else {}
    shop_previews = sorted((shop_dir / "Review").glob("*.png"),
                           key=lambda p: (p.stem != "Receiving and recycling", p.name))
    if review.is_dir():
        for p in sorted(review.rglob("*")):
            if p.suffix.lower() in {".jpg", ".png", ".webp", ".jpeg"}:
                shots.setdefault(p.stem.lower(), []).append(p)

    def add(path, collection, kind, name=None, group=None, detail=None):
        relative = path.relative_to(roots[collection])
        name = name or path.stem
        state = status(collection, path, relative)
        record = {"name":name, "title":friendly(name), "category":group or category(name, path, collection),
                  "status":state, "kind":kind, "collection":collection, "source":str(path),
                  "location":str(Path(collection) / relative), "details":detail or {}}
        sku = name.lower().removeprefix("sku_")
        if sku in products and record["category"] == "Products":
            p = products[sku]
            record["title"] = p.get("name", record["title"])
            record["details"].update(brand=p.get("brand",""), section=p.get("section",""), sku=sku)
        preview = images.get(sku) if state not in {"Vendor", "Archive"} else None
        if collection == "Design Review" and not preview:
            keys = [name.lower(), name.lower() + " - portrait", "portrait", "full figure"]
            for key in keys:
                preview = next((p for p in shots.get(key, []) if p.is_relative_to(path.parent) or
                                (name.startswith("KH_") and p.is_relative_to(path.parent.parent))), None)
                if preview:
                    break
        if not preview and collection == "Design Review" and "Cold Cases 02" in relative.parts:
            if path.suffix == ".blend" or re.search("chiller|freezer", name, re.I):
                preview = next((p for p in shots.get("cold cases", []) if "Cold Cases 02" in p.parts), None)
        if path.is_relative_to(shop_dir):
            if name in shop_specs:
                spec = shop_specs[name]
                record["details"].update(size=spec["metres_XYZ"], pivot=spec["pivot"], tri=spec["triangles"])
            if not preview and shop_previews:
                preview = shop_previews[0]
                record["details"]["preview_scope"] = "Collection"
        if preview:
            record["preview"] = str(preview)
        entries.append(record)

    for collection, root in roots.items():
        if not root.is_dir():
            continue
        for path in sorted(root.rglob("*")):
            ext = path.suffix.lower()
            if ext not in MODELS | {".asset", ".unitypackage", ".cs", ".json", ".prefab", ".unity"} and not re.fullmatch(r"\.blend\d+", ext):
                continue
            if not path.is_file():
                continue
            if ext in MODELS or re.fullmatch(r"\.blend\d+", ext):
                kind = "Blender file" if ext.startswith(".blend") else "3D model"
                add(path, collection, kind)
            elif ext == ".unitypackage":
                add(path, collection, "Unity package", group="Collections")
            elif ext == ".json" and path.name == "market.json" and (path.parent / "geometry.bin").is_file():
                for mesh in json.loads(path.read_text())["meshes"]:
                    detail = dict(mesh, geometry=str(path.parent / "geometry.bin"))
                    add(path, collection, "Exchange member", mesh["name"], ROLENAMES.get(mesh["role"]), detail)
                continue
            elif ext == ".asset":
                with path.open("rb") as file:
                    yaml = file.read(5) == b"%YAML"
                    mesh_asset = bool(re.search(rb"^--- !u!43 ", file.read(), re.M)) if yaml else False
                if not mesh_asset and not re.search(rb"^\s*mainObjectFileID: 4300000\s*$", read_meta(path), re.M):
                    continue
                add(path, collection, "Unity mesh")
            elif ext in {".prefab", ".unity"}:
                data = path.read_bytes()
                direct = any(int(value) for value in MESH.findall(data)) or b"--- !u!43 " in data
                refs = set(SOURCE.findall(data))
                # Scenes can keep model-prefab or geometry-builder references in script fields.
                if ext == ".unity":
                    refs.update(re.findall(rb"guid: ([0-9a-f]{32})", data))
                pending[path] = (collection, direct, refs)
                continue
            elif ext == ".cs" and collection == "Unity" and "_Tests" not in path.parts:
                code = re.sub(r"/\*.*?\*/|//[^\n]*", "", path.read_text(errors="replace"), flags=re.S)
                if GENERATOR.search(code):
                    add(path, collection, "Geometry code", group="Geometry builders")
                    match = GUID.search(read_meta(path))
                    if match:
                        known.add(match[1])
                continue
            else:
                continue
            if collection == "Unity":
                match = GUID.search(read_meta(path))
                if match:
                    known.add(match[1])

    # Resolve arbitrarily deep prefab variants and nested model prefabs.
    while pending:
        resolved = [p for p, (_, direct, refs) in pending.items() if direct or refs & known]
        if not resolved:
            break
        for path in resolved:
            collection, _, _ = pending.pop(path)
            if path.suffix == ".unity":
                add(path, collection, "Unity scene", group="Scenes")
            else:
                add(path, collection, "Model prefab")
                match = GUID.search(read_meta(path))
                if match:
                    known.add(match[1])
    assign_links(entries)
    return entries, {key:str(root) for key, root in roots.items() if root.is_dir()}, [key for key, root in roots.items() if not root.is_dir()]


def assign_links(entries):
    for item in entries:
        name, path = item["name"], Path(item["source"])
        canonical = name if re.fullmatch(r"KH_[\w.-]+", name) else "KH_" + safe_name(item["category"]) + "_" + safe_name(name)
        item["id"] = canonical
        folder = Path("Models", item["category"], item["status"], item["kind"])
        # The same SKU can have a game prefab, a new roadside prefab and several
        # review exchanges. Name the edition before falling back to a path digest.
        if item["kind"] == "Exchange member":
            if "Cold Cases 02" in path.parts:
                folder /= "Full store - Cold Cases 02"
            elif path.parent.name == "Exchange-full-store":
                folder /= "Full store - original"
            elif "Transfer Kit" in path.parts:
                folder /= "Mini store"
            else:
                folder /= safe_name(path.parent.parent.name)
        elif item["kind"] == "Model prefab" and item["category"] == "Products":
            if "KehaiRoadsideArt" in path.parts:
                folder /= "Roadside"
            elif "!_Project" in path.parts:
                folder /= "Base game"
        item["link"] = str(folder / (canonical + path.suffix))
    counts = Counter(e["link"].casefold() for e in entries)
    for item in entries:
        if counts[item["link"].casefold()] > 1:
            link = Path(item["link"])
            key = item["location"] + "\n" + item["name"]
            digest = hashlib.sha256(key.encode()).hexdigest()[:10]
            item["link"] = str(link.with_name(link.stem + "__" + digest + link.suffix))
    if len({e["link"].casefold() for e in entries}) != len(entries):
        raise ValueError("Duplicate entry in the same collection member list")


def verify(output, entries):
    for item in entries:
        link = output / item["link"]
        if not link.is_symlink() or link.resolve(strict=True) != Path(item["source"]).resolve(strict=True):
            raise ValueError(f"Broken catalogue link: {link}")
        for path in [item.get("preview"), item["details"].get("geometry")]:
            if path and not Path(path).is_file():
                raise ValueError(f"Missing related file: {path}")


def write_atomic(path, text):
    with tempfile.NamedTemporaryFile(mode="w", dir=path.parent, delete=False, encoding="utf-8") as tmp:
        tmp.write(text)
    os.replace(tmp.name, path)


def publish(output, entries, roots, missing):
    if output.is_symlink():
        raise ValueError(f"Choose a real output directory: {output}")
    output.mkdir(exist_ok=True, parents=True)
    # No extra lock file. Hold a descriptor on the directory across the whole sync.
    handle = os.open(output, os.O_RDONLY)
    try:
        fcntl.flock(handle, fcntl.LOCK_EX)
        manifest = output / "manifest.json"
        if manifest.is_symlink() or (output / "index.html").is_symlink():
            raise ValueError("Refusing to replace a symlinked catalogue index")
        old = json.loads(manifest.read_text()) if manifest.exists() else {}
        if (old or (output / "index.html").exists()) and old.get("format") != MARKER:
            raise ValueError("Output already contains a different index")
        old_links = {i["link"]:i["source"] for i in old.get("entries", [])}
        desired = {i["link"]:i["source"] for i in entries}
        for relative, source in {**old_links, **desired}.items():
            rel = Path(relative)
            if rel.is_absolute() or ".." in rel.parts or rel.parts[0] != "Models":
                raise ValueError(f"Invalid catalogue entry: {rel}")
            path = output / rel
            if any(p.is_symlink() for p in path.parents if p.is_relative_to(output)):
                raise ValueError(f"Symlinked catalogue directory: {path.parent}")
            if path.is_symlink():
                if os.readlink(path) not in {source, old_links.get(relative)}:
                    raise ValueError(f"Unexpected target at {path}")
            elif path.exists():
                raise ValueError(f"Existing file at {path}")
        for name, source in desired.items():
            link = output / name
            if link.is_symlink() and os.readlink(link) == source:
                continue
            link.parent.mkdir(parents=True, exist_ok=True)
            if link.is_symlink():
                link.unlink()
            link.symlink_to(source)
        verify(output, entries)
        data = {"format":MARKER, "roots":roots, "missing_roots":missing, "entries":entries}
        payload = json.dumps(data, ensure_ascii=False, separators=(",", ":")).replace("<","\\u003c")
        template = Path(__file__).with_name("catalogue.html").read_text()
        write_atomic(output / "index.html", template.replace("__CATALOGUE__", payload))
        for name in old_links.keys() - desired.keys():
            link = output / name
            if link.is_symlink():
                link.unlink()
            folder = link.parent
            while folder != output and folder.is_dir() and not any(folder.iterdir()):
                folder.rmdir()
                folder = folder.parent
        write_atomic(manifest, json.dumps(data, indent=2, ensure_ascii=False) + "\n")
    finally:
        os.close(handle)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project", type=Path, required=True, help="Main Unity project with local art")
    parser.add_argument("--related", type=Path, default=Path.home() / "Desktop/KehaiRelated")
    parser.add_argument("--verify", action="store_true", help="Verify the existing manifest and all links")
    args = parser.parse_args()
    project = args.project.resolve()
    output = project / "Builds/Model Library"
    if args.verify:
        entries = json.loads((output / "manifest.json").read_text())["entries"]
        verify(output, entries)
    else:
        if not (project / "Assets").is_dir():
            parser.error("Choose the Unity project containing Assets")
        entries, roots, missing = scan(project, args.related.resolve())
        if missing:
            print("Unavailable source folders:", ", ".join(missing))
        publish(output, entries, roots, missing)
    print(f"{len(entries)} verified records in {output}")
    for status_name, count in sorted(Counter(e["status"] for e in entries).items()):
        print(f"  {status_name}: {count}")


if __name__ == "__main__":
    main()
