"""The built-in Mods menu: every plugin, installed (its state, settings and logs) or offered by
the plugin registry, installing and uninstalling them, and updates for plugins and ProLeak
itself."""
import json

from . import _runtime, settings, ui
from .errors import mapped

def _plugins():
    return json.loads(str(_runtime.bridge().PluginsJson()))


installed = False


def install():
    """Called once by the core, as owner `core`, after plugins load."""
    global installed
    installed = True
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
    about = [ui.text(f"ProLeak {status['version']} by kidev")]
    if status["game_built"] != status["game_running"]:
        about.append(ui.text(f"Built for game {status['game_built']}, running {status['game_running']}: "
                             "some events may be unavailable."))
    log = [ui.text(line) for line in json.loads(str(_runtime.bridge().LogTail("", 200)))]
    p.tabs(ui.tab("Mods", *rows), ui.tab("Log", *log), ui.tab("About", *about))


_BADGES = {"Loaded": ("Loaded", "good"), "Disabled": ("Disabled", "bad"), "Faulted": ("Faulted", "bad"),
           "Refused": ("Refused", "bad"), "Unavailable": ("Unavailable", "bad")}


def _plugin_row(pl):
    pid = pl["id"]
    badge, tone = _BADGES.get(pl["state"], (pl["state"], "neutral"))
    reason = pl.get("reason", "")
    if "name" not in pl:
        return ui.entry(pid, reason, badge=badge, tone=tone)
    enabled = pl["state"] != "Disabled"
    wanted = _pending.get(pid)
    if wanted is not None and wanted == enabled:
        _pending.pop(pid)           # the change has landed
    elif wanted is not None:
        enabled = wanted
        badge, tone = ("Enabling..." if wanted else "Disabling..."), "busy"
        reason = ""
    elif pid in _reloading:
        badge, tone, reason = "Reloading...", "busy", ""
    buttons = [
        ("Disable" if enabled else "Enable", lambda: _toggle(pid, not enabled)),
        ("Reload", lambda: _reload(pid)),
    ]
    if pl.get("settings"):
        buttons.append(("Settings", lambda: _open_settings(pl)))
    return ui.entry(f"{pl['name']} {pl['version']}", f"by {pl['author']}", reason, pl.get("description", ""),
                    buttons=buttons, badge=badge, tone=tone)


def changed():
    """The core changed a plugin's state, or read a recording asked for: show it, and go on watching."""
    _reloading.clear()
    ui.refresh("mods")


_pending = {}       # plugin id -> enabled state asked for and not shown by the core yet
_reloading = set()  # plugin ids asked to reload; the core reloads them at the next frame


def _reload(pid):
    _runtime.bridge().ReloadPlugin(pid)
    _reloading.add(pid)
    ui.refresh("mods")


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
