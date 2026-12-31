"""Stand-ins for the C# side, shaped like the real bridge and EventContext."""
import json
import threading

# When the host stops a handler (CoreConfig Budget.LeastStopMs).
HANDLER_STOP_MS = 2000


class ReadOnlyFieldException(Exception):
    pass


class NotCancellableException(Exception):
    pass


class FieldTypeException(Exception):
    pass


class EditRefusedException(Exception):
    pass


class UnknownFieldException(Exception):
    pass


class EventExpiredException(Exception):
    pass


class NotAllowedHereException(Exception):
    pass


class ArgumentException(Exception):
    pass


class InvalidOperationException(Exception):
    pass


class ArgumentOutOfRangeException(ArgumentException):
    pass


class PostOnlyEventException(Exception):
    pass


class _Field:
    def __init__(self, name, type_, editable=True, refers=""):
        self.Name = name
        self.Type = type_
        self.Editable = editable
        self.Refers = refers


class _Spec:
    def __init__(self, name, fields):
        self.Name = name
        self.Fields = fields

    def Field(self, name):
        return next((f for f in self.Fields if f.Name == name), None)


class FakeCtx:
    """Mimics EventContext: typed setters, Get/GetJson, Cancel, Spec."""

    def __init__(self, name="chat.send", values=None, phase="Pre", cancellable=True, refers=None, types=None):
        self.values = dict(values or {"text": "hi", "count": 1, "tags": ["a"]})
        kinds = {"text": "String", "count": "Integer", "tags": "List", "ratio": "Float", "flag": "Bool",
                 "key": "String", "ctrl": "Bool", "shift": "Bool", "alt": "Bool"}
        kinds.update(types or {})
        refers = refers or {}
        self.Spec = _Spec(name, [_Field(k, kinds.get(k, "String"), k != "tags", refers.get(k, "")) for k in self.values])
        self.Phase = phase
        self.Cancelled = False
        self.Result = None
        self.Frame = 7
        self.NetTicks = 0
        self.IsLive = True
        self.cancellable = cancellable
        self.calls = []

    def _live(self):
        if not self.IsLive:
            raise EventExpiredException(f"{self.Spec.Name}: expired")

    def Get(self, field):
        self._live()
        if self.Spec.Field(field) is None:
            raise UnknownFieldException(field)
        return self.values[field]

    def GetJson(self, field):
        return json.dumps(self.Get(field))

    def _set(self, kind, field, value):
        self._live()
        self.calls.append((kind, field, value))
        f = self.Spec.Field(field)
        if f is None:
            raise UnknownFieldException(field)
        if not f.Editable or self.Phase == "Post":
            raise ReadOnlyFieldException(f"{field} is read-only")
        if kind == "Long" and f.Type != "Integer":
            raise FieldTypeException(f"{field} expects {f.Type}")
        if kind in ("Longs", "Strings") and f.Type != "List":
            raise FieldTypeException(f"{field} expects {f.Type}")
        self.values[field] = value

    def SetBool(self, f, v): self._set("Bool", f, v)
    def SetLong(self, f, v): self._set("Long", f, v)
    def SetDouble(self, f, v): self._set("Double", f, v)
    def SetString(self, f, v): self._set("String", f, v)
    def SetNull(self, f): self._set("Null", f, None)
    def SetLongs(self, f, v): self._set("Longs", f, list(v))
    def SetStrings(self, f, v): self._set("Strings", f, list(v))

    def Cancel(self):
        self._live()
        if not self.cancellable:
            raise NotCancellableException("no")
        self.Cancelled = True


class FakeServerUnit:
    def __init__(self, id_, type_="crab_unit_id", owner=11, lane=1):
        self.Id, self.Type, self.Owner, self.Lane = id_, type_, owner, lane
        self.game = None
        self.X, self.Z, self.Life, self.Alive, self.Controlled = 1.0, 2.0, 120.0, True, False
        self.Fights = True
        self.Mana = 0.0
        self.MaxLife, self.MaxMana = 200.0, 10.0
        self.buffs = []
        self.learned = []
        self.casts = []
        self.IsFighter = owner == 1
        self.Line, self.Tier = type_, 0
        self.Home = [12.5, 80.0] if owner == 1 else None
        self.Tower = 30 if owner == 1 else None
        self.Value = 45 if owner == 1 else None
        self.LowestLifeShare = 0.25
        self.Zoned = True
        self.Regen = [0.01, 0.02] if type_.endswith("king_unit_id") else None
        self.orders = []
        self.AiChoice = None
        self.Speed = 3.0
        self.SpawnIndex = 4 if owner == 11 else None

    def OrderMove(self, x, z, release=False, walls=False):
        self.orders.append(("move", x, z) + (("release",) if release else ()) + (("walls",) if walls else ()))
    def OrderRoute(self, x, z, release=False): self.orders.append(("route", x, z) + (("release",) if release else ()))
    def Sprint(self, on): self.orders.append(("sprint", on))
    def Steer(self, x, z, vx, vz):
        if not self.Controlled:
            return "the mode does not control the unit"
        self.orders.append(("steer", x, z, vx, vz))
        return None
    def OrderAttack(self, target, release=False, walls=False):
        self.orders.append(("attack", target.Id) + (("release",) if release else ()) + (("walls",) if walls else ()))
    def Ignore(self, target): self.orders.append(("ignore", target.Id))
    def Unignore(self, target): self.orders.append(("unignore", target.Id))
    def Face(self, x, z): self.orders.append(("face", x, z))
    def Teleport(self, x, z): self.X, self.Z = x, z
    def AddBuff(self, buff, seconds): self.buffs.append((buff, seconds))
    def EnemiesInRange(self): return [u for u in self.game.units.values() if u.Owner != self.Owner] if self.game else []
    def IsEnemyOf(self, other): return other.Owner != self.Owner
    def Kill(self): self.Alive = False
    def Learn(self, spell): self.learned.append(spell)
    def SpellReadyIn(self, spell): return 10000 if any(c[0] == spell for c in self.casts) else 0
    def Cast(self, spell, target, x, z, area=None):
        self.casts.append((spell, None if target is None else target.Id, x, z, area))
        return None if self.Mana >= 4 else "not enough mana"


