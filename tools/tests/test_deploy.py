import json
import os
import pathlib
import re
import shutil
import subprocess

ROOT = pathlib.Path(__file__).parents[2]


def libraries(script):
    """The libraryfolders.vdf paths a script's game lookup reads, in order."""
    block = re.search(r"for vdf in (.*?); do", (ROOT / script).read_text(), re.S).group(1)
    return re.findall(r'"([^"]+)"', block)


def test_the_game_is_found_in_steams_libraries_as_install_sh_finds_it():
    assert libraries("tools/find-game.sh") == libraries("install.sh")
    assert len(libraries("install.sh")) == 3


def checkout(tmp_path, tags):
    """A checkout holding tools/deploy.sh, tagged as given."""
    repo = tmp_path / "repo"
    (repo / "tools").mkdir(parents=True)
    for tool in ("deploy.sh", "find-game.sh"):
        shutil.copy(ROOT / "tools" / tool, repo / "tools" / tool)
    git = ["git", "-C", str(repo), "-c", "user.name=t", "-c", "user.email=t@t", "-c", "commit.gpgsign=false"]
    subprocess.run(git[:3] + ["init", "-q"], check=True)
    subprocess.run(git + ["commit", "-q", "--allow-empty", "-m", "start"], check=True)
    for tag in tags:
        subprocess.run(git + ["tag", tag], check=True)
    return repo


def game(folder, managed=True):
    folder.mkdir(parents=True)
    (folder / "Legion TD 2.exe").write_text("")
    if managed:
        (folder / "Legion TD 2_Data" / "Managed").mkdir(parents=True)
        (folder / "Legion TD 2_Data" / "Managed" / "Assembly-CSharp.dll").write_text("")
    return folder


def deploy(repo, home, *args):
    env = dict(os.environ, HOME=str(home))
    return subprocess.run(["bash", str(repo / "tools" / "deploy.sh"), "--print", *args], env=env,
                          capture_output=True, text=True)


def test_print_finds_the_game_in_steams_libraries_and_versions_past_the_newest_tag(tmp_path):
    repo = checkout(tmp_path, ["v0.1.0", "v0.2.9", "v0.2.10"])
    library = tmp_path / "library"
    found = game(library / "steamapps" / "common" / "Legion TD 2")
    home = tmp_path / "home"
    vdf = home / ".local" / "share" / "Steam" / "steamapps" / "libraryfolders.vdf"
    vdf.parent.mkdir(parents=True)
    vdf.write_text('"libraryfolders"\n{\n\t"0"\n\t{\n\t\t"path"\t\t"%s"\n\t}\n}\n' % library)
    run = deploy(repo, home)
    assert run.returncode == 0, run.stderr
    assert run.stdout == f"game: {found}\nassemblies: {found}/Legion TD 2_Data/Managed\nversion: 0.2.11-dev\n"
    # A folder given wins over the libraries. Without tags the version starts from 0.0.0.
    other = game(tmp_path / "elsewhere")
    run = deploy(checkout(tmp_path / "untagged", []), home, str(other))
    assert run.returncode == 0, run.stderr
    assert run.stdout.splitlines()[::2] == [f"game: {other}", "version: 0.0.1-dev"]


def test_a_copy_without_git_takes_its_version_from_the_tags_it_is_given(tmp_path):
    tagged = checkout(tmp_path / "tagged", ["v0.3.3", "v0.3.4"])
    copy = tmp_path / "copy"
    shutil.copytree(tagged, copy, ignore=shutil.ignore_patterns(".git"))
    home = tmp_path / "home"
    home.mkdir()
    folder = str(game(tmp_path / "g"))
    run = deploy(copy, home, folder)
    assert run.returncode == 0, run.stderr
    assert "version: 0.0.1-dev" in run.stdout.splitlines()
    run = deploy(copy, home, "--tags", str(tagged), folder)
    assert run.returncode == 0, run.stderr
    assert "version: 0.3.5-dev" in run.stdout.splitlines()


def test_the_plugins_proleak_floor_raises_the_version_past_the_tags(tmp_path):
    repo = checkout(tmp_path, ["v0.7.1"])
    home = tmp_path / "home"
    home.mkdir()
    folder = str(game(tmp_path / "g"))

    def version(*manifests):
        dirs = [str(plugin(tmp_path / f"p{len(list(tmp_path.glob('p*')))}", m)) for m in manifests]
        run = deploy(repo, home, "--plugins", json.dumps(dirs), folder)
        assert run.returncode == 0, run.stderr
        return run.stdout.splitlines()[2]

    assert version() == "version: 0.7.2-dev"
    assert version('id: me.old\nproleak: ">=0.3"\n') == "version: 0.7.2-dev"
    assert version('id: me.new\nproleak: ">=0.8.0"\n', 'id: me.old\nproleak: ">=0.6.0, <0.9"\n') == "version: 0.8.0-dev"
    assert version("id: me.past\nproleak: '>0.8.0'  # past it\n") == "version: 0.8.1-dev"
    assert version("id: me.exact\nproleak: ==0.9.2\n") == "version: 0.9.2-dev"
    assert version("id: me.none\n") == "version: 0.7.2-dev"
    # A plugin already in the game stays there, so its floor counts too.
    installed = pathlib.Path(folder) / "ProLeak" / "plugins" / "me.kept"
    installed.mkdir(parents=True)
    (installed / "plugin.yml").write_text('id: me.kept\nproleak: ">=0.9.0"\n')
    assert version() == "version: 0.9.0-dev"


