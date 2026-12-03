from proleak import _restart


def test_restart_waits_for_the_game_then_starts_it_from_its_folder():
    calls = []
    game = "C:/Steam/steamapps/common/Legion TD 2/Legion TD 2.exe"
    code = _restart.main(["4242", game, "-popupwindow"], wait=lambda pid: calls.append(("wait", pid)),
                         start=lambda args, cwd: calls.append(("start", args, cwd)))
    assert code == 0
    assert calls == [("wait", 4242), ("start", [game, "-popupwindow"], "C:/Steam/steamapps/common/Legion TD 2")]


def test_restart_without_a_process_and_a_game_starts_nothing():
    calls = []
    for argv in ([], ["4242"], ["game.exe", "4242"]):
        assert _restart.main(argv, wait=calls.append, start=lambda args, cwd: calls.append(args)) == 2
    assert calls == []
