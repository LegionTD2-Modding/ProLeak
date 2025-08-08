import logging

from proleak import _runtime, log


def test_log_attributes_to_the_current_owner(bridge):
    _runtime.invoke("p.a", 50, lambda: log.warning("careful"))
    assert bridge.logs[-1] == ("p.a", "warning", "careful")


def test_bound_logger(bridge):
    log.Logger("p.b").error("bad")
    assert bridge.logs[-1] == ("p.b", "error", "bad")


def test_stream_splits_lines_and_attributes(bridge):
    stream = log._Stream("info")
    _runtime.invoke("p.a", 50, lambda: stream.write("one\ntwo\npartial"))
    assert bridge.logs[-2:] == [("p.a", "info", "one"), ("p.a", "info", "two")]
    stream.write(" end\n")
    assert bridge.logs[-1] == ("python", "info", "partial end")


def test_logging_module_routes_by_plugin_module_name(bridge):
    _runtime._module_owner["proleak_plugins.p_c"] = "p.c"
    handler = log._Handler()
    record = logging.LogRecord("proleak_plugins.p_c.main", logging.INFO, __file__, 1, "via logging", None, None)
    handler.emit(record)
    assert bridge.logs[-1] == ("p.c", "info", "via logging")
