// ProLeak's side of the game page: talks to C#, adds menu entries, shows pages and popups.
(function () {
  'use strict';
  var P = window.ProLeak = { menus: { main: [], game: [] }, pages: {}, open: null, view: '', panels: {}, scripts: {} };
  var root = null;

  function send(msg) {
    try { engine.call('ProLeakCall', JSON.stringify(msg)); } catch (e) { /* binding not ready */ }
  }

  function registry() {
    return {
      StandardMenuButton: window.StandardMenuButton,
      EmphasizedMenuButton: window.EmphasizedMenuButton,
      TextMenuButton: window.TextMenuButton,
    };
  }

  function gameItem(menu, it) {
    return {
      after: it.after, before: it.before,
      item: {
        key: 'proleak-' + it.id, menuId: 'proleak-' + it.id, name: 'proleak:' + it.id,
        displayName: it.label, huge: !!it.huge, disabled: false, videobg: false,
        smallText: it.badge ? React.createElement('span', { className: 'smallText label' }, it.badge) : undefined,
        behavior: function () { send({ op: 'menu.click', id: it.id }); },
      },
    };
  }

  function wrap(fnName, menu) {
    var original = window[fnName];
    if (typeof original !== 'function') { return; }
    window[fnName] = function () {
      var items = original.apply(this, arguments);
      try { return ProLeakMenu.splice(items, P.menus[menu].map(function (it) { return gameItem(menu, it); })); }
      catch (e) { return items; }
    };
  }

  function refreshMenu(menu) {
    if ((menu === 'main' && P.view === 'launcher') || (menu === 'game' && P.view === 'gamemenu')) {
      engine.trigger('loadView', P.view);
    }
  }

  function draw() {
    if (!P.open || !P.pages[P.open]) { return; }
    if (!root) {
      root = document.createElement('div');
      root.id = 'proleak-root';
      document.body.appendChild(root);
    }
    var pg = P.pages[P.open];
    pg.redraw = draw;
    root.style.display = 'block';
    ReactDOM.render(ProLeakRender.page(pg, send, React, registry()), root);
  }

  function close() {
    if (!P.open) { return; }
    var id = P.open;
    P.open = null;
    if (root) { ReactDOM.unmountComponentAtNode(root); root.style.display = 'none'; }
    send({ op: 'page.closed', page: id });
  }

  function findNode(node, wid) {
    if (!node) { return null; }
    if (node.wid === wid) { return node; }
    var kids = node.children || [];
    for (var i = 0; i < kids.length; i++) {
      var f = findNode(kids[i], wid);
      if (f) { return f; }
    }
    return null;
  }

  var ops = {
    'menu.add': function (m) { P.menus[m.menu].push(m.item); refreshMenu(m.menu); },
    'menu.remove': function (m) {
      P.menus[m.menu] = P.menus[m.menu].filter(function (it) { return it.id !== m.id; });
      refreshMenu(m.menu);
    },
    'page.set': function (m) {
      var old = P.pages[m.id];
      P.pages[m.id] = { id: m.id, title: m.title, tree: m.tree, tabs: old ? old.tabs : {} };
      if (P.open === m.id) { draw(); }
    },
    'page.open': function (m) { engine.trigger('loadView', 'proleak:' + m.id); },
    'page.remove': function (m) {
      delete P.pages[m.id];
      if (P.open === m.id) { close(); engine.trigger('loadView', 'launcher'); }
    },
    'widget.update': function (m) {
      var pg = P.pages[m.page];
      var node = pg && findNode(pg.tree, m.wid);
      if (!node) { return; }
      for (var k in m.props) { if (Object.prototype.hasOwnProperty.call(m.props, k)) { node.props[k] = m.props[k]; } }
      if (P.open === m.page) { draw(); }
    },
    'popup': function (m) {
      var items = (m.buttons || ['OK']).map(function (label, i) {
        return { key: 'proleak-' + i, menuId: 'proleak-' + i, displayName: label, behavior: function () {
          P.popup = null;
          engine.trigger('hidePopup');
          send({ op: 'popup.result', id: m.id, index: i });
        } };
      });
      P.popup = m.id;
      engine.trigger('loadPopupExplicit', m.title, m.text, null, items, false, false, null);
    },
    'popup.remove': function (m) {
      if (P.popup !== m.id) { return; }
      P.popup = null;
      engine.trigger('hidePopup');
    },
    'toast': function (m) { engine.trigger('displayClientNotification', m.header, m.text, m.seconds); },
    'panel.set': function (m) { ProLeakPanels.set(m, send); },
    'panel.remove': function (m) { ProLeakPanels.remove(m.id); },
    'panel.send': function (m) { ProLeakPanels.deliver(m.id, m.evt, m.data); },
    'script.load': function (m) { ProLeakPanels.loadScript(m, send); },
    'script.unload': function (m) { ProLeakPanels.unloadScript(m.id); },
  };

  engine.on('proleak', function (json) {
    var m;
    try { m = JSON.parse(json); } catch (e) { return; }
    var fn = ops[m.op];
    if (fn) { try { fn(m); } catch (e) { console.log('ProLeak UI: ' + m.op + ': ' + e); } }
  });

  engine.on('loadView', function (v) {
    v = String(v).toLowerCase();
    P.view = v;
    if (v.indexOf('proleak:') === 0) {
      var id = v.substring('proleak:'.length);
      var match = Object.keys(P.pages).filter(function (k) { return k.toLowerCase() === id; })[0];
      if (match) { P.open = match; draw(); }
    } else {
      close();
    }
  });

  wrap('getLauncherMenu', 'main');
  wrap('getInGameMenu', 'game');
  send({ op: 'ready' });
}());
