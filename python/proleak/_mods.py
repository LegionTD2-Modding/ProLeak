"""The built-in Mods menu: every plugin, installed (its state, settings and logs) or offered by
the plugin registry, installing and uninstalling them, and updates for plugins and ProLeak
itself."""
import json

from . import _runtime, settings, ui
from .errors import mapped

_TYPES = {"Int": "int", "Float": "float", "Bool": "bool", "String": "string", "Choice": "choice", "Color": "color"}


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
        return ui.group(ui.heading(pid), ui.text(f"{pl['state']}: {pl['reason']}"))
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
        ui.button("Disable" if enabled else "Enable", on_click=lambda: _toggle(pid, not enabled), style="small"),
        ui.button("Reload", on_click=lambda: _runtime.bridge().ReloadPlugin(pid), style="small"),
    ]
    if pl.get("settings"):
        buttons.append(ui.button("Settings", on_click=lambda: _open_settings(pl), style="small"))
    return ui.group(ui.heading(f"{pl['name']} {pl['version']}"),
                    ui.text(f"by {pl['author']}: {state}"),
                    ui.text(pl.get("description", "")),
                    ui.row(*buttons))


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
        for s in pl["settings"]:
            bind = _PluginSetting(pl["id"], s["key"], pl["values"].get(s["key"]))
            kind = _TYPES.get(s["type"], "string")
            if kind == "bool":
                p.add(ui.toggle(s["label"], bind=bind))
            elif kind in ("int", "float"):
                p.add(ui.slider(s["label"], s.get("min") or 0, s.get("max") or 100,
                                step=1 if kind == "int" else 0.1, bind=bind))
            elif kind == "choice":
                p.add(ui.choice(s["label"], s["values"], bind=bind))
            elif kind == "color":
                p.add(ui.color(s["label"], bind=bind))
            else:
                p.add(ui.input(s["label"], bind=bind))

    ui.page(name, title=f"{pl['name']} settings")(build)
    ui.open(name)