class ArgumentException(Exception):
    pass


class FakeKeyValue:
    def __init__(self, key, value):
        self.Key, self.Value = key, value


class FakeServerPlayer:
    CONTROLS = ("mercenaries", "king_upgrades", "town", "rerolls", "selling", "building")

    def __init__(self, slot):
        self.Slot, self.Gold, self.Mythium, self.Income, self.Workers, self.Value = slot, 250, 0, 0, 2, 0
        self.SupplyCap = 15
        self.locked = {}
        self.cooling = {}

    LINES = {"bone_warrior_unit_id": "bone_warrior_unit_id", "bone_crusher_unit_id": "bone_warrior_unit_id"}

    def Cooldown(self, unit_type, ms, upgrade=True, line=True):
        if unit_type not in self.LINES:
            raise ArgumentException(f"there is no fighter type '{unit_type}'")
        if ms <= 0:
            raise ArgumentOutOfRangeException("a cooldown lasts at least 1 ms")
        self.cooling[self.LINES[unit_type] if line else unit_type] = (ms, upgrade)

    def ClearCooldown(self, unit_type, line=True):
        base = self.LINES.get(unit_type, unit_type)
        for key in [k for k in self.cooling if (self.LINES.get(k, k) == base if line else k == unit_type)]:
            del self.cooling[key]

    @property
    def Cooldowns(self):
        return [FakeKeyValue(k, v[0]) for k, v in self.cooling.items()]

    @property
    def Locks(self):
        return [FakeKeyValue(k, v) for k, v in self.locked.items()]

    def PickLegion(self, builder):
        if not builder.endswith("_builder_unit_id"):
            raise ArgumentException(f"there is no legion '{builder}'")
        self.legion = builder

    def Hire(self, unit_type):
        if not unit_type.endswith("_unit_id"):
            raise ArgumentException(f"there is no unit '{unit_type}' to hire")
        self.__dict__.setdefault("hired", []).append(unit_type)

    def Lock(self, control, reason=""):
        if control not in self.CONTROLS:
            raise ArgumentException(f"there is no control '{control}' to lock")
        self.locked[control] = reason or "Switched off by the game mode"

    def Unlock(self, control):
        if control not in self.CONTROLS:
            raise ArgumentException(f"there is no control '{control}' to lock")
        self.locked.pop(control, None)


class FakeServerLane:
    def __init__(self, game, slot):
        self.game, self.Slot = game, slot

    def Human(self): self.game.lanes[self.Slot] = "Human"
    def Bot(self, king_heal=0.0, flexible=False):
        self.game.lanes[self.Slot] = "Flexible" if flexible else "Bot"
        self.game.heals[self.Slot] = king_heal
    def Open(self, king_heal=0.0, flexible=False):
        self.game.lanes[self.Slot] = "Open"
        self.game.heals[self.Slot] = king_heal
        self.game.flexible_open = getattr(self.game, "flexible_open", set()) | ({self.Slot} if flexible else set())
    def Idle(self, held_by=0):
        self.game.lanes[self.Slot] = "Idle"
        self.game.held = dict(getattr(self.game, "held", {}), **{str(self.Slot): held_by})
    def Closed(self): self.game.lanes[self.Slot] = "Closed"
    def BuildIn(self, area, pull, leash=None, shared=None):
        self.game.areas[self.Slot] = [(list(area), pull, leash, None if shared is None else list(shared))]
    def AlsoBuildIn(self, area, pull, leash=None, shared=None):
        if self.Slot not in self.game.areas:
            raise InvalidOperationException("a lane's first build area comes from BuildIn")
        self.game.areas[self.Slot].append((list(area), pull, leash, None if shared is None else list(shared)))
    def BuildInLane(self): self.game.areas.pop(self.Slot, None)

    @property
    def Kind(self): return self.game.lanes.get(self.Slot, "Closed")


class FakeServerGate:
    def __init__(self):
        self.IsOpen, self.Life, self.MaxLife = False, None, None
        self.X, self.Z = 22.5, 40.0
        self.Attackers = []
        self.Armor = "fortified"

    def Open(self): self.IsOpen = True
    def Close(self, life=None):
        self.IsOpen = False
        if life is not None:
            self.Life = life


