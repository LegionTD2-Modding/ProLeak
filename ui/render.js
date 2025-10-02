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
        h('div', { className: 'description' }, String((node.props || {}).label || ''),
          (node.props || {}).hint ? h('div', { className: 'proleak-hint' }, String(node.props.hint)) : null),
        h('div', { className: 'value' }, control));
    }

    function text(key, fallback) {
      return typeof registry.loc === 'function' ? registry.loc(key, fallback) : fallback;
    }

    // A color as hue (0-360) with saturation and value (0-1).
    function toHsv(hex) {
      var n = parseInt(String(hex).slice(1), 16) || 0;
      var r = (n >> 16 & 255) / 255, g = (n >> 8 & 255) / 255, b = (n & 255) / 255;
      var max = Math.max(r, g, b), min = Math.min(r, g, b), d = max - min, hue = 0;
      if (d > 0) {
        if (max === r) { hue = 60 * (((g - b) / d) % 6); }
        else if (max === g) { hue = 60 * ((b - r) / d + 2); }
        else { hue = 60 * ((r - g) / d + 4); }
      }
      return { h: (hue + 360) % 360, s: max === 0 ? 0 : d / max, v: max };
    }

    function toHex(c) {
      var f = function (k) {
        var x = (k + c.h / 60) % 6;
        return c.v - c.v * c.s * Math.max(0, Math.min(x, 4 - x, 1));
      };
      return '#' + [f(5), f(3), f(1)].map(function (x) {
        var t = Math.round(x * 255).toString(16);
        return t.length < 2 ? '0' + t : t;
      }).join('');
    }

    function clamp01(x) { return Math.max(0, Math.min(1, x)); }

    // The plane and the hue strip preview locally while the mouse is down and send once on release,
    // so a drag does not save the setting on every move.
    function colorPicker(node) {
      var p = node.props || {};
      pg.colors = pg.colors || {};
      var st = pg.colors[node.wid] = pg.colors[node.wid] || {};
      if (st.value !== p.value && !st.drag) {
        var hsv = toHsv(p.value);
        st.value = p.value;
        st.h = hsv.s > 0 ? hsv.h : (st.h || 0);
        st.s = hsv.s;
        st.v = hsv.v;
      }
      var shown = toHex(st);
      var send = function (v) {
        v = String(v || '').trim().toLowerCase();
        if (v.charAt(0) !== '#') { v = '#' + v; }
        if (/^#[0-9a-f]{6}$/.test(v)) { event(node.wid, 'change', v); }
      };
      var redraw = function () { if (pg.redraw) { pg.redraw(); } };
      var track = function (part) {
        var move = function (ev) {
          var r = ev.currentTarget.getBoundingClientRect();
          var x = clamp01((ev.clientX - r.left) / r.width);
          var y = clamp01((ev.clientY - r.top) / r.height);
          if (part === 'sv') { st.s = x; st.v = 1 - y; } else { st.h = Math.min(359.999, x * 360); }
          redraw();
        };
        var end = function () {
          if (st.drag !== part) { return; }
          st.drag = null;
          send(toHex(st));
        };
        return {
          onMouseDown: function (ev) { st.drag = part; move(ev); },
          onMouseMove: function (ev) { if (st.drag === part) { move(ev); } },
          onMouseUp: end,
          onMouseLeave: end,
        };
      };
      var hueColor = toHex({ h: st.h, s: 1, v: 1 });
      var sv = track('sv');
      var hue = track('hue');
      sv.className = 'proleak-sv-hit';
      hue.className = 'proleak-hue-hit';
      var toggle = function () { st.open = !st.open; redraw(); };
      var line = h('div', { className: 'proleak-color-line' },
        h('div', { className: 'proleak-color-preview', style: { background: shown }, onMouseDown: toggle }),
        h('div', { className: 'button proleak-small proleak-color-code', onMouseDown: toggle }, shown));
      if (!st.open) { return field(node, line); }
      return field(node, h('div', { className: 'proleak-color' }, line,
        h('div', { className: 'proleak-sv', style: { background: hueColor } },
          h('div', { className: 'proleak-sv-white' }), h('div', { className: 'proleak-sv-black' }),
          h('div', { className: 'proleak-sv-dot', style: { left: (st.s * 100) + '%', top: ((1 - st.v) * 100) + '%' } }),
          h('div', sv)),
        h('div', { className: 'proleak-hue' },
          h('div', { className: 'proleak-hue-dot', style: { left: (st.h / 3.6) + '%' } }),
          h('div', hue)),
        h('input', { type: 'text', className: 'proleak-input proleak-color-hex', defaultValue: shown, key: shown,
          onBlur: function (ev) { send(ev.target.value); },
          onKeyDown: function (ev) { if (ev.keyCode === 13) { send(ev.target.value); } } })));
    }

    // The game's slider: the value, and a track with a round handle to drag. The track previews
    // while the mouse is down and sends once on release, snapped to the step.
    function slider(node) {
      var p = node.props || {};
      var min = Number(p.min), max = Number(p.max);
      var step = Number(p.step) || 1;
      var decimals = (String(step).split('.')[1] || '').length;   // 0.7 + 0.1 lands on 0.8
      pg.sliders = pg.sliders || {};
      var st = pg.sliders[node.wid] = pg.sliders[node.wid] || {};
      var value = st.drag ? st.draft : (Number(p.value) || 0);
      var clean = function (v) {
        v = Number(v.toFixed(decimals));
        return Math.min(max, Math.max(min, v));
      };
      var to = function (v) {
        v = clean(v);
        if (v !== (Number(p.value) || 0)) { event(node.wid, 'change', v); }
      };
      var move = function (ev) {
        var r = ev.currentTarget.getBoundingClientRect();
        var x = clamp01((ev.clientX - r.left) / r.width);
        st.draft = clean(min + Math.round((x * (max - min)) / step) * step);
        if (pg.redraw) { pg.redraw(); }
      };
      var end = function () {
        if (!st.drag) { return; }
        st.drag = false;
        to(st.draft);
      };
      var fill = max > min ? ((value - min) / (max - min)) * 100 : 0;
      return field(node, h('div', { className: 'proleak-slider' },
        h('div', { className: 'proleak-stepper' },
          h('div', { className: 'button proleak-step-down', onMouseDown: function () { to(value - step); } }, '-'),
          h('div', { className: 'proleak-step-value' }, String(value)),
          h('div', { className: 'button proleak-step-up', onMouseDown: function () { to(value + step); } }, '+')),
        h('div', { className: 'proleak-track' },
          h('div', { className: 'proleak-track-fill', style: { width: fill + '%' } }),
          h('div', { className: 'proleak-track-hit',
            onMouseDown: function (ev) { st.drag = true; move(ev); },
            onMouseMove: function (ev) { if (st.drag) { move(ev); } },
            onMouseUp: end,
            onMouseLeave: end }))));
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
        case 'heading':
          return h('h1', { key: node.wid, className: 'proleak-heading' }, String(p.text),
            p.badge ? h('span', { className: 'proleak-badge proleak-badge-' + (p.tone || 'neutral') }, String(p.badge)) : null);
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
        case 'slider': return slider(node);
        case 'color': return colorPicker(node);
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
