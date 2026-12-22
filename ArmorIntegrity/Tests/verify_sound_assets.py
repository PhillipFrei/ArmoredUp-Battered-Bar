"""Check both packaged sound definitions, paths, and assets before release."""
from pathlib import Path
import hashlib
import sys
import xml.etree.ElementTree as ET

root = Path(sys.argv[1])
expected = {
    "AI_ArmorMeleeBlocked": ("ArmorIntegrity/Impact/MeleeBlocked", "20~20"),
    "AI_ArmorRangedBlocked": ("ArmorIntegrity/Impact/RangedBlocked", "25~25"),
}
# Verify the installed identity and complete version-specific structure too.
about = ET.parse(root / "About/About.xml").getroot()
assert about.findtext("packageId") == "phillipfrei.armorintegrity"
assert [li.text for li in about.findall("supportedVersions/li")] == ["1.6", "1.7"]
assert root.name == "ArmorIntegrity"
assert (root / "README_DE.md").is_file()
version_hashes = []
dll_hashes = []
for ver in ("1.6", "1.7"):
    folder = root / ver
    dll = (folder / "Assemblies/ArmorIntegrity.dll").read_bytes()
    assert dll[:2] == b"MZ" and len(dll) > 1024
    for symbol in (b"meleeArmorSoundVolume", b"rangedArmorSoundVolume", b"FinalVolume"):
        assert symbol in dll, (ver, symbol)
    dll_hashes.append(hashlib.sha256(dll).hexdigest())
    ET.parse(folder / "Defs/HediffDefs/ArmorIntegrity_Hediffs.xml")
    ET.parse(folder / "Patches/ArmorIntegrity_Stats.xml")
    defs = ET.parse(folder / "Defs/SoundDefs/ArmorIntegrity_Sounds.xml").getroot()
    assert defs.tag == "Defs" and len(defs) == len(expected)
    seen = set()
    hashes = {}
    for entry in defs:
        assert entry.tag == "SoundDef"
        name = entry.findtext("defName")
        assert name in expected and name not in seen
        seen.add(name)
        path, volume = expected[name]
        assert entry.findtext("context") == "MapOnly"
        assert entry.findtext("maxSimultaneous") == "2"
        sub = entry.find("subSounds/li")
        grain = sub.find("grains/li")
        assert grain.get("Class") == "AudioGrain_Clip"
        assert grain.findtext("clipPath") == path
        assert sub.findtext("volumeRange") == volume
        assert sub.findtext("pitchRange") == "0.96~1.04"
        assert sub.findtext("distRange") == "0~70"
        clip = (folder / "Sounds" / path).with_suffix(".ogg")
        data = clip.read_bytes()
        assert len(data) > 1024 and data.startswith(b"OggS"), clip
        hashes[name] = hashlib.sha256(data).hexdigest()
    assert seen == set(expected)
    version_hashes.append(hashes)
assert version_hashes[0] == version_hashes[1]
assert dll_hashes[0] != dll_hashes[1], "Different RimWorld versions require separate builds"
print("Mod identity, independent DLLs, settings symbols, HediffDefs and patches verified.")
print("Both RimWorld versions: sound XML, base volumes, clip paths and OGG files verified.")