def test_tags_from_a_folder_that_has_none_are_refused(tmp_path):
    copy = checkout(tmp_path / "copy", ["v0.3.4"])
    home = tmp_path / "home"
    home.mkdir()
    folder = str(game(tmp_path / "g"))
    for where in (tmp_path / "no-git", checkout(tmp_path / "untagged", [])):
        where.mkdir(exist_ok=True)
        run = deploy(copy, home, "--tags", str(where), folder)
        assert run.returncode != 0
        assert f"no v* tag in {where}" in run.stderr
        assert "version:" not in run.stdout


def test_a_game_it_cannot_find_or_cannot_build_against_is_refused(tmp_path):
    repo = checkout(tmp_path, ["v0.1.0"])
    home = tmp_path / "home"
    home.mkdir()
    run = deploy(repo, home)
    assert run.returncode == 1 and "is in none of Steam's libraries" in run.stderr
    empty = tmp_path / "empty"
    empty.mkdir()
    run = deploy(repo, home, str(empty))
    assert run.returncode == 1 and "holds no Legion TD 2.exe" in run.stderr
    run = deploy(repo, home, str(game(tmp_path / "bare", managed=False)))
    assert run.returncode == 1 and "holds no Assembly-CSharp.dll" in run.stderr


def test_deploy_only_reads_git():
    runs = re.findall(r"\bgit -C \S+ (\S+ \S+)", (ROOT / "tools" / "deploy.sh").read_text())
    assert runs == ["tag --list", "ls-files -z"]


def test_print_leaves_the_tags_as_they_were(tmp_path):
    repo = checkout(tmp_path, ["v0.1.0"])
    home = tmp_path / "home"
    home.mkdir()
    assert deploy(repo, home, str(game(tmp_path / "g"))).returncode == 0
    tags = subprocess.run(["git", "-C", str(repo), "tag", "--list"], capture_output=True, text=True, check=True)
    assert tags.stdout == "v0.1.0\n"


def plugin(folder, manifest):
    folder.mkdir(parents=True)
    if manifest is not None:
        (folder / "plugin.yml").write_text(manifest)
    return folder


def test_plugins_and_settings_install_with_it_from_relative_or_absolute_paths(tmp_path):
    repo = checkout(tmp_path, [])
    home = tmp_path / "home"
    home.mkdir()
    where = game(tmp_path / "g")
    one = plugin(tmp_path / "work" / "one", "id: me.one\nname: One\n")
    two = plugin(tmp_path / "two", 'id: "me.two-b"  # quoted\n')
    settings = tmp_path / "settings"
    settings.mkdir()
    (settings / "proleak.yml").write_text("dev: true\n")
    (settings / "me.one.yml").write_text("size: 2\n")
    (settings / ".hidden").write_text("")
    env = dict(os.environ, HOME=str(home))
    run = subprocess.run(["bash", str(repo / "tools" / "deploy.sh"), "--print", "--plugins", f'["work/one", "{two}"]',
                          "--config", "settings", str(where)], env=env, cwd=tmp_path, capture_output=True, text=True)
    assert run.returncode == 0, run.stderr
    assert run.stdout.splitlines()[3:] == [f"plugin: me.one from {one}", f"plugin: me.two-b from {two}",
                                           f"config: me.one.yml from {settings}/me.one.yml",
                                           f"config: proleak.yml from {settings}/proleak.yml"]
    # One path needs no list; one settings file goes alone.
    run = subprocess.run(["bash", str(repo / "tools" / "deploy.sh"), "--print", "--plugins", "work/one",
                          "--config", "settings/proleak.yml", str(where)], env=env, cwd=tmp_path, capture_output=True, text=True)
    assert run.stdout.splitlines()[3:] == [f"plugin: me.one from {one}", f"config: proleak.yml from {settings}/proleak.yml"]


