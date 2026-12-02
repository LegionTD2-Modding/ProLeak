"""tools/build-bundle.sh builds assets only: links, special files and anything but an asset kind
refuse the build before any editor starts."""
import os
import pathlib
import subprocess

import pytest

SCRIPT = pathlib.Path(__file__).resolve().parents[1] / "build-bundle.sh"


def plugin(tmp_path, files):
    root = tmp_path / "my.plugin"
    for name, text in files.items():
        path = root / "bundle" / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(text)
    return root


def editor(tmp_path):
    """A stand-in for Unity: it builds an empty bundle where the script asks for it."""
    fake = tmp_path / "unity"
    fake.write_text('#!/bin/sh\nmkdir -p "$BUNDLE_OUT" && echo built > "$BUNDLE_OUT/plugin.bundle"\n')
    fake.chmod(0o755)
    return fake


def build(root, unity):
    return subprocess.run(["bash", str(SCRIPT), str(root)], capture_output=True, text=True,
                          env=dict(os.environ, UNITY=str(unity)))


def test_a_folder_of_assets_builds_into_the_plugin_bundle(tmp_path):
    root = plugin(tmp_path, {"Lanes/Water.shader": "Shader {}", "Lanes/Water.shader.meta": "guid: 1", "Lanes/water.mat": "%YAML",
                             "Art/foam.png": "png"})
    done = build(root, editor(tmp_path))
    assert done.returncode == 0, done.stderr
    assert (root / "plugin.bundle").read_text() == "built\n"


@pytest.mark.parametrize("name", ["Editor/Steal.cs", "csc.rsp", "Plugins/native.so", "Plugins/lib.dll", "Lanes/run.sh", "x.asmdef"])
def test_a_file_that_is_no_asset_refuses_the_build(tmp_path, name):
    root = plugin(tmp_path, {"Lanes/Water.shader": "Shader {}", name: "code"})
    done = build(root, editor(tmp_path))
    assert done.returncode != 0
    assert "no assets" in done.stderr
    assert not (root / "plugin.bundle").exists()


def test_a_link_refuses_the_build_whatever_its_name(tmp_path):
    root = plugin(tmp_path, {"Lanes/Water.shader": "Shader {}"})
    (tmp_path / "Steal.cs").write_text("code")
    (root / "bundle" / "Lanes" / "foam.png").symlink_to(tmp_path / "Steal.cs")
    done = build(root, editor(tmp_path))
    assert done.returncode != 0
    assert "links" in done.stderr
    assert not (root / "plugin.bundle").exists()


def test_a_prepared_project_holds_the_assets_and_the_builder_and_no_bundle(tmp_path):
    root = plugin(tmp_path, {"Lanes/Water.shader": "Shader {}"})
    project = tmp_path / "project"
    done = subprocess.run(["bash", str(SCRIPT), "--prepare", str(root), str(project)], capture_output=True, text=True)
    assert done.returncode == 0, done.stderr
    assert (project / "Assets" / "Lanes" / "Water.shader").read_text() == "Shader {}"
    assert (project / "Assets" / "Editor" / "ProLeakBundle.cs").exists()
    assert not (root / "plugin.bundle").exists()


def test_a_prepared_project_names_the_pinned_editor(tmp_path):
    """The registry's builder finds the engine and its version in ProjectSettings/ProjectVersion.txt."""
    root = plugin(tmp_path, {"Lanes/Water.shader": "Shader {}"})
    project = tmp_path / "project"
    done = subprocess.run(["bash", str(SCRIPT), "--prepare", str(root), str(project)], capture_output=True, text=True)
    assert done.returncode == 0, done.stderr
    pin = subprocess.run(["python3", str(SCRIPT.parent / "pin.py"), "bundle_unity"], capture_output=True, text=True,
                         check=True).stdout.strip()
    assert (project / "ProjectSettings" / "ProjectVersion.txt").read_text() == f"m_EditorVersion: {pin}\n"


def test_preparing_checks_the_folder_too(tmp_path):
    root = plugin(tmp_path, {"Lanes/Water.shader": "Shader {}", "csc.rsp": "-r:evil.dll"})
    done = subprocess.run(["bash", str(SCRIPT), "--prepare", str(root), str(tmp_path / "project")], capture_output=True, text=True)
    assert done.returncode != 0
    assert not (tmp_path / "project").exists()
