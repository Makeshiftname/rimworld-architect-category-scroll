"""Static white-box checks for Architect Category Scroll.

RimWorld runtime objects cannot be instantiated outside the game, so these
checks validate metadata, build configuration, patch targets and invariants,
the committed release assembly, and scope guards. Layout arithmetic is covered
by Tests/LayoutTests; in-game acceptance is listed in docs/design-brief.md.
"""

import re
import sys
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

MOD_ROOT = Path(__file__).resolve().parents[2]
# In the forge monorepo the mod sits at mods/owned/<id>; in the standalone repo
# the same directory is the repository root and has fewer parents.
REPO_ROOT = MOD_ROOT.parents[2] if len(MOD_ROOT.parents) > 2 else None
SHARED_CHECKER = REPO_ROOT / "shared" / "tests" if REPO_ROOT is not None else Path("__missing__")
if SHARED_CHECKER.is_dir():
    sys.path.insert(0, str(SHARED_CHECKER))
    from check_mod import check_mod  # noqa: E402
else:
    def check_mod(mod_root: Path) -> list[str]:
        """Minimal standalone metadata check when the mod repo is checked out alone."""
        errors: list[str] = []
        about = mod_root / "About" / "About.xml"
        if not about.is_file():
            return [f"{about}: missing"]
        root = ET.parse(about).getroot()
        if root.tag != "ModMetaData":
            errors.append(f"{about}: root must be ModMetaData")
        if not (root.findtext("packageId") or "").strip().startswith("Makeshiftname."):
            errors.append(f"{about}: invalid packageId")
        if (root.findtext("author") or "").strip() != "Makeshiftname":
            errors.append(f"{about}: author should be Makeshiftname")
        for node in root.findall("./supportedVersions/li"):
            version = (node.text or "").strip()
            if version and not (mod_root / version).is_dir():
                errors.append(f"{mod_root}: supported version {version} has no directory")
        for xml in mod_root.rglob("*.xml"):
            if xml.is_file():
                ET.parse(xml)
        return errors

SOURCE = MOD_ROOT / "1.7" / "Source"
PATCHES = SOURCE / "ArchitectCategoryScrollPatches.cs"
ASSEMBLY = MOD_ROOT / "1.7" / "Assemblies" / "ArchitectCategoryScroll.dll"


class StaticChecks(unittest.TestCase):
    def test_mod_metadata(self) -> None:
        self.assertEqual([], check_mod(MOD_ROOT))


