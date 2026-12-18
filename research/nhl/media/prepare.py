"""Verify the licensed HockeyOffice photo index offline. Fetch only byte-pinned items."""
import argparse
import csv
import hashlib
import io
import re
from collections import Counter
from datetime import date
from pathlib import Path
from urllib.request import urlopen


HERE = Path(__file__).resolve().parent
MIRROR = "retrohacker/wikiscroll"
REV = "b7f51b73dcd70e06807d8d385b13569f70ec35a2"
BASE = f"https://github.com/{MIRROR}/blob/{REV}/output/images/"
SIZE = (224, 300)


def read(path):
    with path.open(encoding="utf-8-sig", newline="") as src:
        return list(csv.DictReader(src))


def require(ok, label):
    if not ok:
        raise ValueError(f"Media check failed: {label}")


def digest(blob):
    return hashlib.sha256(blob).hexdigest()


def validate_source(blob, row):
    key = row["asset_id"]
    git_object = b"blob %d\0" % len(blob) + blob
    require(hashlib.sha1(git_object).hexdigest() == row["mirror_blob_sha1"], key + " git object")
    require(digest(blob) == row["source_sha256"], key + " source")


def rebuild(row, fetch):
    from PIL import Image, ImageOps

    key = row["asset_id"]
    name = row["mirror_url"].removeprefix(BASE)
    require(row["mirror_url"].startswith(BASE) and re.fullmatch(r"[a-zA-Z0-9._-]+\.webp", name), key)
    cache = HERE / "cache" / Path(row["file_path"]).name
    if not cache.is_file() and fetch:
        url = f"https://raw.githubusercontent.com/{MIRROR}/{REV}/output/images/{name}"
        with urlopen(url, timeout=30) as f:
            blob = f.read(2_000_000)
        validate_source(blob, row)
        cache.parent.mkdir(exist_ok=True)
        cache.write_bytes(blob)
    blob = cache.read_bytes()
    validate_source(blob, row)
    with Image.open(io.BytesIO(blob), formats=["WEBP"]) as img:
        require(f"{img.width}x{img.height}" == row["source_size"], key + " source resolution")
        tile = ImageOps.contain(img.convert("RGBA"), SIZE, Image.Resampling.LANCZOS)
        canvas = Image.new("RGBA", SIZE)
        canvas.paste(tile, ((SIZE[0] - tile.width) // 2, (SIZE[1] - tile.height) // 2))
        out = io.BytesIO()
        canvas.save(out, format="WEBP", lossless=True, method=6)
        return out.getvalue()


def verify_file(data, row):
    # All published files are VP8L. Check dimensions even without Pillow.
    key = row["asset_id"]
    require(digest(data) == row["sha256"], key + " output SHA-256")
    require(data[:4] == b"RIFF" and data[8:16] == b"WEBPVP8L" and data[20] == 47, key + " WebP")
    bits = int.from_bytes(data[21:25], "little")
    require((1 + (bits & 16383), 1 + ((bits >> 14) & 16383)) == SIZE, key + " output dimensions")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--verify", action="store_true", help="offline verification (default)")
    mode.add_argument("--rebuild", action="store_true", help="rebuild reviewed WebPs from cache")
    mode.add_argument("--fetch", action="store_true", help="fetch missing, pinned cache entries and rebuild")
    args = parser.parse_args()
    rows = read(HERE / "registry.csv")
    staff = {r["staff_id"]: r for r in read(HERE.parent / "staff/staff.csv") if r["role"] in ("head_coach", "general_manager")}
    clubs = {r["club"]: r["org_id"] for r in read(HERE.parent / "clubs/clubs.csv")}
    require(len({r["asset_id"] for r in rows}) == len(rows), "duplicate asset")
    for kind in ("arena", "club_mark", "head_coach"):
        require({r["club"] for r in rows if r["kind"] == kind} == set(clubs), kind + " coverage")
    expected = set()
    for r in rows:
        key, status = r["asset_id"], r["asset_status"]
        require(r["source_url"].startswith("https://"), key + " URL")
        if r["kind"] in ("head_coach", "general_manager"):
            s = staff[r["staff_id"]]
            require((s["role"], s["club"]) == (r["kind"], r["club"]), key + " staff")
        elif r["kind"] == "player":
            require(re.fullmatch(r"\d{7}", r["nhl_id"]), key + " NHL ID")
        else:
            require(r["kind"] in ("arena", "club_mark"), key)
        if r["club"]:
            require(clubs[r["club"]] == r["org_id"], key + " org")
        if r["event_date"]:
            require(date.fromisoformat(r["event_date"]) <= date(2026, 8, 1), key + " event")
        if r["published_at"]:
            require(date.fromisoformat(r["published_at"]) <= date.fromisoformat(r["retrieved_at"]), key + " dates")
        require(status in ("reference_only", "candidate_only", "licensed_webp"), key + " status")
        if status != "reference_only":
            require(r["author"] and r["event_date"] and r["license"].startswith("CC BY")
                    and r["license_url"].startswith("https://creativecommons.org/licenses/")
                    and r["source_url"].startswith("https://commons.wikimedia.org/wiki/File")
                    and re.fullmatch(r"\d+x\d+", r["original_size"]), key + " attribution")
        if status != "licensed_webp":
            require(not any(r[c] for c in ("file_path", "sha256", "source_sha256", "mirror_blob_sha1", "mirror_url")), key)
            continue
        require(r["kind"] in ("player", "head_coach", "general_manager")
                and r["output_size"] == "224x300" and r["changes"] and r["credit"]
                and re.fullmatch(r"webp/[0-9a-z-]+\.webp", r["file_path"]), key)
        target = HERE / r["file_path"]
        require(target not in expected, key + " duplicate path")
        expected.add(target)
        if args.rebuild or args.fetch:
            output = rebuild(r, args.fetch)
            verify_file(output, r)
            target.parent.mkdir(exist_ok=True)
            target.write_bytes(output)
        verify_file(target.read_bytes(), r)
    require(expected == set((HERE / "webp").glob("*")), "untracked media")
    print(len(rows), "entries", dict(Counter(r["asset_status"] for r in rows)), "verified")


if __name__ == "__main__":
    main()
