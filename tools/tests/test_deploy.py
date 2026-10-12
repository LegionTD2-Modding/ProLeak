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


def test_deploy_reads_steams_libraries_as_install_sh_does():
    assert libraries("tools/deploy.sh") == libraries("install.sh")
    assert len(libraries("install.sh")) == 3


def checkout(tmp_path, tags):
    """A checkout holding tools/deploy.sh, tagged as given."""
    repo = tmp_path / "repo"
    (repo / "tools").mkdir(parents=True)
    shutil.copy(ROOT / "tools" / "deploy.sh", repo / "tools" / "deploy.sh")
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
    # A folder given wins over the libraries; without tags the version starts from 0.0.0.
    other = game(tmp_path / "elsewhere")
    run = deploy(checkout(tmp_path / "untagged", []), home, str(other))
    assert run.returncode == 0, run.stderr
    assert run.stdout.splitlines()[::2] == [f"game: {other}", "version: 0.0.1-dev"]


def test_a_game_it_cannot_find_or_cannot_build_against_is_refused(tmp_path):
    repo = checkout(tmp_path, ["v0.1.0"])
    home = tmp_path / "home"
    home.mkdir()
    run = deploy(repo, home)
    assert run.returncode == 1 and "in none of Steam's libraries" in run.stderr
    empty = tmp_path / "empty"
    empty.mkdir()
    run = deploy(repo, home, str(empty))
    assert run.returncode == 1 and "holds no Legion TD 2.exe" in run.stderr
    run = deploy(repo, home, str(game(tmp_path / "bare", managed=False)))
    assert run.returncode == 1 and "holds no Assembly-CSharp.dll" in run.stderr