class ModSpecificChecks(unittest.TestCase):
    def test_supported_versions_is_17_only(self) -> None:
        root = ET.parse(MOD_ROOT / "About" / "About.xml").getroot()
        versions = [li.text.strip() for li in root.findall("./supportedVersions/li")]
        self.assertEqual(["1.7"], versions)
        self.assertEqual("0.1.0", (root.findtext("modVersion") or "").strip())
        version_dirs = sorted(
            path.name
            for path in MOD_ROOT.iterdir()
            if path.is_dir() and re.fullmatch(r"\d+\.\d+", path.name)
        )
        self.assertEqual(["1.7"], version_dirs)

    def test_dependency_and_optional_compatibility(self) -> None:
        root = ET.parse(MOD_ROOT / "About" / "About.xml").getroot()
        deps = [li.findtext("packageId", "").strip() for li in root.findall("./modDependencies/li")]
        load_after = [li.text.strip() for li in root.findall("./loadAfter/li")]
        self.assertEqual(["brrainz.harmony"], deps)
        self.assertIn("ludeon.rimworld", load_after)
        self.assertIn("brrainz.harmony", load_after)
        self.assertIn("Mlie.TabSorting", load_after)
        self.assertNotIn("Mlie.TabSorting", deps)
        self.assertIn("Tab-sorting", root.findtext("description", ""))

    def test_csproj_configuration(self) -> None:
        text = (SOURCE / "ArchitectCategoryScroll.csproj").read_text(encoding="utf-8-sig")
        self.assertIn("<TargetFramework>net10.0</TargetFramework>", text)
        self.assertIn("<AppendTargetFrameworkToOutputPath>false</AppendTargetFrameworkToOutputPath>", text)
        self.assertIn("<GenerateDependencyFile>false</GenerateDependencyFile>", text)
        self.assertIn("<DebugType>none</DebugType>", text)
        self.assertIn("<OutputPath>..\\Assemblies\\</OutputPath>", text)
        for dll in ("Assembly-CSharp", "UnityStubs", "Waylith"):
            block = re.search(r'<Reference Include="%s">.*?</Reference>' % dll, text, re.S)
            self.assertIsNotNone(block, dll)
            self.assertIn("<Private>false</Private>", block.group(0), dll)
        harmony = re.search(r'<PackageReference Include="Lib\.Harmony"[^>]*/>', text)
        self.assertIsNotNone(harmony)
        self.assertIn('ExcludeAssets="runtime"', harmony.group(0))
        self.assertRegex(harmony.group(0), r'Version="3\.')

    def test_patch_targets_and_invariants(self) -> None:
        source = PATCHES.read_text(encoding="utf-8-sig")
        for member in (
            "MainTabWindow_Architect",
            "desPanelsCached",
            "quickSearchWidget",
            "selectedDesPanel",
            "DoWindowContents",
            "WinHeight",
            "PreOpen",
            "CacheSearchState",
            "SetInitialSizeAndPosition",
        ):
            self.assertIn(member, source, member)
        self.assertIn("[HarmonyPriority(Priority.Last)]", source)
        self.assertIn("ReferenceEquals(ArchitectPatchCache.DesPanels(__instance), __state.Slice)", source)
        self.assertIn("[HarmonyFinalizer]", source)
        self.assertIn("GUI.VerticalScrollbar", source)
        self.assertIn("EventType.ScrollWheel", source)
        self.assertIn("inRect.width = ArchitectScrollLayout.ContentWidth(windowWidth)", source)

    def test_scope_guard_icon_grid_untouched(self) -> None:
        source = PATCHES.read_text(encoding="utf-8-sig")
        self.assertNotIn("GizmoGridDrawer", source)
        self.assertNotIn("DesignationTabOnGUI", source)
        self.assertNotIn("InfoRect", source)

    def test_bootstrap_uses_harmony_3_assembly_patchall(self) -> None:
        bootstrap = (SOURCE / "ArchitectCategoryScrollMod.cs").read_text(encoding="utf-8-sig")
        self.assertRegex(bootstrap, r"PatchAll\(typeof\(\w+\)\.Assembly\)")
        self.assertIn("Makeshiftname.ArchitectCategoryScroll", bootstrap)
        self.assertIn("Log.Error", bootstrap)

    def test_release_dll_committed_without_pdb(self) -> None:
        self.assertTrue(ASSEMBLY.is_file(), "release DLL must exist")
        self.assertGreater(ASSEMBLY.stat().st_size, 10_000)
        self.assertIn(b"ArchitectCategoryScroll", ASSEMBLY.read_bytes())
        self.assertFalse(ASSEMBLY.with_suffix(".pdb").exists())

    def test_layout_tests_exist(self) -> None:
        self.assertTrue((MOD_ROOT / "Tests" / "LayoutTests" / "Program.cs").is_file())
        self.assertTrue((MOD_ROOT / "Tests" / "LayoutTests" / "ArchitectScrollLayoutTests.csproj").is_file())

    def test_changelog_and_release_files(self) -> None:
        changelog = (MOD_ROOT / "CHANGELOG.md").read_text(encoding="utf-8-sig")
        self.assertIn("## [0.1.0] - 2026-12-28", changelog)
        self.assertIn("ArchitectCategoryScroll.dll", (MOD_ROOT / "README.md").read_text(encoding="utf-8-sig"))
        self.assertTrue((MOD_ROOT / "LICENSE").is_file())
        self.assertTrue((MOD_ROOT / ".gitignore").is_file())

    def test_no_hardcoded_paths_in_sources(self) -> None:
        for path in SOURCE.glob("*.cs"):
            text = path.read_text(encoding="utf-8-sig")
            self.assertNotRegex(text, r"(?i)[a-z]:\\", path.name)


if __name__ == "__main__":
    unittest.main()
