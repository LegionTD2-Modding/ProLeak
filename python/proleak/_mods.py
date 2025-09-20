"""The built-in Mods menu: every plugin, installed (its state, settings and logs) or offered by
the plugin registry, installing and uninstalling them, and updates for plugins and ProLeak
itself."""
import json

from . import _runtime, settings, ui
from .errors import mapped

def _plugins():
    return json.loads(str(_runtime.bridge().PluginsJson()))


def install():
    """Called once by the core, as owner `core`, after plugins load."""
    ui.main_menu.add("Mods", page="mods")
    ui.game_menu.add("Mods", page="mods")
    ui.page("mods", title="Mods")(_build)


def _build(p):
    plugins = _plugins()
    status = json.loads(str(_runtime.bridge().StatusJson()))
    rows = []
    if not plugins:
        rows.append(ui.text("No plugins installed. Put plugins in the ProLeak/plugins folder."))
    for pl in plugins:
        rows.append(_plugin_row(pl))
    about = [ui.text(f"ProLeak {status['version']}")]
    if status["game_built"] != status["game_running"]:
        about.append(ui.text(f"Built for game {status['game_built']}, running {status['game_running']}: "
                             "some events may be unavailable."))
    log = [ui.text(line) for line in json.loads(str(_runtime.bridge().LogTail("", 200)))]
    p.tabs(ui.tab("Mods", *rows), ui.tab("Log", *log), ui.tab("About", *about))


def _plugin_row(pl):
    pid = pl["id"]
    if "name" not in pl:
        return ui.entry(pid, f"{pl['state']}: {pl['reason']}")
    state = pl["state"]
    if pl.get("reason"):
        state += f" ({pl['reason']})"
    enabled = pl["state"] != "Disabled"
    wanted = _pending.get(pid)
    if wanted is not None and wanted == enabled:
        _pending.pop(pid)           # the change has landed
    elif wanted is not None:
        enabled = wanted
        state = "enabling..." if wanted else "disabling..."
    buttons = [
        ("Disable" if enabled else "Enable", lambda: _toggle(pid, not enabled)),
        ("Reload", lambda: _runtime.bridge().ReloadPlugin(pid)),
    ]
    if pl.get("settings"):
        buttons.append(("Settings", lambda: _open_settings(pl)))
    return ui.entry(f"{pl['name']} {pl['version']}", f"by {pl['author']}: {state}", pl.get("description", ""),
                    buttons=buttons)


_pending = {}       # plugin id -> enabled state asked for and not shown by the core yet


def _toggle(pid, enabled):
    _runtime.bridge().SetPluginEnabled(pid, enabled)
    # The core applies it at the next frame; show the request now.
    _pending[pid] = enabled
    ui.refresh("mods")


class _PluginSetting:
    """Binds a form widget to another plugin's setting (the Mods menu edits for the user)."""

    def __init__(self, pid, key, value):
        self.pid = pid
        self.key = key
        self.value = value
        self._watchers = []

    def _get(self, owner):
        return self.value

    def _set(self, owner, v):
        with mapped():
            _runtime.bridge().SetPluginSettingJson(self.pid, self.key, json.dumps(v))
        self.value = v
        settings._changed(self.pid, self.key)


def _open_settings(pl):
    name = f"mods.settings.{pl['id']}"

    def build(p):
        p.add(*ui._settings_widgets(pl["settings"],
                                    lambda key: _PluginSetting(pl["id"], key, pl["values"].get(key))))

    ui.page(name, title=f"{pl['name']} settings")(build)
    ui.open(name)
