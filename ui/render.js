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
      if (style === 'small') {
        return h('div', { key: node.wid, className: 'button proleak-small', onMouseDown: click }, p.label);
      }
      var gameName = { standard: 'StandardMenuButton', emphasized: 'EmphasizedMenuButton', text: 'TextMenuButton' }[style];
      var Game = registry[gameName];
      if (typeof Game === 'function') {
        return h(Game, { key: node.wid, name: node.wid, displayName: p.label, behavior: click, disabled: !!p.disabled });
      }
      return h('div', { key: node.wid, className: 'proleak-button proleak-' + style, onClick: click }, p.label);
    }

    // A labelled control, laid out like a row of the game's options screen: the subtitle sits
    // under the label, the help in the game's "?" tooltip beside it, opening below the icon when
    // the top of the page would cut it.
    function field(node, control) {
      return h('li', { key: node.wid, className: 'proleak-field' },
        h('div', { className: 'description' }, String((node.props || {}).label || '')),
        h('div', { className: 'value' }, control));
    }

    function text(key, fallback) {
      return typeof registry.loc === 'function' ? registry.loc(key, fallback) : fallback;
    }

    function build(node) {
      if (!node) { return null; }
      var p = node.props || {};
      var kids = function () { return (node.children || []).map(build); };
      switch (node.type) {
        case 'column': return h('div', { key: node.wid, className: 'proleak-column' }, kids());
        case 'row': return h('div', { key: node.wid, className: 'proleak-row' }, kids());
        case 'group': return h('li', { key: node.wid, className: 'proleak-group' }, kids());
        case 'text': return h('p', { key: node.wid, className: 'proleak-text' }, String(p.text));
        case 'heading': return h('h1', { key: node.wid, className: 'proleak-heading' }, String(p.text));
        case 'image': return h('img', { key: node.wid, className: 'proleak-image', src: p.src });
        case 'button': return button(node);
        case 'toggle':
          return field(node, h('div', { className: 'toggle-button button',
            onMouseDown: function () { event(node.wid, 'change', !p.value); } }, p.value ? text('on', 'On') : text('off', 'Off')));
        case 'choice': {
          var options = p.options || [];
          var at = Math.max(0, options.indexOf(p.value));
          return field(node, h('div', { className: 'toggle-button button',
            onMouseDown: function (ev) {
              if (options.length === 0) { return; }
              var back = ev && ev.nativeEvent && ev.nativeEvent.which === 3;
              event(node.wid, 'change', options[(at + (back ? options.length - 1 : 1)) % options.length]);
            } }, String(options.length ? options[at] : '')));
        }
        case 'slider': {
          var step = Number(p.step) || 1;
          var value = Number(p.value) || 0;
          var decimals = (String(step).split('.')[1] || '').length;   // 0.7 + 0.1 lands on 0.8
          var to = function (v) {
            v = Number(v.toFixed(decimals));
            v = Math.min(Number(p.max), Math.max(Number(p.min), v));
            if (v !== value) { event(node.wid, 'change', v); }
          };
          return field(node, h('div', { className: 'proleak-stepper' },
            h('div', { className: 'button proleak-step-down', onMouseDown: function () { to(value - step); } }, '-'),
            h('div', { className: 'proleak-step-value' }, String(value)),
            h('div', { className: 'button proleak-step-up', onMouseDown: function () { to(value + step); } }, '+')));
        }
        case 'color': {
          var send = function (v) {
            v = String(v || '').trim().toLowerCase();
            if (v.charAt(0) !== '#') { v = '#' + v; }
            if (/^#[0-9a-f]{6}$/.test(v)) { event(node.wid, 'change', v); }
          };
          return field(node, h('div', { className: 'proleak-color' },
            h('div', { className: 'proleak-color-preview', style: { background: p.value } }),
            h('input', { type: 'text', className: 'proleak-input proleak-color-hex', defaultValue: p.value, key: p.value,
              onBlur: function (ev) { send(ev.target.value); },
              onKeyDown: function (ev) { if (ev.keyCode === 13) { send(ev.target.value); } } }),
            h('div', { className: 'proleak-palette' }, (p.palette || []).map(function (c) {
              return h('div', { key: c, className: 'proleak-swatch' + (c === p.value ? ' selected' : ''), style: { background: c },
                onMouseDown: function () { send(c); } });
            }))));
        }
        case 'input':
          return field(node, h('input', { type: 'text', className: 'proleak-input', defaultValue: p.value,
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

    // The game frame around the page shows its title. A page that is one tab bar fills the frame,
    // its bar staying put while the open tab's content scrolls.
    return h('ul', { className: 'options-container proleak-page' }, build(pg.tree));
  }

  return { page: page };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakRender; }
