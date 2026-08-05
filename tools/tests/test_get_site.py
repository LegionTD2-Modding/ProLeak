import pathlib
import subprocess

ROOT = pathlib.Path(__file__).parents[2]


def test_the_get_site_serves_this_checkouts_install_scripts_at_the_get_pins_domain(tmp_path):
    subprocess.run([str(ROOT / "tools" / "get-site.sh"), str(tmp_path)], check=True)
    assert sorted(p.name for p in tmp_path.iterdir()) == [".nojekyll", "CNAME", "index.html", "install.ps1", "install.sh"]
    assert (tmp_path / "install.sh").read_bytes() == (ROOT / "install.sh").read_bytes()
    assert (tmp_path / "install.ps1").read_bytes() == (ROOT / "install.ps1").read_bytes()
    assert (tmp_path / "CNAME").read_text() == "get.proleak.org\n"
    page = (tmp_path / "index.html").read_text()
    assert 'content="0; url=https://proleak.org/install/"' in page


def test_filled_again_it_changes_nothing(tmp_path):
    for _ in range(2):
        subprocess.run([str(ROOT / "tools" / "get-site.sh"), str(tmp_path)], check=True)
    assert len(list(tmp_path.iterdir())) == 5
