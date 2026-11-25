from argparse import ArgumentParser
from hashlib import sha1, sha256
from io import BytesIO
from json import loads
from os import replace
from pathlib import Path
from struct import unpack
from tempfile import TemporaryDirectory
from zipfile import ZIP_DEFLATED, ZipFile
from zlib import decompress


ROOT = Path(__file__).resolve().parents[1]
MOD = ROOT / "src" / "DrunkenTwinForms"
BUILD = ROOT / ".local" / "build"


def check(condition, message):
    if not condition:
        raise ValueError(message)


def read_string(stream):
    length = 0
    for shift in range(0, 35, 7):
        raw = stream.read(1)
        check(raw, "Incomplete tModLoader string")
        byte = raw[0]
        length |= (byte & 127) << shift
        if byte < 128:
            value = stream.read(length)
            check(len(value) == length, "Truncated tModLoader string")
            return value.decode("utf-8")
    raise ValueError("Invalid tModLoader string length")


def read_package(file):
    stream = BytesIO(file.read_bytes())
    check(stream.read(4) == b"TMOD", "Expected a tModLoader package")
    loader_version = read_string(stream)
    expected = stream.read(20)
    stream.read(256)
    length, = unpack("<I", stream.read(4))
    payload = stream.read()
    check(len(payload) == length and sha1(payload).digest() == expected, "Broken tModLoader payload")
    stream = BytesIO(payload)
    name = read_string(stream)
    version = read_string(stream)
    count, = unpack("<I", stream.read(4))
    headers = [(read_string(stream), *unpack("<II", stream.read(8))) for _ in range(count)]
    entries = {}
    for path, size, stored in headers:
        contents = stream.read(stored)
        if size != stored:
            contents = decompress(contents, -15)
        check(len(contents) == size and path not in entries, f"Invalid packed entry: {path}")
        entries[path] = contents
    check(stream.read() == b"", "Unexpected trailing payload")
    return name, version, loader_version, entries


def publish(build=BUILD):
    mod_file = build / "Mods" / f"{MOD.name}.tmod"
    name, version, loader, packed = read_package(mod_file)
    settings = dict(line.strip().split(" = ", 1) for line in (MOD / "build.txt").read_text("utf-8-sig").splitlines() if " = " in line)
    check(name == MOD.name and version == settings["version"], "Package identity differs from the working source")
    check(packed[name + ".dll"][:2] == b"MZ", "Compiled mod assembly missing")
    files = sorted(path for path in MOD.rglob("*") if path.is_file()
                   and not any(part in {".git", ".vs", "obj", "bin"} for part in path.relative_to(MOD).parts)
                   and path.suffix not in {".user", ".suo"})
    reports = build / "reports"
    source_hashes = {path.relative_to(MOD).as_posix(): sha256(path.read_bytes()).hexdigest() for path in files}
    check(source_hashes == loads((reports / "source-manifest.json").read_text("utf-8-sig")),
          "Source has changed. Run Build-Mod.ps1 -Verify from a fixed snapshot.")
    for path in files:
        relative = path.relative_to(MOD).as_posix()
        if path.suffix == ".hjson" or relative == "icon.png":
            check(packed[relative] == path.read_bytes(), f"Packaged resource differs: {relative}")
        if path.suffix == ".png" and relative != "icon.png":
            raw = packed[relative[:-4] + ".rawimg"]
            png_size = unpack(">II", path.read_bytes()[16:24])
            fmt, width, height = unpack("<III", raw[:12])
            check(fmt == 1 and (width, height) == png_size and len(raw) == 12 + 4 * width * height, f"Bad game texture: {relative}")
    report = (reports / "verify.engine.log").read_text("utf-8-sig")
    markers = (
        "DUST_CHECK ALL PASSED", "ZUN_CHECK ALL PASSED", "SIX_SCHOOLS_CHECK ALL PASSED",
        "TEST_ITEMS_CHECK ALL PASSED", f"v{version}",
    )
    check(all(mark in report for mark in markers), "Run Build-Mod.ps1 -Verify before publishing")
    data = mod_file.read_bytes()
    digest = sha256(data).hexdigest()
    check(digest == (reports / "verified-package.sha256").read_text("ascii").strip(),
          "The build differs from the verified game package")
    release = ROOT / "releases"
    release.mkdir(exist_ok=True)
    package = release / mod_file.name
    with TemporaryDirectory(dir=build, prefix="package-") as temp:
        stage = Path(temp) / package.name
        stage.write_bytes(data)
        if package.exists() and package.read_bytes() != data:
            previous_name, previous_version, _, _ = read_package(package)
            check(previous_name == name and tuple(map(int, previous_version.split("."))) < tuple(map(int, version.split("."))),
                  "The release must advance the existing version")
            previous_bytes = package.read_bytes()
            history = ROOT / "archive" / "packages"
            history.mkdir(parents=True, exist_ok=True)
            backup = history / f"{name}-v{previous_version}.zip"
            if not backup.exists():
                staged_backup = Path(temp) / backup.name
                with ZipFile(staged_backup, "w", compression=ZIP_DEFLATED) as zipped:
                    zipped.writestr(package.name, previous_bytes)
                staged_backup.rename(backup)
            with ZipFile(backup) as zipped:
                check(zipped.read(package.name) == previous_bytes, "Historical package differs from the previous release")
            check(package.read_bytes() == previous_bytes, "The installed release changed during publishing")
        replace(stage, package)
    print(f"{name} v{version} | tModLoader {loader} | {len(packed)} packed entries")
    print(f"SHA-256 {digest}")
    print(package)


if __name__ == "__main__":
    parser = ArgumentParser(description="Publish a verified DrunkenTwinForms package.")
    parser.add_argument("--sandbox-directory", type=Path, default=BUILD,
                        help="Build-Mod.ps1 sandbox containing Mods and reports")
    publish(parser.parse_args().sandbox_directory)
