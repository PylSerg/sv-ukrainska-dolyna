#!/usr/bin/env python3
"""Prepare local release archives from the existing RC6 and engine-source ZIPs."""
import argparse
import json
from pathlib import Path, PurePosixPath
import zipfile

VERSIONS = {
    "UkrainianValley.Localization": ("1.0.0-rc.6", "1.0.0"),
    "UkrainianValley.Hyphenation": ("0.1.0-alpha.15", "0.1.0-alpha.15"),
    "UkrainianValley.LanguageBridge": ("0.1.0-alpha.3", "0.1.0-alpha.3"),
}

def read_archive(path):
    with zipfile.ZipFile(path) as z:
        if z.testzip() is not None:
            raise ValueError(f"CRC failure: {path}")
        entries = {}
        for info in z.infolist():
            name = info.filename
            p = PurePosixPath(name)
            if p.is_absolute() or ".." in p.parts or "\\" in name or ":" in name or name in entries:
                raise ValueError(f"Unsafe or duplicate ZIP path: {name}")
            entries[name] = (info, z.read(info))
        return entries

def prepare(source, required):
    entries = read_archive(source)
    changed = {}
    found = set()
    for name, (info, data) in entries.items():
        p = PurePosixPath(name)
        if p.name.lower() == "manifest.json":
            m = json.loads(data.decode("utf-8-sig"))
            uid = m.get("UniqueID")
            if uid not in VERSIONS:
                continue
            old, new = VERSIONS[uid]
            if m.get("Version") != old:
                raise ValueError(f"Unexpected version in {name}: {m.get('Version')}")
            if uid in found:
                raise ValueError(f"Duplicate module manifest: {uid}")
            found.add(uid)
            m["Author"] = "PylSerg"
            m["Version"] = new
            changed[name] = (json.dumps(m, ensure_ascii=False, indent=2) + "\n").encode("utf-8")
        elif p.suffix.lower() in {".md", ".txt"} and p.name.lower() != "dictionary.tsv":
            try:
                s = data.decode("utf-8")
            except UnicodeDecodeError:
                continue
            t = s.replace("Kvokazavr", "PylSerg")
            if p.name.lower().startswith(("readme", "install")):
                t = t.replace("1.0.0-rc.6", "1.0.0")
            if t != s:
                changed[name] = t.encode("utf-8")
    if found != required:
        raise ValueError(f"{source}: expected {required}, found {found}")
    return entries, changed

def write_archive(target, entries, changed):
    if target.exists():
        raise FileExistsError(f"Refusing to overwrite {target}")
    temporary = target.with_suffix(".zip.tmp")
    if temporary.exists():
        raise FileExistsError(temporary)
    try:
        with zipfile.ZipFile(temporary, "x") as z:
            for name, (info, data) in entries.items():
                z.writestr(info, changed.get(name, data))
        actual = read_archive(temporary)
        if actual.keys() != entries.keys():
            raise ValueError("Archive entry set changed")
        for name, (_, data) in entries.items():
            if actual[name][1] != changed.get(name, data):
                raise ValueError(f"Verification failed: {name}")
        temporary.rename(target)
    finally:
        if temporary.exists():
            temporary.unlink()
    print(f"{target}: verified {len(entries)} entries; {len(changed)} changed")
    for name in sorted(changed):
        print(f"  {name}")

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("rc6", type=Path)
    parser.add_argument("source", type=Path)
    parser.add_argument("--output", type=Path, default=Path("dist"))
    args = parser.parse_args()
    all_modules = set(VERSIONS)
    engines = all_modules - {"UkrainianValley.Localization"}
    runtime_entries, runtime_changes = prepare(args.rc6, all_modules)
    source_entries, source_changes = prepare(args.source, engines)
    args.output.mkdir(parents=True, exist_ok=True)
    runtime = args.output / "Ukrainska_Dolyna_1.0.0_Universal.zip"
    source = args.output / "Ukrainska_Dolyna_1.0.0_Engines_source.zip"
    if runtime.exists() or source.exists():
        raise FileExistsError("Release output already exists")
    write_archive(runtime, runtime_entries, runtime_changes)
    write_archive(source, source_entries, source_changes)

if __name__ == "__main__":
    main()
