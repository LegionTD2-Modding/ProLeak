// Raw HTML panels and plugin scripts. These can change anything visual; the approved list reviews them.
var ProLeakPanels = (function () {
  'use strict';
  var panels = {};
  var scripts = {};
  var corners = {
    'top-left': 'left:2%;top:8%', 'top-right': 'right:2%;top:8%', 'bottom-left': 'left:2%;bottom:12%',
    'bottom-right': 'right:2%;bottom:12%', 'center': 'left:35%;top:30%',
  };

  function set(m, send) {
    remove(m.id);
    var div = document.createElement('div');
    div.className = 'proleak-panel';
    div.setAttribute('style', 'position:absolute;z-index:40;' + (corners[m.anchor] || corners['top-right']));
    div.innerHTML = (m.css ? '<style>' + m.css + '</style>' : '') + m.html;
    div.addEventListener('click', function (ev) {
      var el = ev.target;
      while (el && el !== div && !(el.dataset && el.dataset.proleakEvt)) { el = el.parentNode; }
      if (el && el !== div) { send({ op: 'js', id: m.id, evt: el.dataset.proleakEvt, data: el.dataset.value || null }); }
    });
    document.body.appendChild(div);
    panels[m.id] = div;
  }

  function remove(id) {
    var div = panels[id];
    if (div && div.parentNode) { div.parentNode.removeChild(div); }
    delete panels[id];
  }

  function loadScript(m, send) {
    unloadScript(m.id);
    var entry = { handlers: {}, unload: [] };
    scripts[m.id] = entry;
    var api = {
      send: function (evt, data) { send({ op: 'js', id: m.id, evt: evt, data: data }); },
      on: function (evt, fn) { entry.handlers[evt] = fn; },
      onUnload: function (fn) { entry.unload.push(fn); },
      React: typeof React !== 'undefined' ? React : null,
      globalState: typeof globalState !== 'undefined' ? globalState : null,
    };
    try {
      /* eslint-disable no-new-func */
      new Function('api', m.src)(api);
    } catch (e) {
      send({ op: 'js', id: m.id, evt: 'error', data: String(e) });
    }
  }

  function deliver(id, evt, data) {
    var entry = scripts[id];
    var fn = entry && entry.handlers[evt];
    if (fn) { fn(data); }
  }

  function unloadScript(id) {
    var entry = scripts[id];
    if (!entry) { return; }
    delete scripts[id];
    entry.unload.forEach(function (fn) { try { fn(); } catch (e) { /* plugin teardown failed */ } });
  }

  return { set: set, remove: remove, deliver: deliver, loadScript: loadScript, unloadScript: unloadScript };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakPanels; }
