"""Build and validate the local Thunderstore draft ZIP for AntiCheat without publishing."""
import hashlib
import json
from pathlib import Path
import shutil
import struct
import subprocess
import tomllib
from zipfile import ZipFile

root = Path(__file__).resolve().parent
toml_data = tomllib.loads((root / "thunderstore.toml").read_text(encoding="utf-8"))
metadata = toml_data["package"]
version = metadata["versionNumber"]
description = metadata["description"]

if len(description) > 250:
    raise SystemExit(f"Description exceeds 250 chars ({len(description)})")

manifest_file = json.loads((root / "thunderstore/manifest.json").read_text(encoding="utf-8"))
expected_deps = [f"{k}-{v}" for k, v in metadata["dependencies"].items()]
if (
    manifest_file["name"] != metadata["name"]
    or manifest_file["version_number"] != version
    or manifest_file["description"] != description
    or manifest_file["website_url"] != metadata["websiteUrl"]
    or manifest_file["dependencies"] != expected_deps
):
    raise SystemExit("thunderstore/manifest.json does not match thunderstore.toml")

# Collect reproducible source files (tracked + untracked non-ignored, excluding build/dist/artifacts)
ls = subprocess.check_output(
    ["git", "-C", str(root), "-c", "core.quotepath=false", "ls-files", "--cached", "--others", "--exclude-standard"],
    encoding="utf-8",
).splitlines()

excluded_prefixes = ("dist/", "artifacts/", ".local/", ".vs/")
excluded_parts = {"bin", "obj"}
source_files = []
for rel in ls:
    rel_norm = rel.replace("\\", "/")
    if any(rel_norm.startswith(p) for p in excluded_prefixes):
        continue
    parts = Path(rel_norm).parts
    if any(p in excluded_parts for p in parts):
        continue
    full = root / rel_norm
    if full.is_file():
        source_files.append(rel_norm)

src_stage = root / "artifacts/source"
if src_stage.exists():
    shutil.rmtree(src_stage)
for rel in source_files:
    dst = src_stage / rel
    dst.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(root / rel, dst)

subprocess.run(["dotnet", "build", "AntiCheat/AntiCheat.csproj", "-c", "Release"], cwd=root, check=True)
subprocess.run(["tcli", "build"], cwd=root, check=True)

archive = root / "dist" / f"{metadata['namespace']}-{metadata['name']}-{version}.zip"
if not archive.is_file():
    raise SystemExit(f"Expected archive not found: {archive}")

dll = root / "AntiCheat/bin/Release/netstandard2.1/AntiCheat.dll"
plugin_zip_path = "BepInEx/plugins/AntiCheat/AntiCheat.dll"
required_locales = [
    "BepInEx/plugins/AntiCheat/locales/localization_cfg.json",
    "BepInEx/plugins/AntiCheat/locales/en_US.json",
    "BepInEx/plugins/AntiCheat/locales/zh_CN.json",
    "BepInEx/plugins/AntiCheat/locales/ko_KR.json",
]

forbidden_tokens = (".local/", "Assembly-CSharp", ".log", ".bak")

with ZipFile(archive) as zf:
    bad = zf.testzip()
    if bad is not None:
        raise SystemExit(f"Corrupt ZIP entry: {bad}")
    names = {i.filename for i in zf.infolist() if not i.is_dir()}
    for f in ("icon.png", "README.md", "manifest.json", "CHANGELOG.md", "LICENSE", "NOTICE.md", plugin_zip_path, *required_locales):
        if f not in names:
            raise SystemExit(f"Missing required ZIP file: {f}")
    for n in names:
        if any(tok in n for tok in forbidden_tokens):
            raise SystemExit(f"Forbidden file leaked into ZIP: {n}")
    for loc in required_locales:
        json.loads(zf.read(loc).decode("utf-8-sig"))
    for doc in ("README.md", "CHANGELOG.md", "LICENSE", "NOTICE.md"):
        text = zf.read(doc).decode("utf-8")
        if not text.strip():
            raise SystemExit(f"Empty doc in ZIP: {doc}")
    z_manifest = json.loads(zf.read("manifest.json").decode("utf-8"))
    if (
        z_manifest["name"] != metadata["name"]
        or z_manifest["version_number"] != version
        or z_manifest["description"] != description
        or z_manifest["dependencies"] != expected_deps
    ):
        raise SystemExit(f"ZIP manifest mismatch: {z_manifest}")
    icon = zf.read("icon.png")
    if not icon.startswith(b"\x89PNG\r\n\x1a\n") or struct.unpack(">II", icon[16:24]) != (256, 256):
        raise SystemExit("icon.png must be a 256x256 PNG")
    if zf.read(plugin_zip_path) != dll.read_bytes():
        raise SystemExit("ZIP AntiCheat.dll does not match Release build")
    src_in_zip = [n for n in names if n.startswith("Source/")]
    if len(src_in_zip) != len(source_files):
        raise SystemExit(f"Source count mismatch: zip={len(src_in_zip)} expected={len(source_files)}")

sha = hashlib.sha256(archive.read_bytes()).hexdigest().upper()
print(f"OK: {archive.name} | files={len(names)} | bytes={archive.stat().st_size} | desc_len={len(description)} | SHA-256={sha}")
