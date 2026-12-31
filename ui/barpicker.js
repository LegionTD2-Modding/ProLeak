// The fighters that can take a place of the bottom bar, in debug mode. A right click on one of the
// bar's fighters asks ProLeak for them (bar.open), and they show over the bar, a row a tier and a
// column a legion, drawn by the game's own button view: its tooltip and its extended text under
// Ctrl are the bar's own. The tooltip's texts come from ProLeak the first time the mouse is on a
// fighter (bar.tip). A click on a fighter puts it in the place (bar.pick). Those already on the bar
// are greyed out, and a click on them does nothing. A right click, or a click elsewhere, closes the
// list. A right click ProLeak has no fighters for goes on to the game, which pings.
var ProLeakBarPicker = (function () {
  'use strict';
  var Id = 'core/bar';
  var ListId = 'proleak-bar-picker';
  // The bar's places, which are its buttons' action ids.
  var Places = 6;
  // The list's buttons take action ids far over the game's own (its highest is 35).
  var FirstAction = 1000;
  // A place of the list, in rem (.slot in proleak.css).
  var SlotRem = 3;
  // The room between the bar's fighters and the list, in px at UI scale 1: it clears the bar's frame.
  var Gap = 36;
  // How long after a click closed the list the same click may not open it again, in ms.
  var Same = 100;

  function create(doc, win, engine, send) {
    var on = false;
    var place = 0;        // the place the list is open for, 0 when closed
    var units = [];
    var legions = [];     // the columns, in order
    var tips = {};        // unit -> its tooltip's texts
    var hovered = -1;
    var box = null;
    var closedFor = 0;    // the place of a list this very click closed

    var ping = win.bindings && win.bindings.rightClickAction;
    if (typeof ping === 'function') {
      win.bindings.rightClickAction = function (action) {
        if (!on || !(action >= 1 && action <= Places)) { return ping(action); }
        if (closedFor === action) {
          closedFor = 0;
          return undefined;
        }
        return send({ op: 'bar.open', id: Id, place: action });
      };
    }

    function inside(node) {
      for (var n = node; n; n = n.parentNode) {
        if (n === box) { return true; }
      }
      return false;
    }

    function taken(unit) {
      return units.some(function (u) { return u.unit === unit && u.taken; });
    }

    function unitAt(node) {
      for (var n = node; n && n !== box; n = n.parentNode) {
        var unit = n.getAttribute ? n.getAttribute('data-unit') : null;
        if (unit) { return unit; }
      }
      return null;
    }

    doc.addEventListener('mousedown', function (e) {
      if (!box || inside(e.target)) { return; }
      closedFor = place;
      win.setTimeout(function () { closedFor = 0; }, Same);
      close();
    }, true);

    engine.on('enableActionTooltip', function (action, enabled) {
      var i = action - FirstAction;
      if (!box || !(i >= 0 && i < units.length)) { return; }
      if (!enabled) {
        if (hovered === i) { hovered = -1; }
        return;
      }
      if (hovered === i) { return; }
      hovered = i;
      if (!tips[units[i].unit]) { send({ op: 'bar.tip', id: Id, place: place, unit: units[i].unit }); }
    });

    // A row a tier and a column a legion, as wide as its most fighters of one tier: a fighter stands
    // under its legion's icon. Those already on the bar are greyed out.
    function draw() {
      var h = win.React.createElement;
      var rows = [];
      var held = {};      // row -> legion -> its fighters' buttons
      var widths = {};
      units.forEach(function (u, i) {
        if (rows.indexOf(u.row) < 0) { rows.push(u.row); }
        var row = held[u.row] = held[u.row] || {};
        var cells = row[u.legion] = row[u.legion] || [];
        cells.push(slot(u, i));
        widths[u.legion] = Math.max(widths[u.legion] || 1, cells.length);
      });
      function apart(l) { return widths[l.legion] > 1 ? ' apart' : ''; }
      var shown = legions.filter(function (l) { return widths[l.legion]; });
      var head = h('div', { key: 'legions', className: 'row' }, [h('div', { key: 'tier', className: 'tier' })].concat(shown.map(function (l) {
        return h('div', { key: l.legion, className: 'legion' + apart(l), style: { width: widths[l.legion] * SlotRem + 'rem' } },
          h('img', { src: 'hud/img/' + l.image }));
      })));
      win.ReactDOM.render(h('div', {}, [head].concat(rows.map(function (r) {
        var cells = [h('div', { key: 'tier', className: 'tier' }, h('img', { src: 'hud/img/small-icons/tier_' + (r + 1) + '.png' }))];
        shown.forEach(function (l) {
          var own = held[r][l.legion] || [];
          if (widths[l.legion] === 1) {
            cells.push(own[0] || h('div', { key: l.legion, className: 'slot' }));
            return;
          }
          cells.push(h('div', { key: l.legion, className: 'row' + apart(l), style: { width: widths[l.legion] * SlotRem + 'rem' } }, own));
        });
        return h('div', { key: r, className: 'row' }, cells);
      }))), box);
    }

    function slot(u, i) {
      var h = win.React.createElement;
      var tip = tips[u.unit];
      return h('div', { key: u.unit, className: 'slot', 'data-unit': u.unit }, h(win.Action, {
        actionId: FirstAction + i, index: 1, show: true, image: u.image, role: u.role, grayedOut: !!u.taken, hideTooltip: !tip,
        header: tip ? tip.header : '', subheader: tip ? tip.subheader : '', description: tip ? tip.description : '',
        longDescription: tip ? tip.long_description : '',
      }));
    }

    // The list stands over the bar's fighters, from the bar's left edge.
    function placeBox(bar) {
      var holder = bar.parentNode;
      var scale = typeof win.getUiScale === 'function' ? win.getUiScale() : 1;
      var within = holder.getBoundingClientRect();
      var first = bar.querySelector('.Action img.icon') || bar;
      box.style.left = Math.round(bar.getBoundingClientRect().left - within.left) + 'px';
      box.style.bottom = Math.round(within.bottom - first.getBoundingClientRect().top + Gap * scale) + 'px';
      holder.appendChild(box);
    }

    function unitsSet(m) {
      close();
      if (!Array.isArray(m.units)) {
        if (ping) { ping(m.place); }
        return;
      }
      var bar = doc.getElementById('DashboardWindow');
      if (!on || !bar || !bar.parentNode || m.units.length === 0) { return; }
      place = m.place;
      units = m.units;
      legions = m.legions || [];
      tips = {};
      box = doc.createElement('div');
      box.id = ListId;
      // The game's button would send its press as an action of its own.
      box.addEventListener('mousedown', pressed, true);
      box.addEventListener('mouseup', function (e) { e.stopPropagation(); }, true);
      placeBox(bar);
      draw();
    }

    function pressed(e) {
      e.stopPropagation();
      var unit = unitAt(e.target);
      if (e.button === 0 && (!unit || taken(unit))) { return; }
      if (e.button === 0) { send({ op: 'bar.pick', id: Id, place: place, unit: unit }); }
      close();
    }

    function tipSet(m) {
      if (!box || m.place !== place) { return; }
      tips[m.unit] = m;
      draw();
      // The tooltip is drawn hidden: it opens as if the mouse came now, if it is still there.
      if (hovered >= 0 && units[hovered].unit === m.unit) { engine.trigger('enableActionTooltip', FirstAction + hovered, true); }
    }

    function close() {
      if (!box) { return; }
      var gone = box;
      var count = units.length;
      if (hovered >= 0) { engine.trigger('enableActionTooltip', FirstAction + hovered, false); }
      box = null;
      place = 0;
      units = [];
      tips = {};
      hovered = -1;
      win.ReactDOM.unmountComponentAtNode(gone);
      if (gone.parentNode) { gone.parentNode.removeChild(gone); }
      // Ctrl still reaches the last tooltip shown: the buttons gone no longer answer.
      for (var i = 0; i < count; i++) {
        ['enableActionTooltip', 'showExtendedActionTooltip'].forEach(function (name) {
          if (win.bindings[name]) { win.bindings[name][FirstAction + i] = undefined; }
        });
      }
    }

    function debugSet(enabled) {
      on = enabled;
      if (!on) { close(); }
    }

    return { debug: debugSet, units: unitsSet, tip: tipSet, close: close };
  }

  return { create: create };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakBarPicker; }
