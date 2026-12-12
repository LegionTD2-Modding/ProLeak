"""Raw access to the game, for what the event API does not cover.

`patch` needs the `actions` capability, so it works on local servers only, and refuses the
types of ProLeak and its mod loader. `type` hands out raw game classes and also works on local
servers only.
Names follow the game and change between game versions.
"""
from __future__ import annotations

import importlib
from collections.abc import Callable

from . import _runtime
from .errors import mapped


class Patch:
    """A Harmony patch owned by the plugin. Removed on unload or with [remove][proleak.advanced.Patch.remove]."""

    __slots__ = ("_token",)

    def __init__(self, token):
        self._token = token

    def remove(self) -> None:
        """Remove the patch now."""
        if self._token is not None:
            _runtime.bridge().Release(self._token)
            self._token = None


def patch(target: str, pre: Callable | None = None, post: Callable | None = None) -> Patch:
    """Patch `"Namespace.Type:Method"` with a Python prefix and/or postfix.

    `pre(instance, args)` may return False to skip the original. `post(instance, args,
    result)` sees the return value.

    Args:
        target: The game method, as `"Namespace.Type:Method"`.
        pre: Runs before the method as `pre(instance, args)`. Returning False skips the method.
            None: no prefix.
        post: Runs after the method as `post(instance, args, result)`. None: no postfix.

    Example:
        from proleak import advanced, log

        def hiring(instance, args):
            log.debug(f"TryHireUnit{tuple(args)}")

        hook = advanced.patch("Assets.Api.HudApi:TryHireUnit", pre=hiring)
        ...
        # Or leave it to the plugin's unload.
        hook.remove()
    """
    _runtime.require_main("advanced.patch")
    owner = _runtime.owner_of(pre or post)
    with mapped():
        return Patch(_runtime.bridge().AdvancedPatch(owner, str(target), pre, post))


def type(name: str) -> object: # noqa: A001
    """The .NET class `name` (for example `"Assets.Api.UnitApi"`), to call game APIs directly.

    It works on local servers only and raises `NotAllowedHere` elsewhere.

    Args:
        name: The class's full .NET name, such as `"Assets.Api.UnitApi"`.

    Example:
        from proleak import advanced, errors

        SfxApi = advanced.type("Assets.Api.SfxApi")
        with errors.mapped():
            SfxApi.PlayUISound("goodjob")
    """
    _runtime.require_main("advanced.type")
    owner = _runtime.owner_of()
    with mapped():
        full = str(_runtime.bridge().AdvancedType(owner, str(name)))
    import clr  # noqa: F401  (core module: allowed; loads pythonnet's namespace importer)
    namespace, _, cls = full.rpartition(".")
    obj = importlib.import_module(namespace)
    for part in cls.split("+"):
        obj = getattr(obj, part)
    return obj
