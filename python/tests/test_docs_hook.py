import importlib.util
import pathlib

_path = pathlib.Path(__file__).resolve().parents[2] / "tools" / "mkdocs_hooks.py"
_spec = importlib.util.spec_from_file_location("mkdocs_hooks", _path)
hooks = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(hooks)

REPO = "LegionTD2-Modding/ProLeak"


def test_a_link_out_of_docs_points_at_github_at_the_ref():
    md = "See [the list](../src/ProLeak.Core/Net/cosmetics.yml)."
    assert hooks.rewrite(md, "permissions.md", REPO, "v0.2.0") == (
        "See [the list](https://github.com/LegionTD2-Modding/ProLeak/blob/v0.2.0/src/ProLeak.Core/Net/cosmetics.yml).")


def test_a_page_in_a_subfolder_resolves_from_its_folder_and_keeps_the_anchor():
    md = "[tool](../../tools/gen_api_pages.py#L3)"
    assert hooks.rewrite(md, "api/index.md", REPO, "main") == (
        "[tool](https://github.com/LegionTD2-Modding/ProLeak/blob/main/tools/gen_api_pages.py#L3)")


def test_an_image_out_of_docs_is_shown_from_the_raw_file_at_the_ref():
    md = "![ProLeak](../ui/proleak-logo.svg) and [the logo](../ui/proleak-logo.svg)"
    assert hooks.rewrite(md, "README.md", REPO, "v0.2.0") == (
        "![ProLeak](https://raw.githubusercontent.com/LegionTD2-Modding/ProLeak/v0.2.0/ui/proleak-logo.svg)"
        " and [the logo](https://github.com/LegionTD2-Modding/ProLeak/blob/v0.2.0/ui/proleak-logo.svg)")


def test_links_inside_docs_and_absolute_links_are_left_alone():
    md = "[a](world.md#units) [b](../world.md) [c](https://example.com/x) [d](#top)"
    assert hooks.rewrite(md, "api/world.md", REPO, "main") == md


def test_a_link_out_of_docs_to_a_missing_file_warns(caplog):
    hooks.rewrite("[gone](../tools/no_such_tool.py)", "permissions.md", REPO, "main")
    assert any("no_such_tool.py" in r.getMessage() and r.levelname == "WARNING" for r in caplog.records)


def test_a_link_out_of_docs_to_a_real_file_does_not_warn(caplog):
    hooks.rewrite("[list](../src/ProLeak.Core/Net/cosmetics.yml)", "permissions.md", REPO, "main")
    assert not [r for r in caplog.records if r.levelname == "WARNING"]
