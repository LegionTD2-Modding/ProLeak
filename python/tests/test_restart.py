from proleak import _restart


def test_restart_waits_for_the_game_then_starts_it_from_its_folder():
    calls = []
    game = "C:/Steam/steamapps/common/Legion TD 2/Legion TD 2.exe"
    code = _restart.main(["4242", game, "-popupwindow"], wait=lambda pid: calls.append(("wait", pid)),
                         start=lambda args, cwd, env: calls.append(("start", args, cwd)), environ={})
    assert code == 0
    assert calls == [("wait", 4242), ("start", [game, "-popupwindow"], "C:/Steam/steamapps/common/Legion TD 2")]


def test_restart_starts_the_game_without_doorstop_variables():
    started = []
    environ = {"SYSTEMROOT": "C:\\Windows", "WINEDLLOVERRIDES": "winhttp=n,b", "DOORSTOP_INITIALIZED": "TRUE",
               "DOORSTOP_INVOKE_DLL_PATH": "C:\\game\\BepInEx\\core\\BepInEx.Preloader.dll", "doorstop_process_path": "x"}
    _restart.main(["4242", "C:/game/Legion TD 2.exe"], wait=lambda pid: None,
                  start=lambda args, cwd, env: started.append(env), environ=environ)
    assert started == [{"SYSTEMROOT": "C:\\Windows", "WINEDLLOVERRIDES": "winhttp=n,b"}]


def test_restart_without_a_process_and_a_game_starts_nothing():
    calls = []
    for argv in ([], ["4242"], ["game.exe", "4242"]):
        assert _restart.main(argv, wait=calls.append, start=lambda *args, **kwargs: calls.append(args)) == 2
    assert calls == []
