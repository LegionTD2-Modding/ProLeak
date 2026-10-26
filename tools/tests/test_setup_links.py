import json
import pathlib
import sys

sys.path.insert(0, str(pathlib.Path(__file__).parents[1]))
import mkdocs_hooks as hooks  # noqa: E402

DOWNLOAD = "https://github.com/LegionTD2-Modding/ProLeak/releases/download/v1.2.0/"
LATEST = "https://github.com/LegionTD2-Modding/ProLeak/releases/latest/download/"
HOME = '[:material-download:{ .pl-os-any }:fontawesome-brands-windows:{ .pl-os-windows }:fontawesome-brands-linux:{ .pl-os-linux } <span data-pl-setup-label>Download ProLeak</span>](install.md){ .md-button .md-button--primary data-pl-setup="auto" }'
WINDOWS = '[ProLeakSetup.exe](https://github.com/LegionTD2-Modding/ProLeak/releases/latest){ data-pl-setup="windows" }'
LINUX = '[ProLeakSetup-x86_64.AppImage](https://github.com/LegionTD2-Modding/ProLeak/releases/latest){ data-pl-setup="linux" }'


def release(*names, url=None):
    return json.dumps({"tag_name": "v1.2.0", "assets": [{"name": n, "browser_download_url": url or DOWNLOAD + n} for n in names]})


def test_each_system_gets_its_file_of_the_release():
    found = hooks.setup_files(release("ProLeakSetup.exe", "ProLeakSetup-x86_64.AppImage", "notes.txt"))
    assert found == {"windows": ("ProLeakSetup.exe", LATEST + "ProLeakSetup.exe"),
                     "linux": ("ProLeakSetup-x86_64.AppImage", LATEST + "ProLeakSetup-x86_64.AppImage")}


def test_only_the_setup_files_own_names_count():
    assert hooks.setup_files(release("ProLeakSetup-1.2.0.exe", "ProLeakSetup-1.2.0-x86_64.AppImage", "ProLeakSetup.exe.sig")) == {}


def test_a_site_built_from_a_commit_names_the_latest_release():
    assert hooks.site_version("3f9a0c1", release("ProLeakSetup.exe")) == "1.2.0"
    assert hooks.site_version("main", release("ProLeakSetup.exe")) == "1.2.0"
    # Without a release, the tag the site is built at, if any.
    assert hooks.site_version("v1.3.0", "") == "1.3.0"
    assert hooks.site_version("main", "") is None
    assert hooks.site_version("main", "not json") is None


def test_a_file_served_from_elsewhere_or_no_release_gives_nothing():
    assert hooks.setup_files(release("ProLeakSetup.exe", url="https://example.com/ProLeakSetup.exe")) == {}
    assert hooks.setup_files(release("ProLeakSetup.exe", url=DOWNLOAD + 'a" onclick="x')) == {}
    assert hooks.setup_files(json.dumps({"message": "Not Found"})) == {}
    assert hooks.setup_files("") == {}
    assert hooks.setup_files("[]") == {}


def test_a_release_tag_names_the_version_and_a_branch_none():
    assert hooks.release_version("v1.2.0") == "1.2.0"
    assert hooks.release_version("v1.2.0-rc.1") == "1.2.0-rc.1"
    assert hooks.release_version("main") is None
    assert hooks.release_version("") is None


def test_a_release_build_names_and_links_each_file_and_gives_the_button_the_version():
    files = hooks.setup_files(release("ProLeakSetup.exe", "ProLeakSetup-x86_64.AppImage"))
    out = hooks.setup_links("\n".join([HOME, WINDOWS + "\n    and run it.", LINUX]), files, "1.2.0")
    home, windows, _, linux = out.split("\n")
    assert ">Download ProLeak 1.2.0<" in home and "(install.md)" in home
    assert f'data-pl-version="1.2.0"' in home
    assert f'data-pl-windows="{LATEST}ProLeakSetup.exe"' in home
    assert f'data-pl-linux="{LATEST}ProLeakSetup-x86_64.AppImage"' in home
    assert windows == f'[ProLeakSetup.exe]({LATEST}ProLeakSetup.exe){{ data-pl-setup="windows" }}'
    assert linux == f'[ProLeakSetup-x86_64.AppImage]({LATEST}ProLeakSetup-x86_64.AppImage){{ data-pl-setup="linux" }}'


def test_without_a_release_or_a_tag_the_links_stay_as_written():
    text = "\n".join([HOME, WINDOWS, LINUX])
    assert hooks.setup_links(text, {}, None) == text
    tagged = hooks.setup_links(text, {}, "1.2.0")
    assert WINDOWS in tagged and LINUX in tagged and ">Download ProLeak 1.2.0<" in tagged


def test_the_pages_mark_the_links_a_release_fills():
    root = pathlib.Path(__file__).parents[2]
    assert HOME in (root / "docs" / "README.md").read_text()
    install = (root / "docs" / "install.md").read_text()
    assert WINDOWS in install and LINUX in install