class FakeServerGame:
    def __init__(self):
        self.lanes = {}
        self.areas = {}
        self.heals = {}
        self.gates = {}
        self.Players = [FakeServerPlayer(1)]
        self.units = {7: FakeServerUnit(7), 8: FakeServerUnit(8, owner=1, lane=1)}
        self.Wave, self.Tick = 3, 4200

    def Lane(self, slot): return FakeServerLane(self, slot)
    def Units(self, owner, lane, type_):
        return [u for u in self.units.values() if (owner is None or u.Owner == owner) and (lane is None or u.Lane == lane)
                and (type_ is None or u.Type == type_)]
    def Unit(self, id_):
        if id_ not in self.units:
            raise ArgumentException(f"there is no unit {id_}")
        return self.units[id_]
    def Region(self, name): return [18.0, 38.0, 27.0, 46.0] if name == "LKing" else None
    def Gate(self, west):
        gate = self.gates.setdefault(west, FakeServerGate())
        return gate
    def King(self, west):
        return self.units.setdefault(50 if west else 51, FakeServerUnit(50 if west else 51, "earthking_unit_id", 9 if west else 10, 0))
    def Random(self, n): return n - 1
    def WaveDps(self, wave):
        if not 1 <= wave <= 21:
            raise ArgumentOutOfRangeException("the map's waves are 1 to 21")
        return 60.0 * wave
    def StartWave(self): self.started_waves = getattr(self, "started_waves", 0) + 1
    def ClearWave(self, lane):
        if lane not in (1, 2):
            raise ArgumentException(f"no one holds lane {lane}")
        self.cleared_waves = getattr(self, "cleared_waves", []) + [lane]
    ManualWaves = False
    Zones = False
    SellText = None
    def BotAreas(self, slot, areas, shares):
        if slot != 2:
            raise ArgumentException(f"lane {slot} holds no flexible bot")
        self.bot_areas = list(zip(areas, shares))
    def BotAreasOf(self, slot): return [[float(a), s] for a, s in getattr(self, "bot_areas", [])]
    def ZoneOf(self, x, z): return "lane:1" if 8.0 <= x <= 17.0 and 77.5 <= z <= 91.5 else "open"
    def EnemiesIn(self, zone, west):
        if zone not in ("lane:1", "open"):
            raise ArgumentException(f"there is no zone '{zone}'")
        return 3 if zone == "lane:1" and west else 0
    def End(self, won): self.ended = won
    def Pause(self): self.paused = True
    @property
    def Speed(self): return self.speed if getattr(self, "speed", None) is not None else 1.3
    @Speed.setter
    def Speed(self, value):
        if value is not None and not 0 < value <= 8:
            raise ArgumentOutOfRangeException("a rate is above 0 and at most 8")
        self.speed = value
    MastermindPlaystyles = True
    @property
    def LegionChangeGold(self): return getattr(self, "legion_change_gold", None)
    @LegionChangeGold.setter
    def LegionChangeGold(self, value):
        if value is not None and value < 0:
            raise ArgumentOutOfRangeException("a legion change costs 0 gold or more")
        self.legion_change_gold = value
    @property
    def WaveInterval(self): return getattr(self, "wave_interval", None)
    @WaveInterval.setter
    def WaveInterval(self, value):
        if value is not None and value <= 0:
            raise ArgumentOutOfRangeException("the wave interval must be above 0")
        self.wave_interval = value
    def RandomFloat(self): return 0.25
    def Spawn(self, type_, owner, x, z):
        u = FakeServerUnit(99, type_, owner, 0)
        self.units[99] = u
        return u
    def LoadBuild(self, build):
        self.loaded = json.loads(build)
    def Monument(self, slot, flag, unit_type, pedestal):
        self.monuments = getattr(self, "monuments", [])
        self.monuments.append((slot, flag, unit_type, pedestal))
    def Tell(self, slot, name, data):
        self.told = getattr(self, "told", [])
        self.told.append((slot, name, json.loads(data)))
    def Send(self, type_, lane, x, z, fight):
        u = FakeServerUnit(98, type_, 11, lane)
        u.X, u.Z, u.Fights = x, z, fight
        self.units[98] = u
        return u


