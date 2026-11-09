// Goes to a place in the game's menus at once, as the player's clicks would: a view, then one of
// its tabs (by the number the game gives it or by the name in the game's menu items), then for the
// Codex a unit's page. The tab is picked once the game has drawn the view's tabs. Opening the
// Codex's Units tab in a game makes the game load the view again on a default unit, so the unit
// is asked for again each time the Codex shows another, for a short while.
var ProLeakNavigate = (function () {
  'use strict';
  // How long a unit asked for keeps being asked for while the Codex shows another.
  var Wait = 2000;

  // win: the game's page; engine: its event hub; redraw: a ProLeakRedraw; now: the clock.
  function create(win, engine, redraw, now) {
    var clock = now || function () { return Date.now(); };
    var tabs = null;        // the drawn tab menu's items
    var pending = null;     // { view, tab, unit, until }

    function tabId(items, tab) {
      if (typeof tab === 'number') { return tab; }
      var wanted = String(tab).toLowerCase();
      var found = (items || []).filter(function (it) { return it && String(it.name).toLowerCase() === wanted; })[0];
      return found ? found.menuId : null;
    }

    function fetchUnit() {
      if (pending && pending.unit && clock() < pending.until) { engine.call('OnFetchCodexInfoForUnit', pending.unit); }
    }

    // The view's tabs are drawn: pick the tab asked for, then ask for the unit.
    function drawn(view) {
      if (view) { tabs = view.props && view.props.items; }
      if (!pending || !view) { return; }
      if (!win.globalState || win.globalState.currentView !== pending.view) { return; }
      if (pending.tab !== null) {
        var id = tabId(tabs, pending.tab);
        pending.tab = null;
        if (id !== null) { engine.trigger('selectSubmenu', id); }
      }
      if (!pending.asked) {
        pending.asked = true;
        fetchUnit();
      }
    }

    if (redraw) { redraw.after(['TabbedMenu'], drawn); }

    // The Codex shows a unit: another than the one asked for is asked for again.
    engine.on('refreshCodexSelectedUnit', function (data) {
      if (!pending || !pending.unit) { return; }
      if (clock() >= pending.until || (data && data.unitType === pending.unit)) {
        pending.unit = null;
        return;
      }
      fetchUnit();
    });

    function go(m) {
      pending = { view: m.view, tab: m.tab === undefined ? null : m.tab, unit: m.unit || null, until: clock() + Wait };
      if (!win.globalState || win.globalState.currentView !== m.view) {
        engine.trigger('loadView', m.view);
        return;
      }
      // Already there: the tab menu drawn before answers at once.
      drawn({ props: { items: tabs } });
    }

    return { go: go, tabId: tabId };
  }

  return { create: create, Wait: Wait };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakNavigate; }