def test_a_plugin_or_settings_it_cannot_install_stops_it_before_the_build(tmp_path):
    repo = checkout(tmp_path, [])
    home = tmp_path / "home"
    home.mkdir()
    where = str(game(tmp_path / "g"))
    plugin(tmp_path / "bare", None)
    plugin(tmp_path / "bad", "id: Not_An.Id\n")
    plugin(tmp_path / "a", "id: me.same\n")
    plugin(tmp_path / "b", "id: me.same\n")
    for args, said in [(["--plugins", '["nowhere"]'], "no plugin folder at nowhere"),
                       (["--plugins", '["bare"]'], "holds no plugin.yml"),
                       (["--plugins", '["bad"]'], "has no valid id"),
                       (["--plugins", '["a", "b"]'], "two plugin folders have the id me.same"),
                       (["--plugins", '["a",'], "is no JSON list of paths"),
                       (["--config", "nothing.yml"], "no settings file or folder at nothing.yml")]:
        run = subprocess.run(["bash", str(repo / "tools" / "deploy.sh"), "--print", *args, where],
                             env=dict(os.environ, HOME=str(home)), cwd=tmp_path, capture_output=True, text=True)
        assert run.returncode != 0 and said in run.stderr, (args, run.stderr)
        assert "version:" not in run.stdout


def test_a_plugin_git_tracks_installs_its_tracked_files_and_another_its_visible_ones(tmp_path):
    repo = checkout(tmp_path, [])
    home = tmp_path / "home"
    home.mkdir()
    tracked = plugin(tmp_path / "tracked", "id: me.tracked\n")
    (tracked / "main.py").write_text("")
    (tracked / "notes.txt").write_text("")
    git = ["git", "-C", str(tracked), "-c", "user.name=t", "-c", "user.email=t@t", "-c", "commit.gpgsign=false"]
    subprocess.run(git[:3] + ["init", "-q"], check=True)
    subprocess.run(git + ["add", "plugin.yml", "main.py"], check=True)
    loose = plugin(tmp_path / "loose", "id: me.loose\n")
    run = deploy(repo, home, "--plugins", f'["{tracked}", "{loose}"]', str(game(tmp_path / "g")))
    assert run.returncode == 0, run.stderr
    assert run.stdout.splitlines()[3:] == [f"plugin: me.tracked from {tracked} (the files git tracks)",
                                           f"plugin: me.loose from {loose}"]


def test_the_rules_for_a_tracked_plugin_copy_each_tracked_file_and_the_folders_above_it(tmp_path):
    folder = plugin(tmp_path / "p", "id: me.p\n")
    (folder / "art").mkdir()
    (folder / "art" / "a[1].png").write_text("")
    (folder / "local.txt").write_text("")
    subprocess.run(["git", "-C", str(folder), "init", "-q"], check=True)
    subprocess.run(["git", "-C", str(folder), "add", "plugin.yml", "art/a[1].png"], check=True)
    script = (ROOT / "tools" / "deploy.sh").read_text()
    body = script[script.index("tracked_rules() {"):script.index("\n}\n", script.index("tracked_rules() {")) + 3]
    out = subprocess.run(["bash", "-c", body + f'\ntracked_rules "{folder}"'], capture_output=True, text=True, check=True)
    assert out.stdout.splitlines() == ["+ /art/", "+ /art/a\\[1\\].png", "+ /plugin.yml"]


def test_a_tracked_plugins_bundle_folder_deploys_as_its_built_bundle(tmp_path):
    folder = plugin(tmp_path / "p", "id: me.p\n")
    (folder / "bundle" / "Lanes").mkdir(parents=True)
    (folder / "bundle" / "Lanes" / "Water.shader").write_text("Shader {}")
    subprocess.run(["git", "-C", str(folder), "init", "-q"], check=True)
    subprocess.run(["git", "-C", str(folder), "add", "plugin.yml", "bundle/Lanes/Water.shader"], check=True)
    script = (ROOT / "tools" / "deploy.sh").read_text()
    body = script[script.index("tracked_rules() {"):script.index("\n}\n", script.index("tracked_rules() {")) + 3]

    def rules():
        return subprocess.run(["bash", "-c", body + f'\ntracked_rules "{folder}"'], capture_output=True, text=True, check=True)

    unbuilt = rules()
    assert unbuilt.stdout.splitlines() == ["+ /plugin.yml"]
    assert "tools/build-bundle.sh" in unbuilt.stderr
    (folder / "plugin.bundle").write_text("UnityFS")
    built = rules()
    assert built.stdout.splitlines() == ["+ /plugin.bundle", "+ /plugin.yml"]
    assert built.stderr == ""
    # A source changed since the build: the old bundle still goes in, and deploy says so.
    later = (folder / "plugin.bundle").stat().st_mtime + 10
    os.utime(folder / "bundle" / "Lanes" / "Water.shader", (later, later))
    stale = rules()
    assert stale.stdout.splitlines() == ["+ /plugin.bundle", "+ /plugin.yml"]
    assert "older than bundle/Lanes/Water.shader" in stale.stderr and "tools/build-bundle.sh" in stale.stderr
