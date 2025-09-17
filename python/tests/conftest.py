import pytest

from proleak import _runtime
from tests.fakes import FakeBridge

_BRIDGE = FakeBridge()
# The product installs once at startup, on the main thread; so do the tests.
_runtime.install(_BRIDGE, route_stdio=False)


@pytest.fixture
def bridge():
    from proleak import _mods
    _BRIDGE.__init__()
    _mods._pending.clear()
    return _BRIDGE
