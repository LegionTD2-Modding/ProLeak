// Turns a ProLeak widget tree into React elements, using the game's components when present.
var ProLeakRender = (function () {
  'use strict';

  function page(pg, send, React, registry) {
    var h = React.createElement;
    pg.tabs = pg.tabs || {};

    function event(wid, kind, value) {
      var msg = { op: 'event', page: pg.id, wid: wid, kind: kind };
      if (value !== undefined) { msg.value = value; }
      send(msg);
    }

    function button(node) {
      var p = node.props || {};
      var click = function () { event(node.wid, 'click'); };
      var style = p.style || 'standard';
      var gameName = { standard: 'StandardMenuButton', emphasized: 'EmphasizedMenuButton', text: 'TextMenuButton' }[style];
      var Game = registry[gameName];
      if (typeof Game === 'function') {
        return h(Game, { key: node.wid, name: node.wid, displayName: p.label, behavior: click, disabled: !!p.disabled });
      }
      return h('div', { key: node.wid, className: 'proleak-button proleak-' + style, onClick: click }, p.label);
    }

    function build(node) {
      if (!node) { return null; }
      var p = node.props || {};
      var kids = function () { return (node.children || []).map(build); };
      switch (node.type) {
        case 'column': return h('div', { key: node.wid, className: 'proleak-column' }, kids());
        case 'row': return h('div', { key: node.wid, className: 'proleak-row' }, kids());
        case 'text': return h('div', { key: node.wid, className: 'proleak-text' }, String(p.text));
        case 'heading': return h('div', { key: node.wid, className: 'proleak-heading' }, String(p.text));
        case 'image': return h('img', { key: node.wid, className: 'proleak-image', src: p.src });
        case 'button': return button(node);
        case 'toggle':
          return h('label', { key: node.wid, className: 'proleak-toggle' },
            h('input', { type: 'checkbox', checked: !!p.value,
              onChange: function (ev) { event(node.wid, 'change', !!ev.target.checked); } }), ' ', p.label);
        case 'slider':
          return h('label', { key: node.wid, className: 'proleak-slider' }, p.label, ' ',
            h('input', { type: 'range', min: p.min, max: p.max, step: p.step || 1, value: p.value,
              onChange: function (ev) { event(node.wid, 'change', Number(ev.target.value)); } }), ' ', String(p.value));
        case 'choice':
          return h('label', { key: node.wid, className: 'proleak-choice' }, p.label, ' ',
            h('select', { value: p.value, onChange: function (ev) { event(node.wid, 'change', ev.target.value); } },
              (p.options || []).map(function (o) { return h('option', { key: o, value: o }, o); })));
        case 'input':
          return h('label', { key: node.wid, className: 'proleak-input' }, p.label, ' ',
            h('input', { type: 'text', defaultValue: p.value,
              onBlur: function (ev) { event(node.wid, 'change', ev.target.value); },
              onKeyDown: function (ev) { if (ev.keyCode === 13) { event(node.wid, 'change', ev.target.value); } } }));
        case 'table':
          return h('table', { key: node.wid, className: 'proleak-table' },
            h('thead', null, h('tr', null, (p.headers || []).map(function (c, i) { return h('th', { key: i }, String(c)); }))),
            h('tbody', null, (p.rows || []).map(function (r, i) {
              return h('tr', { key: i }, r.map(function (c, j) { return h('td', { key: j }, String(c)); }));
            })));
        case 'tabs': {
          var tabs = node.children || [];
          var active = pg.tabs[node.wid] || 0;
          if (active >= tabs.length) { active = 0; }
          var head = tabs.map(function (t, i) {
            return h('div', { key: t.wid, 'data-tab': i, className: 'proleak-tab' + (i === active ? ' active' : ''),
              onClick: function () { pg.tabs[node.wid] = i; if (pg.redraw) { pg.redraw(); } } }, (t.props || {}).label);
          });
          var body = tabs[active] ? (tabs[active].children || []).map(build) : [];
          return h('div', { key: node.wid, className: 'proleak-tabs' }, h('div', { className: 'proleak-tabbar' }, head),
            h('div', { className: 'proleak-tabbody' }, body));
        }
        default:
          return h('div', { key: node.wid, className: 'proleak-error' }, 'unknown widget ' + node.type);
      }
    }

    return h('div', { className: 'proleak-page' },
      h('div', { className: 'proleak-title' }, pg.title), build(pg.tree));
  }

  return { page: page };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakRender; }