class FakeBridge:
    CoreVersion = "0.1.0"

    def __init__(self):
        self.logs = []
        self.errors = []
        self.subscriptions = {}
        self.owned = {}
        self.next_token = 0
        self.needs_tick = False
        self.kind = "menu"
        self.unavailable = {}
        self.watch_check = {"kind": "Same", "lines": []}
        self.drift = {"built": "26.9", "running": "26.9", "same": True, "files_differ": False, "features": [], "unknown": []}
        self.forced = []
        self.settings = {}
        self.defined = {}
        self.said = []
        self.sent = []
        self.reloads = []
        self.main_ident = threading.get_ident()
        self.stop_ms = HANDLER_STOP_MS
        self.took = []          # (owner, function, ms)
        self.ui = []
        self.units = {}
        self.plates = []
        self.plates_removed = False
        self.keys = set()
        self.held = set()
        self.friends = {"available": False}
        self.friends_actions = []
        self.camera_set = []
        self.pov = None
        self.pov_view = None
        self.actions = []
        self.modes, self.mode_handlers, self.mode_plays, self.mode_answer = [], [], [], None
        self.mode_seats = {}
        self.mode_options = {}
        self.mode_maps = {}
        self.mode_options_values = {}
        self.modes_json = [{"id": "proleak:classic", "owner": "proleak", "name": "classic", "title": "ProLeak Local", "map": "", "players": 0}]
        self.systems, self.policies, self.timers, self.cancelled = {}, {}, [], []
        self.unit_spells = {}
        self.mode_refused = False
        self.server_game = FakeServerGame()
        self.tables = {}
        self.world = None
        self.world_calls = 0
        self.header_calls = 0
        self.unit_calls = 0
        self.frame = 1
        self.world_epoch = 0
        self.local = 1
        self.data_calls = 0
        self.sounds = []
        self.sound_names = []
        self.plugins = [
            {"id": "a.one", "name": "One", "version": "1.0.0", "author": "x", "description": "d",
             "state": "Loaded", "reason": "",
             "settings": [{"key": "n", "type": "Int", "label": "N", "min": 1, "max": 9, "values": []},
                          {"key": "c", "type": "Color", "label": "C", "min": None, "max": None, "values": []}],
             "values": {"n": 3, "c": "#33ff33"}},
            {"id": "b.broken", "state": "Refused", "reason": "version: not a version"},
        ]
        self.distribution = None
        self.stream = {"enabled": False, "running": False, "port": 47600, "clients": 0, "error": None,
                       "events": True, "log": False, "world": True, "rate": 10}
        self.stream_answer = None
        self.record = {"on": False, "folder": "recordings", "file": None, "error": None, "share_keep": ["my_name"]}
        self.debug = {"on": True, "capturing": False, "games": 3, "official": 2, "bytes": 5 * 1024 * 1024, "work": None, "done": 0, "total": 0}
        self.debug_answer = None
        self.shared = []
        self.imports = 0
        self.import_answer = None
        self.opened = []
        self.share_answer = None
        self.record_calls = []
        self.recordings = []
        self.watched = []
        self.watch_checks = []
        self.deleted = []
        self.delete_answer = None
        self.watch_status = None
        self.watch_controls = []
        self.dev = False
        self.build_time = "202612151830"
        self.savings = True
        self.cave_counts = True
        self.debug_controls = True
        self.sandbox_refunds = True
        self.detailed_tooltips = False
        self.wave_bar = {"wave_signals": True, "wave_timer_types": True, "wave_type_chart": True, "wave_hover_fighter": True}
        self.wave_bar_sets = []
        self.game_menu_opacity = 100
        self.handler_limit = 50
        self.modifier_keys = {"alt": "Mouse4"}
        self.modifier_sets = []
        self.catch_up = "smooth"
        self.replay = {"replay_autotab": "true", "replay_autotab_icons": "over", "replay_start_view": "overview",
                       "replay_start_hide_interface": "true", "replay_start_timeline": "true",
                       "replay_build_view": "keep", "replay_fight_view": "keep", "replay_2v2_overview": "one_camera",
                       "replay_lane_marks": "result"}
        self.replay_sets = []
        self.asset_calls = []
        self.local_answer = None
        self.installs = []
        self.install_answer = None
        self.browsed = 0

    def IsMainThread(self): return threading.get_ident() == self.main_ident
    def Frame(self): return self.frame
    def WorldStamp(self): return self.frame * 1024 + self.world_epoch
    def Log(self, owner, level, message): self.logs.append((owner, level, message))

    def _token(self):
        self.next_token += 1
        return self.next_token

    post_only = {"wave.ended", "unit.died"}

    def Subscribe(self, owner, event, pre, priority, fn):
        if pre and event in self.post_only:
            raise PostOnlyEventException(f"{event} is raised after the game acts only; subscribe without pre=True")
        t = self._token()
        self.subscriptions[t] = (owner, event, pre, priority, fn)
        return t

    def Own(self, owner, kind, release):
        t = self._token()
        self.owned[t] = (owner, kind, release)
        return t

    def Release(self, token):
        if token in self.subscriptions:
            del self.subscriptions[token]
        elif token in self.owned:
            self.owned.pop(token)[2]()

    def release_owner(self, owner):
        """What OwnershipRegistry.ReleaseAll does for one owner, newest first."""
        for t in sorted([t for t, v in self.owned.items() if v[0] == owner], reverse=True):
            self.owned.pop(t)[2]()
        for t in [t for t, v in self.subscriptions.items() if v[0] == owner]:
            del self.subscriptions[t]

    def ReportError(self, owner, where, tb, is_timeout): self.errors.append((owner, where, tb, is_timeout))
    def HandlerStopMs(self, owner): return self.stop_ms
    def CallTook(self, owner, what, ms): self.took.append((owner, what, ms))
    def EnterPlugin(self, owner): return None
    def ServerKind(self): return self.kind
    def Allows(self, cap): return cap == "observe" or (cap == "actions" and self.kind == "local")

    def Demand(self, cap):
        if not self.Allows(cap):
            raise NotAllowedHereException(f"{cap} not allowed on {self.kind}")

    def SetNeedsTick(self, v): self.needs_tick = v
    def SettingsJson(self, owner): return json.dumps(self.settings.get(owner, {}))

    def DefineSetting(self, owner, key, type_, label, subtitle, help_, default_json, min_, max_, choices):
        import math
        bounds = tuple(None if math.isnan(v) else v for v in (min_, max_))
        self.defined.setdefault(owner, {})[key] = ((type_, label, default_json) + bounds
                                                   + (choices.split("\n") if choices else [], subtitle, help_))
        self.settings.setdefault(owner, {}).setdefault(key, json.loads(default_json))
    def SetSettingJson(self, owner, key, value): self.settings.setdefault(owner, {})[key] = json.loads(value)
    def DataDir(self, owner): return "/tmp/proleak-data/" + owner
    def RequestReload(self, owner, target): self.reloads.append((owner, target))
    def ChatPrefix(self): return "!"
    def ChatSay(self, owner, text): self.said.append((owner, text))

    def ChatSend(self, owner, text):
        self.Demand("actions")
        self.sent.append((owner, text))

    def SetUnitMenuWanted(self, any_, plain):
        self.unit_menu_wanted = bool(any_)
        self.unit_menu_plain = bool(plain)

    def UiSend(self, owner, message):
        self.ui.append((owner, json.loads(message)))

    def PluginsJson(self): return json.dumps(self.plugins)
    def SetPluginEnabled(self, pid, enabled): self.toggled = (pid, enabled)
    def ReloadPlugin(self, pid): self.reloaded = pid
    def LogTail(self, source, count): return json.dumps(["12:00:00 INFO hello"])
    def StatusJson(self): return json.dumps({"version": "0.1.0", "build_time": self.build_time, "game_built": "26.9", "game_running": "26.9", "dev": self.dev,
                                                   "render_savings": self.savings,
                                                   "count_cave_sends": self.cave_counts, "debug_controls": self.debug_controls,
                                                   "sandbox_refunds": self.sandbox_refunds, "detailed_tooltips": self.detailed_tooltips, "wave_bar": dict(self.wave_bar),
                                                   "replay_catch_up": self.catch_up,
                                                   "game_menu_opacity": self.game_menu_opacity, "plugin_handler_ms": self.handler_limit,
                                                   "modifier_keys": dict(self.modifier_keys),
                                                   "replay": dict(self.replay)})

    def Available(self, name): return self.unavailable.get(name, "")

    GATED = {"Action": "actions.*", "UnitJson": "world", "UnitsJson": "world", "LocalPlayer": "world", "DataModuleJson": "world",
             "WorldJson": "world", "WorldStamp": "world", "WorldHeaderJson": "world", "WorldUnitJson": "world", "Nameplate": "ui", "WorldText": "ui", "NameplateStyle": "ui",
             "NameplateText": "ui", "CameraJson": "camera", "CameraSet": "camera", "CameraFocus": "camera", "CameraReset": "camera", "CameraInvert": "camera",
             "CameraOverview": "camera", "CameraOverviewOn": "camera", "Split": "camera", "MouseJson": "camera", "UnitReaches": "camera",
             "KeyHeld": "camera", "LobbyJson": "local-server", "LobbyAct": "local-server", "FriendsPickerJson": "local-server", "LobbyInstallJson": "local-server", "WeeklyWinnerJson": "world", "TabBuildJson": "world", "SelectJson": "world", "Deselect": "world", "RegionJson": "world", "UnitPanelTake": "ui", "UnitPanelShow": "ui", "UnitPanelHide": "ui", "StandIn": "world", "PingsHold": "ui", "PaneLook": "camera",
             "PaneFit": "camera", "PaneJson": "camera",
             "Pov": "camera", "PovSet": "camera", "PovJson": "camera", "Sound": "sounds", "SoundUnit": "sounds",
             "SoundNames": "sounds", "ModeOn": "local-server", "ModePlay": "local-server", "ModeRegister": "local-server", "GroundMark": "camera",
             "PlayLocally": "local-server", "PlayClassic": "local-server", "Watch": "playback", "WatchControl": "playback", "ShareRecording": "recorder", "MoveOldRecordings": "recorder",
             "ChatSay": "chat", "ChatSend": "chat", "AssetBundleLoad": "assets.models", "AssetDoodadSet": "assets.map",
             "AssetDoodadJson": "assets.map", "AssetDoodadsJson": "assets.map", "AssetDoodadsNearJson": "assets.map", "AssetEffectPlay": "assets.effects", "AssetEffectSwap": "assets.effects",
             "AssetLighting": "assets.lighting", "AssetLoaded": "assets.resources", "AssetMapReplace": "assets.map",
             "AssetMusicAdd": "assets.music", "AssetMusicPlay": "assets.music", "AssetMusicStop": "assets.music", "AssetPlace": "assets.map", "AssetLaneShader": "assets.lanes",
             "AssetPlaySound": "assets.sounds", "AssetReplace": "assets.resources", "AssetSoundLoad": "assets.sounds"}

    def GatedFeaturesJson(self): return json.dumps(self.GATED)

    def DriftJson(self): return json.dumps(self.drift)

    def ForceFeature(self, id):
        self.forced.append(id)
        return None

    def _asset(self, *call):
        self.asset_calls.append(call)
        return len(self.asset_calls)
    def AssetRegister(self, paths): self._asset("register", json.loads(paths))
    def AssetSoundLoad(self, file): return self._asset("load_sound", file)
    def AssetBundleLoad(self, file): return self._asset("load_bundle", file)
    def AssetState(self, handle): return "ready"
    def AssetSoundPath(self, handle): return f"ProLeak/sounds/p.test/{handle}"
    def AssetBundleNames(self, handle): return json.dumps(["assets/tower.prefab"])
    def AssetReplace(self, target, source): self._asset("replace", target, source)
    def AssetRestore(self, target): self._asset("restore", target)
    def AssetChanged(self): return json.dumps([c[1] for c in self.asset_calls if c[0] == "replace"])
    def AssetLoaded(self): return json.dumps(["Sounds/Music/Menu"])
    def AssetPlaySound(self, path, where, x, z, unit): self._asset("play_sound", path, where, x, z, unit)
    def AssetEffectPlay(self, path, x, z, y, seconds, scale, unit): return self._asset("play_effect", path, x, z, y, seconds, scale, unit)
    def AssetEffectStop(self, handle): self._asset("stop_effect", handle)
    def AssetLaneShader(self, lane, material, display, feedback, surface, width, height, lift):
        return self._asset("lane_shader", lane, material, display, feedback, surface, width, height, lift)
    def AssetLaneShaderSet(self, handle, name, numbers): self._asset("lane_set", handle, name, numbers)
    def AssetLaneShaderUnitValues(self, handle, pairs): self._asset("lane_unit_values", handle, pairs)
    def AssetLaneShaderStop(self, handle): self._asset("lane_stop", handle)
    def AssetEffectSwap(self, path, to): self._asset("swap", path, to)
    def AssetEffectRestore(self, path): self._asset("restore_effect", path)
    def AssetMusicAdd(self, handle): self._asset("add_music", handle)
    def AssetMusicRemove(self, handle): self._asset("remove_music", handle)
    def AssetMusicPlay(self, handle): self._asset("play_music", handle)
    def AssetMusicStop(self): self._asset("stop_music")
    DOODADS = [{"path": "Trees", "x": 0, "y": 0, "z": 0, "turn": 0, "scale": 1, "visible": True, "effect": "", "children": 1},
               {"path": "Trees/Pine", "x": 10, "y": 0.5, "z": 20, "turn": 90, "scale": 1, "visible": True, "effect": "", "children": 0}]
    def AssetDoodadsJson(self):
        self.doodad_lists = getattr(self, "doodad_lists", 0) + 1
        return json.dumps(self.DOODADS)
    def AssetDoodadsNearJson(self, x, z, radius):
        return json.dumps([d for d in self.DOODADS if (d["x"] - x) ** 2 + (d["z"] - z) ** 2 <= radius ** 2])
    def AssetDoodadJson(self, path):
        return json.dumps(next((d for d in self.DOODADS if d["path"] == path), None))
    def AssetDoodadSet(self, path, look): self._asset("doodad", path, json.loads(look))
    def AssetDoodadReset(self, path): self._asset("reset", path)
    def AssetPlace(self, model, look):
        self._asset("place", model, json.loads(look))
        return f"placed:p.test:{sum(1 for c in self.asset_calls if c[0] == 'place')}"
    def AssetMapReplace(self, model): self._asset("replace_map", model)
    def AssetMapRestore(self): self._asset("restore_map")
    def AssetLighting(self, look): self._asset("lighting", json.loads(look))
    def AssetLightingReset(self): self._asset("reset_lighting")
    def ModeRegister(self, name, title, subtitle, map_, players, image, tooltip, hue, info, info_popup, setup, assets="[]", record=False,
                     seat=None, options="[]", map_fn=None):
        self.modes.append((name, title, subtitle, map_, players, image, tooltip, hue, info, info_popup, setup))
        self.mode_seats[name] = seat
        self.mode_options[name] = options
        self.mode_maps[name] = map_fn
        self.mode_assets = json.loads(assets)
        self.mode_record = record
        return "p.test:" + name
    def ModeOptionsJson(self):
        return json.dumps(self.mode_options_values)
    def ModeOn(self, event, pre, priority, fn):
        self.mode_handlers.append((event, pre, priority, fn))
        return len(self.mode_handlers)
    def ModePlay(self, name, options=None):
        self.mode_plays.append(name if options is None else (name, json.loads(options)))
        return self.mode_answer
    def ModesJson(self): return json.dumps(self.modes_json)
    def ModeSetSystem(self, name, on):
        if self.mode_refused: raise NotAllowedHereException("server.modify is not allowed on a menu server")
        if name not in ("economy", "building", "waves", "movement", "combat", "mercenaries", "spells", "notices", "bots", "gates"):
            raise ArgumentException(f"there is no system '{name}' to switch")
        self.systems[name] = on
    def ModeSystem(self, name): return self.systems.get(name, True)
    def ModeSetPolicy(self, name, fn): self.policies[name] = fn
    def ModeCheatRule(self): return getattr(self, "cheat_rule", "debug")
    def ModeSetCheatRule(self, rule):
        if rule not in ("off", "debug", "on"):
            raise ArgumentException(f"cheats are 'off', 'debug' or 'on', got '{rule}'")
        self.cheat_rule = rule
    def ModeCommandsJson(self): return json.dumps(["debug", "ready", "gold", "maphack"])
    def ModeCommandOn(self, name):
        if name not in json.loads(self.ModeCommandsJson()):
            raise ArgumentException(f"there is no command '{name}'")
        return name not in getattr(self, "commands_off", set())
    def ModeSwitchCommand(self, name, on):
        self.ModeCommandOn(name)
        off = self.__dict__.setdefault("commands_off", set())
        (off.discard if on else off.add)(name)
    def ModeGame(self):
        if self.mode_refused: raise NotAllowedHereException("server.modify is not allowed on a menu server")
        return self.server_game
    def HudPicture(self, what, file):
        from proleak import _runtime
        return f"proleak/modes/{_runtime.owner_of()}/{file}"

    def ModeAddUnitSpell(self, key, title, text, image, gold, cast, ready):
        self.unit_spells[key] = (title, text, image, gold, cast, ready)

    def ModeAfter(self, ms, fn, repeat):
        self.timers.append((ms, fn, repeat))
        return len(self.timers)
    def ModeCancel(self, timer): self.cancelled.append(timer)
    def PlayLocally(self):
        self.local_plays = getattr(self, "local_plays", 0) + 1
        return self.local_answer
    def PlayClassic(self, choice):
        self.classic_plays = getattr(self, "classic_plays", []) + [json.loads(choice)]
        return getattr(self, "classic_answer", None)
    def DistributionJson(self): return json.dumps(self.distribution)
    def StreamStatusJson(self): return json.dumps(self.stream)

    def RenewStreamToken(self):
        self.renewed = getattr(self, "renewed", 0) + 1
        return None

    def SetStreamShares(self, events, log, world, rate):
        if not 1 <= rate <= 30: raise ValueError("the world rate is 1 to 30 a second")
        self.stream.update(events=bool(events), log=bool(log), world=bool(world), rate=int(rate))

    def SetStream(self, on):
        if self.stream_answer is None:
            self.stream.update(enabled=on, running=on)
        return self.stream_answer
    def RecordStatusJson(self): return json.dumps(self.record)

    def DebugGamesJson(self): return json.dumps(self.debug)

    def SetDebugGames(self, on):
        self.debug["on"] = on
        return None

    def ClearDebugGames(self):
        self.debug_cleared = getattr(self, "debug_cleared", 0) + 1
        self.debug.update(work="clear")
        return None

    def ShareDebugGames(self):
        self.debug_shared = getattr(self, "debug_shared", 0) + 1
        return self.debug_answer

    def ShareDebugReport(self):
        self.debug_reported = getattr(self, "debug_reported", 0) + 1
        if self.debug_answer is None:
            self.debug.update(work="report", done=0, total=self.debug.get("official", 0))
        return self.debug_answer

    RecordingsPageSize = 20

    def RecordingsJson(self, most, skip=0):
        self.recordings_asked = getattr(self, "recordings_asked", []) + [(most, skip)]
        return json.dumps({"total": len(self.recordings), "recordings": self.recordings[skip:skip + most]})

    def RecordingIndexJson(self):
        keys = ("file", "map", "queue", "local", "result", "cut", "version")
        return json.dumps([{k: r.get(k) for k in keys} for r in self.recordings])

    def RecordingsNamedJson(self, files):
        names = json.loads(files)
        self.named_asked = getattr(self, "named_asked", []) + [names]
        by_name = {r["file"]: r for r in self.recordings}
        listed = [by_name[n] for n in names if n in by_name]
        return json.dumps({"total": len(listed), "recordings": listed})

    def MoveOldRecordings(self):
        self.moved_old = getattr(self, "moved_old", 0) + 1
        return getattr(self, "move_answer", None)

    def WatchCheck(self, file):
        if self.watch_checks:
            return json.dumps(self.watch_checks.pop(0))
        return json.dumps(self.watch_check)

    def Watch(self, file, accept=False):
        self.watched.append((file, accept))
        return None

    def WatchControl(self, op, value):
        self.watch_controls.append((op, value))
        return None

    def WatchStatusJson(self): return json.dumps(self.watch_status)

    def OpenLink(self, name):
        self.opened.append(name)
        return None

    def ImportRecording(self):
        self.imports += 1
        return self.import_answer

    def ShareRecording(self, file):
        if self.share_answer is None:
            self.shared.append(file)
        return self.share_answer

    def SetShareKeep(self, names_json):
        self.record["share_keep"] = json.loads(names_json)
        return None

    def DeleteRecording(self, file):
        if self.delete_answer is None:
            self.deleted.append(file)
        return self.delete_answer

    def SetRecord(self, on):
        self.record_calls.append(on)
        self.record["on"] = on
        return None
    def BrowsePlugins(self): self.browsed += 1

    def InstallPlugin(self, pid):
        self.installs.append(("install", pid))
        return self.install_answer

    def UpdatePlugin(self, pid):
        self.installs.append(("update", pid))
        return self.install_answer

    def SetDevMode(self, on):
        self.dev_sets = getattr(self, "dev_sets", []) + [on]
        self.dev = on
        return None

    def SetModifierKey(self, modifier, key):
        self.modifier_sets.append((modifier, key))
        if key in ("LeftShift", "RightAlt"):
            return "a modifier key cannot act as another"
        if key:
            self.modifier_keys[modifier] = key
        else:
            self.modifier_keys.pop(modifier, None)
        return None

    def SetCountCaveSends(self, on):
        self.cave_sets = getattr(self, "cave_sets", []) + [on]
        self.cave_counts = on

    def SetDebugControls(self, on):
        self.controls_sets = getattr(self, "controls_sets", []) + [on]
        self.debug_controls = on

    def SetSandboxRefunds(self, on):
        self.refund_sets = getattr(self, "refund_sets", []) + [on]
        self.sandbox_refunds = on

    def SetDetailedTooltips(self, on):
        self.tooltip_sets = getattr(self, "tooltip_sets", []) + [on]
        self.detailed_tooltips = on

    def SetWaveBar(self, key, on):
        self.wave_bar_sets.append((key, on))
        if key not in self.wave_bar:
            return f"{key} is not a setting of the top bar's waves"
        self.wave_bar[key] = on
        return None

    def SetPluginHandlerMs(self, ms):
        if not 10 <= ms <= 500: raise ValueError("a plugin's time limit is 10 to 500 ms")
        self.handler_limit_sets = getattr(self, "handler_limit_sets", []) + [ms]
        self.handler_limit = ms

    def SetGameMenuOpacity(self, percent):
        self.menu_opacity_sets = getattr(self, "menu_opacity_sets", []) + [percent]
        self.game_menu_opacity = percent

    def SetReplayCatchUp(self, level):
        self.catch_up_sets = getattr(self, "catch_up_sets", []) + [level]
        self.catch_up = level
        return None

    def SetReplayView(self, key, value):
        self.replay_sets.append((key, value))
        if key not in self.replay:
            return f"{key} is not a replay setting"
        self.replay[key] = value
        return None

    def SetRenderSavings(self, on):
        self.savings_sets = getattr(self, "savings_sets", []) + [on]
        self.savings = on

    def ImportDevPlugin(self):
        self.dev_imports = getattr(self, "dev_imports", 0) + 1
        return None

    def UninstallPlugin(self, pid):
        self.installs.append(("uninstall", pid))
        return self.install_answer

    def UpdateProLeak(self):
        self.installs.append(("core", None))
        return self.install_answer

    def SetPluginSettingJson(self, pid, key, value): self.settings.setdefault(pid, {})[key] = json.loads(value)

    def UnitJson(self, i): return json.dumps(self.units.get(i))
    def UnitsJson(self): return json.dumps(list(self.units.values()))
    def LocalPlayer(self): return self.local

    def Nameplate(self, owner, unit, text, color, size, name_suffix, spacing):
        self.plates.append((owner, unit, text, color, size, name_suffix, spacing))
        return self.Own(owner, "nameplate", lambda: setattr(self, "plates_removed", True))

    def WorldText(self, owner, x, z, text, color, size):
        self.plates.append((owner, (x, z), text, color, size))
        return self.Own(owner, "nameplate", lambda: setattr(self, "plates_removed", True))

    def NameplateText(self, token, text): self.plate_text = (token, text)

    def NameplateAlive(self, token): return token in self.owned

    panels_shown = []
    panels_hidden = 0

    panels_follow = []

    def UnitPanelTake(self, owner, unit, follow):
        self.panels_follow.append(follow)
        return 0 if unit == 99 else 700 + unit

    def UnitPanelShow(self, token): self.panels_shown.append(token)

    def StandIn(self, owner, fighter):
        """Fighters 10 and 11 fought for placed fighters 9 and 8; any other id has no stand-in."""
        placed = {10: 9, 11: 8}.get(fighter)
        if placed is None:
            return [0, -1]
        stand_ins = self.__dict__.setdefault("stand_ins", [])
        stand_ins.append((owner, placed))
        return [self.Own(owner, "stand-in", lambda: stand_ins.remove((owner, placed))), placed]

    def UnitPanelHide(self): self.panels_hidden += 1

    def PingsHold(self, owner):
        holds = self.__dict__.setdefault("ping_holds", [])
        t = self.Own(owner, "right-click pings off", lambda: holds.remove(t))
        holds.append(t)
        return t

    def GroundMark(self, owner, kind, x, z, width, depth, opacity, data):
        ground = self.__dict__.setdefault("ground", {})
        t = self.Own(owner, "ground mark", lambda: None)
        ground[t] = {"owner": owner, "kind": kind, "x": x, "z": z, "width": width, "depth": depth, "opacity": opacity,
                     "data": json.loads(data)}
        self.owned[t] = (owner, "ground mark", lambda: ground.pop(t, None))
        return t

    def GroundMarkMove(self, token, x, z):
        self.ground[token].update(x=x, z=z)

    def GroundMarkAlive(self, token): return token in self.owned

    def WorldJson(self):
        self.world_calls += 1
        return self.world if self.world is not None else "null"

    def WorldHeaderJson(self):
        self.header_calls += 1
        if self.world is None:
            return "null"
        w = json.loads(self.world)
        if w is None:
            return "null"
        w["units"] = []
        return json.dumps(w)

    def WorldUnitJson(self, unit_id):
        self.unit_calls += 1
        w = json.loads(self.world) if self.world is not None else None
        found = next((u for u in (w or {}).get("units", []) if u["id"] == unit_id), None)
        return json.dumps(found)

    def DataModuleJson(self, module):
        self.data_calls += 1
        return json.dumps(self.tables.get(module, {}))

    def drop_plate(self, token):
        """The game removed the label (its unit died)."""
        self.owned.pop(token, None)

    def NameplateStyle(self, token, style):
        s = json.loads(style)
        self.plate_style = (token, s.get("color"), s.get("size"), s.get("spacing"))

    def LobbyJson(self):
        return json.dumps(self.friends)

    def LobbyAct(self, action, arg):
        self.friends_actions.append(action if not arg else f"{action} {arg}")
        return None

    def FriendsPickerJson(self):
        return json.dumps(getattr(self, "picker", []))

    def LobbyInstallJson(self):
        return json.dumps(getattr(self, "install", None))

    def KeyHeld(self, key):
        if not key[:1].isalpha():
            raise ValueError(f"'{key}' is not a key name")
        return key in self.held

    def KeyWatch(self, owner, key):
        self.keys.add((owner, key))
        return self.Own(owner, "key", lambda: self.keys.discard((owner, key)))

    def CameraJson(self):
        return json.dumps({"x": 0, "y": 20, "z": 0, "yaw": 0, "pitch": 60, "fov": 60})

    def CameraSet(self, owner, values):
        self.camera_set.append(json.loads(values))

    def Pov(self, owner, unit, view):
        """Unit 7 exists; one view at a time, as the core keeps it."""
        if self.pov and self.pov[1] != owner:
            raise ArgumentException(f"camera.pov: {self.pov[1]} holds the camera view")
        if self.pov:
            self.owned.pop(self.pov[0])[2]()
        if int(unit) != 7:
            raise ArgumentException(f"no unit {unit} in this game")
        self.pov_view = json.loads(view)
        self.pov_orbit = {}                     # what the mouse changed, as the core reports it
        token = self.Own(owner, "pov", lambda: setattr(self, "pov", None))
        self.pov = (token, owner)
        return token

    def PovSet(self, token, view):
        if not self.pov or self.pov[0] != token:
            raise ArgumentException("this camera view has ended")
        self.pov_view = json.loads(view)
        self.pov_orbit = {}

    def PovEnd(self, token):
        if token in self.owned:
            self.owned.pop(token)[2]()

    def PovEndHeld(self, owner):
        if not self.pov or self.pov[1] != owner:
            return False
        self.owned.pop(self.pov[0])[2]()
        return True

    def PovAlive(self, token): return bool(self.pov) and self.pov[0] == token

    def PovJson(self, token):
        if not self.PovAlive(token):
            raise ArgumentException("this camera view has ended")
        v = self.pov_view
        third = v.get("mode") == "third"
        return json.dumps({"unit": 7, "type": "peewee_unit_id", "anchor": "head", "mode": "third" if third else "first",
                           "yaw": self.pov_orbit.get("yaw", v.get("yaw")) if third else None,
                           "pitch": self.pov_orbit.get("pitch", v.get("pitch", 0.0)),
                           "distance": self.pov_orbit.get("distance", v.get("distance", 6.0))})

    def CameraFocus(self, owner, unit):
        self.camera_moves = getattr(self, "camera_moves", 0) + 1

    def CameraReset(self, owner):
        self.camera_moves = getattr(self, "camera_moves", 0) + 1

    def CameraInvert(self, owner, on):
        self.inverted = bool(on)

    overview = False

    def CameraOverview(self, owner, on):
        self.overview = bool(on)

    def CameraOverviewOn(self):
        return self.overview

    split = None
    split_token = 0
    panes = None

    follows_mouse = False

    def Split(self, owner, areas, follow_mouse=False):
        self.split_token += 1
        self.follows_mouse = follow_mouse
        self.split = (self.split_token, owner, json.loads(areas))
        self.panes = [{"x": 0.0, "z": 0.0, "zoom": 30.0, "area": a} for a in self.split[2]]
        return self.split_token

    def _pane(self, token, pane):
        if not self.split or self.split[0] != token:
            raise ArgumentException("this split has ended")
        return self.panes[pane]

    def Unsplit(self, token):
        if self.split and self.split[0] == token:
            self.split = None

    tells = []

    def WeeklyWinnerJson(self):
        return json.dumps({"displayName": "Winner", "towerBuild": {"Wave": 9}, "mercenariesReceived": ["snail_unit_id"]})

    def ModeTell(self, owner, name, data):
        self.tells.append((owner, name, json.loads(data)))

    def UnitReaches(self, unit, x, z):
        return unit in self.__dict__.get("reaching", ()) and x < 50

    def RegionJson(self, name):
        return json.dumps([11.5, 97.5, 13.5, 99.5]) if name == "Spawn1" else "null"

    def SelectJson(self, ids, add):
        """The units of the world but its kings can be selected, as the game's click selects them."""
        w = json.loads(self.world) if self.world is not None else {"units": []}
        selectable = {u["id"] for u in w["units"] if u.get("class") != "ai_king" and not u.get("hidden")}
        current = getattr(self, "selection", [])
        picked = [i for i in dict.fromkeys(json.loads(ids)) if i in selectable]
        if picked:
            self.selection = (current if add else []) + [i for i in picked if add is False or i not in current]
        return json.dumps([i for i in dict.fromkeys(json.loads(ids)) if i in getattr(self, "selection", [])])

    def Deselect(self, ids):
        self.selection = [] if ids is None else [i for i in getattr(self, "selection", []) if i not in json.loads(ids)]

    def TabBuildJson(self, slot):
        self.tab_read = slot
        return json.dumps([{"unit": 31, "type": "peewee_unit_id", "x": 12.5, "z": 20.0, "placed_at": 64000}])

    def MouseJson(self):
        return json.dumps({"x": 0.75, "y": 0.5, "pane": 1, "map": [22.5, 48.0], "over_hud": False, "aiming": True, "unit": self.__dict__.get("mouse_unit")})

    def SplitAlive(self, token):
        return bool(self.split) and self.split[0] == token

    def PaneLook(self, token, pane, look):
        self._pane(token, pane).update(json.loads(look))

    def PaneFit(self, token, pane, min_x, min_z, max_x, max_z):
        self._pane(token, pane).update({"x": (min_x + max_x) / 2, "z": (min_z + max_z) / 2})

    def PaneJson(self, token, pane):
        return json.dumps(self._pane(token, pane))

    def Action(self, owner, name, args):
        self.Demand("actions")
        self.actions.append((name, json.loads(args)))
        return True

    def Sound(self, kind, a, x, z):
        self.sounds.append((kind, a))

    def SoundUnit(self, kind, a, unit):
        self.sounds.append((kind, a, unit))

    def SoundNames(self):
        return json.dumps(self.sound_names)
