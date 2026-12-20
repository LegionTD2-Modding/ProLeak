// Turns a ProLeak widget tree into React elements, using the game's components when present.
var ProLeakRender = (function () {
  'use strict';

  // The room a fit list leaves free under its page links, in pixels.
  var FitSpare = 12;

  // How many page numbers a list's page links show: with more pages, the first, the last, the one
  // shown and its neighbours, dots (null) for the pages between.
  var PagerSlots = 7;

  // How many units a recording's build line and its opening line (after its label) show before
  // their dots: what one line of the game's match history holds.
  var BuildLine = 13;
  var OpeningLine = 11;

  // The width of a dropdown without a label whose longest text is `chars` long: the text, and the
  // room for its arrow on both sides so the text sits in the middle.
  function dropdownWidth(chars) { return (Math.ceil(chars * 0.6 * 10) / 10 + 3.2) + 'em'; }

  // A recording's units box: how many icons a row, and its width for `n` of them (each icon 36px
  // and 2px apart, 6px of padding and a border each side).
  var UnitsAcross = 10;
  function unitsWidth(n) { return Math.min(Math.max(1, n), UnitsAcross) * 38 + 14; }
  function unitsHeight(n) { return Math.ceil(Math.max(1, n) / UnitsAcross) * 38 + 14; }

  // Over the dots, the units box (`height` tall) opens below them, or above when the tab would cut
  // it below; it runs left from the dots.
  function placeUnits(dots, height) {
    if (!dots || !dots.getBoundingClientRect) { return; }
    var view = clipper(dots);
    var bottom = view ? view.getBoundingClientRect().bottom : (window.innerHeight || 1e9);
    dots.classList.toggle('proleak-match-more-up', dots.getBoundingClientRect().bottom + height + 4 > bottom);
  }

  // The page numbers (from 0) and dots a list's page links show for `page` of `pages`: always
  // PagerSlots of them once there are that many pages, so the links keep their width.
  function pagerSlots(page, pages) {
    var all = [], i;
    if (pages <= PagerSlots) {
      for (i = 0; i < pages; i++) { all.push(i); }
      return all;
    }
    var edge = PagerSlots - 2;
    if (page < edge - 1) {
      for (i = 0; i < edge; i++) { all.push(i); }
      return all.concat([null, pages - 1]);
    }
    if (page > pages - edge) {
      all = [0, null];
      for (i = pages - edge; i < pages; i++) { all.push(i); }
      return all;
    }
    return [0, null, page - 1, page, page + 1, null, pages - 1];
  }

  // Whether a page's tree is one tab bar: the builder's column holding only its tabs.
  function onlyTabs(tree) {
    if (!tree) { return false; }
    if (tree.type === 'tabs') { return true; }
    return tree.type === 'column' && (tree.children || []).length === 1 && tree.children[0].type === 'tabs';
  }

  // Whether a "?" box's tooltip opens below its icon: when the space above the icon, inside the
  // part of the page that scrolls, is shorter than the tooltip.
  function helpBelow(iconTop, viewTop, tipHeight) { return iconTop - viewTop < tipHeight; }

  // The nearest box around an element that clips what overflows it (the page's scrolling part).
  function clipper(el) {
    for (var p = el.parentElement; p; p = p.parentElement) {
      var style = window.getComputedStyle ? window.getComputedStyle(p) : null;
      if (style && /(auto|scroll|hidden)/.test(style.overflowY + style.overflow)) { return p; }
    }
    return null;
  }

  // How far left (in px, 0 or less) a tooltip opening at the left of its box moves so its right
  // edge stays inside the part of the page that shows; never past that part's left edge.
  function tipShift(boxLeft, tipWidth, viewLeft, viewRight) {
    var over = boxLeft + tipWidth - viewRight;
    if (over <= 0) { return 0; }
    return -Math.min(over, Math.max(0, boxLeft - viewLeft));
  }

  // On hover, every tooltip of a page keeps whole inside the part of the page that shows: it opens
  // below its box (the game's tab-tooltip-below) when above it would be cut by the top, and moves
  // left when it would run past the right edge.
  function placeTip(ev) {
    var box = ev && ev.currentTarget;
    var tip = box && box.querySelector && box.querySelector('.tooltiptext');
    if (!tip) { return; }
    var view = clipper(box);
    var area = view ? view.getBoundingClientRect() : { top: 0, left: 0, right: window.innerWidth || 1e9 };
    var at = box.getBoundingClientRect();
    box.classList.toggle('tab-tooltip-below', helpBelow(at.top, area.top, tip.offsetHeight + 12));
    var shift = tipShift(at.left, tip.offsetWidth, area.left, area.right);
    if (tip.style) { tip.style.left = shift ? shift + 'px' : ''; }
  }

  function page(pg, send, React, registry) {
    // Each build gives the widgets new ids: an element keyed by its widget's id is keyed by the
    // widget's place in the tree instead, so a rebuilt page keeps its elements (an entry's icon
    // is not loaded again, which flickers).
    var keys = {};
    (function walk(node, path) {
      if (!node) { return; }
      if (node.wid) { keys[node.wid] = path; }
      (node.children || []).forEach(function (c, i) { walk(c, path + '/' + (c && c.type) + i); });
    }(pg.tree, 'w'));
    var h = function (type, props) {
      if (props && props.key !== undefined && Object.prototype.hasOwnProperty.call(keys, props.key)) { props.key = keys[props.key]; }
      return React.createElement.apply(React, arguments);
    };
    pg.tabs = pg.tabs || {};
    pg.scroll = pg.scroll || {};
    var tabsSeen = 0;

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
        var tone = { primary: ' em', quiet: ' proleak-quiet', danger: ' proleak-danger', warn: ' proleak-warn', good: ' proleak-good',
          kofi: ' proleak-kofi' }[p.tone] || '';
        // A button with an icon shows it in place of its label, the label its tooltip (none with notip).
        if (p.icon && p.notip) {
          return h('div', { key: node.wid, className: 'button proleak-small proleak-small-icon' + tone, onMouseDown: click },
            h('img', { src: String(p.icon), alt: String(p.label) }));
        }
        if (p.icon) {
          return h('div', { key: node.wid, className: 'button proleak-small proleak-small-icon simple-tooltip' + tone, onMouseDown: click,
            onMouseEnter: placeTip },
          h('img', { src: String(p.icon), alt: '' }), h('span', { className: 'tooltiptext' }, String(p.label)));
        }
        return h('div', { key: node.wid, className: 'button proleak-small' + tone, onMouseDown: click }, p.label);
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
      var p = node.props || {};
      // Without a label (a list's search or filter): the control alone.
      if (!p.label && !p.help && !p.subtitle) {
        return h('li', { key: node.wid, className: 'proleak-field proleak-field-bare' }, h('div', { className: 'value' }, control));
      }
      return h('li', { key: node.wid, className: 'proleak-field' },
        h('div', { className: 'description' }, String(p.label || ''),
          p.help ? h('div', { className: 'simple-tooltip proleak-help', onMouseEnter: placeTip },
            h('img', { src: 'hud/img/small-icons/help.png', style: { width: '16px', marginLeft: '8px' } }),
            h('span', { className: 'tooltiptext' }, String(p.help))) : null,
          p.subtitle ? h('div', { className: 'proleak-subtitle' }, String(p.subtitle)) : null),
        h('div', { className: 'value' }, control));
    }

    function redraw() { if (pg.redraw) { pg.redraw(); } }

    function rightClick(ev) { return !!(ev && ev.nativeEvent && ev.nativeEvent.which === 3); }

    // Right click puts a control back to its default, as in the game's options.
    function resetOnRightClick(node, ev) {
      var p = node.props || {};
      if (!rightClick(ev)) { return false; }
      if (p['default'] !== undefined && p['default'] !== null) { event(node.wid, 'change', p['default']); }
      return true;
    }

    // One open popup (dropdown, color picker) at a time; clicking outside it closes it.
    function popup(wid) { return pg.popup === wid; }
    function openPopup(wid) { pg.popup = wid; redraw(); }
    function closePopup() { pg.popup = null; redraw(); }
    function backer(wid) {
      return h('div', { className: 'hide-popup-backer fixed' + (popup(wid) ? '' : ' hidden'),
        onMouseDown: closePopup });
    }

    // The game's dropdown. With `multi`, items tick in and out and the panel stays open.
    function dropdown(node, multi) {
      var p = node.props || {};
      var options = p.options || [];
      var chosen = multi ? (p.value || []) : [p.value];
      var label = multi ? (chosen.length ? chosen.join(', ') : text('none', 'None')) : String(p.value === undefined ? '' : p.value);
      var pick = function (item) {
        if (!multi) {
          pg.popup = null;
          event(node.wid, 'change', item);
          redraw();
          return;
        }
        var on = chosen.indexOf(item) < 0;
        event(node.wid, 'change', options.filter(function (o) { return o === item ? on : chosen.indexOf(o) >= 0; }));
      };
      // Without a label (a list's filter, the log's levels), as wide as its longest text: the game
      // sizes its dropdowns for its options rows.
      var bare = !p.label && !p.help && !p.subtitle;
      var longest = multi ? options.join(', ').length : Math.max.apply(null, options.map(function (o) { return String(o).length; }).concat([1]));
      return field(node, h('div', { className: 'proleak-dropdown', style: bare ? { width: dropdownWidth(longest) } : undefined },
        backer(node.wid),
        h('div', { className: 'dropdown-button button', onMouseDown: function (ev) {
          if (resetOnRightClick(node, ev)) { return; }
          openPopup(node.wid);
        } },
          h('span', null, label),
          h('span', { className: 'proleak-dropdown-arrow' }, h('img', { src: 'hud/img/small-icons/sort-triangle.png' }))),
        h('div', { className: 'dropdown-panel' + (popup(node.wid) ? '' : ' hidden') },
          options.map(function (item) {
            var on = chosen.indexOf(item) >= 0;
            return h('div', { key: item, className: 'dropdown-item' + (on ? ' selected' : ''),
              onMouseDown: function () { pick(item); } },
              multi ? h('span', { className: 'proleak-tick' }, on ? '\u2713' : '') : null, String(item));
          }))));
    }

    // Unity's names for the keys a browser reports, by key code.
    var KEYS = { 8: 'Backspace', 9: 'Tab', 13: 'Return', 32: 'Space', 33: 'PageUp', 34: 'PageDown', 35: 'End', 36: 'Home',
      37: 'LeftArrow', 38: 'UpArrow', 39: 'RightArrow', 40: 'DownArrow', 45: 'Insert', 46: 'Delete', 186: 'Semicolon',
      187: 'Equals', 188: 'Comma', 189: 'Minus', 190: 'Period', 191: 'Slash', 192: 'BackQuote', 219: 'LeftBracket',
      220: 'Backslash', 221: 'RightBracket', 222: 'Quote' };

    function unityKey(ev) {
      var c = ev.keyCode;
      if (c >= 65 && c <= 90) { return String.fromCharCode(c); }
      if (c >= 48 && c <= 57) { return 'Alpha' + (c - 48); }
      if (c >= 96 && c <= 105) { return 'Keypad' + (c - 96); }
      if (c >= 112 && c <= 123) { return 'F' + (c - 111); }
      if (c === 16) { return ev.location === 2 ? 'RightShift' : 'LeftShift'; }
      if (c === 17) { return ev.location === 2 ? 'RightControl' : 'LeftControl'; }
      if (c === 18) { return ev.location === 2 ? 'RightAlt' : 'LeftAlt'; }
      return KEYS[c] || null;
    }

    // The names the game's hotkey list shows; an empty binding reads None, as the game's do.
    function keyLabel(name) {
      var n = String(name || '');
      if (!n) { return 'None'; }
      if (n.indexOf('Alpha') === 0) { return n.substring(5); }
      var friendly = { UpArrow: 'Up', DownArrow: 'Down', LeftArrow: 'Left', RightArrow: 'Right', LeftBracket: '[', RightBracket: ']',
        Mouse0: 'Left mouse', Mouse1: 'Right mouse', Mouse2: 'Middle mouse', Mouse3: 'Mouse 4', Mouse4: 'Mouse 5', Mouse5: 'Mouse 6',
        Mouse6: 'Mouse 7' };
      return friendly[n] || n;
    }

    // The next key pressed while a binding listens is its new value; Escape cancels.
    pg.keyDown = function (ev) {
      var wid = pg.listening;
      if (!wid) { return; }
      pg.listening = null;
      var name = ev.keyCode === 27 ? null : unityKey(ev);
      if (name) { event(wid, 'change', name); }
      if (ev.preventDefault) { ev.preventDefault(); }
      redraw();
    };
    // A mouse button pressed while a binding listens is its new value too. The game's browser
    // reports a side button as a left one, so the game names the button it holds (key.mouse),
    // with the page's numbers for when it holds none. The press reaches the window before the
    // binding's own, which then does nothing.
    pg.mouseDown = function (ev) {
      var wid = pg.listening;
      if (!wid) { return; }
      pg.listening = null;
      var native = ev.nativeEvent || ev;
      var msg = { op: 'key.mouse', page: pg.id, wid: wid };
      if (typeof native.which === 'number') { msg.which = native.which; }
      if (typeof ev.button === 'number') { msg.button = ev.button; }
      send(msg);
      if (ev.stopPropagation) { ev.stopPropagation(); }
      if (ev.preventDefault) { ev.preventDefault(); }
      redraw();
    };
    if (!pg.keyListener && typeof window !== 'undefined' && window.addEventListener) {
      pg.keyListener = true;
      window.addEventListener('keydown', function (ev) { if (pg.keyDown) { pg.keyDown(ev); } }, true);
      window.addEventListener('mousedown', function (ev) { if (pg.mouseDown) { pg.mouseDown(ev); } }, true);
      window.addEventListener('mousemove', function (ev) { if (pg.dragMove) { pg.dragMove(ev); } });
      window.addEventListener('mouseup', function (ev) { if (pg.dragEnd) { pg.dragEnd(ev); } });
    }

    // Lobby cards drag: a card pressed and moved a few pixels follows the mouse as a copy, and a
    // drop zone that takes its kind lights up under it. Released over one, the zone reports the
    // card's token. Buttons on a card stay clicks.
    function hasClass(el, cls) { return !!el && typeof el.className === 'string' && (' ' + el.className + ' ').indexOf(' ' + cls + ' ') >= 0; }
    function setClass(el, cls, on) {
      if (!el || typeof el.className !== 'string' || hasClass(el, cls) === on) { return; }
      el.className = on ? el.className + ' ' + cls : (' ' + el.className + ' ').replace(' ' + cls + ' ', ' ').trim();
    }
    function onButton(ev) {
      for (var el = ev.target; el && el !== ev.currentTarget; el = el.parentNode) { if (hasClass(el, 'button')) { return true; } }
      return false;
    }
    function dragStart(p, ev) {
      if ((typeof ev.button === 'number' && ev.button !== 0) || onButton(ev)) { return; }
      pg.drag = { card: String(p.drag), kind: String(p.kind || 'player'), x: ev.clientX || 0, y: ev.clientY || 0, el: ev.currentTarget,
        started: false, ghost: null, over: null };
    }
    function dropClasses(p) {
      return p.drop ? ' proleak-drop' + (p.accepts || []).map(function (k) { return ' proleak-drop-' + k; }).join('') : '';
    }
    function dropZone(node, props) {
      var p = node.props || {};
      if (!p.drop) { return; }
      var accepts = p.accepts || [];
      props.onMouseEnter = function (ev) {
        var d = pg.drag;
        if (!d || accepts.indexOf(d.kind) < 0) { return; }
        d.over = { wid: node.wid, el: ev.currentTarget };
        setClass(ev.currentTarget, 'proleak-drop-over', true);
      };
      props.onMouseLeave = function (ev) {
        var d = pg.drag;
        setClass(ev.currentTarget, 'proleak-drop-over', false);
        if (d && d.over && d.over.wid === node.wid) { d.over = null; }
      };
    }
    pg.dragMove = function (ev) {
      var d = pg.drag;
      if (!d) { return; }
      if (!d.started) {
        if (Math.abs((ev.clientX || 0) - d.x) + Math.abs((ev.clientY || 0) - d.y) < 6) { return; }
        d.started = true;
        if (typeof document !== 'undefined' && d.el && d.el.cloneNode) {
          d.ghost = d.el.cloneNode(true);
          d.ghost.className = 'proleak-member proleak-drag-ghost';
          d.ghost.style.width = d.el.offsetWidth + 'px';
          document.body.appendChild(d.ghost);
          setClass(document.body, 'proleak-dragging-' + d.kind, true);
        }
      }
      // The copy sits beside the pointer, so that the zone under the pointer gets the mouse.
      if (d.ghost) {
        d.ghost.style.left = ((ev.clientX || 0) + 14) + 'px';
        d.ghost.style.top = ((ev.clientY || 0) + 14) + 'px';
      }
    };
    pg.dragEnd = function () {
      var d = pg.drag;
      if (!d) { return; }
      pg.drag = null;
      if (d.ghost && d.ghost.parentNode) { d.ghost.parentNode.removeChild(d.ghost); }
      if (typeof document !== 'undefined' && document.body) { setClass(document.body, 'proleak-dragging-' + d.kind, false); }
      if (d.over) { setClass(d.over.el, 'proleak-drop-over', false); }
      if (d.started && d.over) { event(d.over.wid, 'change', d.card); }
    };

    function keyBinding(node) {
      var p = node.props || {};
      var listening = pg.listening === node.wid;
      return field(node, h('div', { className: 'toggle-button button simple-tooltip' + (listening ? ' proleak-listening' : ''),
        onMouseEnter: placeTip,
        onMouseDown: function (ev) {
          if (resetOnRightClick(node, ev)) { return; }
          pg.listening = node.wid;
          redraw();
        } },
        listening ? text('press_a_key', 'Press a key') : keyLabel(p.value),
        h('span', { className: 'tooltiptext proleak-key-tip' },
          text('proleak_key_tip', 'Left-click, then press a key or a mouse button. Escape cancels. Right-click resets.'))));
    }

    function toggle(node) {
      var p = node.props || {};
      return field(node, h('div', { className: 'toggle-button button',
        style: p.value ? {} : { background: '#909090', outline: '1px solid white' },
        onMouseDown: function (ev) {
          if (resetOnRightClick(node, ev)) { return; }
          event(node.wid, 'change', !p.value);
        } }, p.value ? text('on', 'On') : text('off', 'Off')));
    }

    function text(key, fallback) {
      return typeof registry.loc === 'function' ? registry.loc(key, fallback) : fallback;
    }

    // How many rows of a fit list fit its tab: told once for each count, and only fewer than
    // listed (more once, while Python still guesses or in a tab of a new size), so lists of uneven
    // rows settle. An even list
    // makes every row as tall as the tallest it has shown, so its count can grow too.
    pg.fits = pg.fits || {};
    pg.tallest = pg.tallest || {};
    // The size of the tab each list measured in, by name: a list drawn in a tab of another size
    // (the game's resolution changed, even while the page was closed) measures from nothing.
    pg.fitAt = pg.fitAt || {};
    // Each fit list drawn now, by name, to measure again after the window changes size.
    pg.fitted = pg.fitted || {};
    function rowsOf(el, p) {
      // With inner, the rows are the children of the list's one element (the match history's list).
      var list = p.inner && el.children && el.children[0] ? el.children[0] : el;
      return list.children ? Array.prototype.slice.call(list.children) : [];
    }
    function fitted(el, p) {
      pg.fitted[p.name] = { el: el, p: p };
      var body = el.parentNode;
      while (body && !(body.className && String(body.className).split(' ').indexOf('proleak-tabbody') >= 0)) { body = body.parentNode; }
      var rows = rowsOf(el, p);
      if (!body || !rows.length || !body.getBoundingClientRect) { return; }
      var box = body.getBoundingClientRect();
      var size = Math.round(box.width || 0) + 'x' + Math.round(box.height || 0);
      if (pg.fitAt[p.name] !== size) {
        delete pg.fits[p.name];
        delete pg.tallest[p.name];
        rows.forEach(function (r) { if (r.style) { r.style.minHeight = ''; } });
        var fresh = {};
        for (var k in p) { if (Object.prototype.hasOwnProperty.call(p, k)) { fresh[k] = p[k]; } }
        fresh.guess = true;
        p = fresh;
      }
      var rects = rows.map(function (r) { return r.getBoundingClientRect(); });
      var gap = rects.length > 1 ? Math.max(0, rects[1].top - rects[0].bottom) : 0;
      var tallest = Math.max.apply(null, rects.map(function (r) { return r.height; }));
      if (!(tallest > 0)) { return; }
      pg.fitAt[p.name] = size;
      if (p.even) {
        tallest = pg.tallest[p.name] = Math.max(tallest, pg.tallest[p.name] || 0);
        rows.forEach(function (r) {
          if (r.style) { r.style.boxSizing = 'border-box'; r.style.minHeight = tallest + 'px'; }
        });
      }
      var after = 0;
      for (var next = el.nextSibling; next; next = next.nextSibling) {
        if (next.getBoundingClientRect) { after += next.getBoundingClientRect().height; }
      }
      var room = box.bottom - el.getBoundingClientRect().top - after - FitSpare;
      var fit = Math.max(1, Math.floor((room + gap) / (tallest + gap)));
      var listed = Number(p.rows) || 0;
      if (pg.fits[p.name] === fit || fit === listed || (!p.guess && !p.even && fit > listed)) { return; }
      pg.fits[p.name] = fit;
      send({ op: 'fit', page: pg.id, name: String(p.name), rows: fit });
    }

    // The window changed size (the game's resolution): the rows' height and the room change with
    // it, so each list drawn measures again from nothing, and may now hold more rows.
    pg.refit = function () {
      Object.keys(pg.fitted).forEach(function (name) {
        var drawn = pg.fitted[name];
        delete pg.fitAt[name];
        fitted(drawn.el, drawn.p);
      });
    };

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
      var open = function (ev) {
        if (resetOnRightClick(node, ev)) { return; }
        if (popup(node.wid)) { closePopup(); } else { openPopup(node.wid); }
      };
      var line = h('div', { className: 'proleak-color-line' },
        h('div', { className: 'proleak-color-preview', style: { background: shown }, onMouseDown: open }),
        h('div', { className: 'button proleak-small proleak-color-code', onMouseDown: open }, shown));
      if (!popup(node.wid)) { return field(node, h('div', { className: 'proleak-color' }, line)); }
      // The picker floats over the rows below, like the game's tooltips, so the row keeps its height.
      return field(node, h('div', { className: 'proleak-color' }, backer(node.wid), line,
        h('div', { className: 'proleak-color-popup' },
        h('div', { className: 'proleak-sv', style: { background: hueColor } },
          h('div', { className: 'proleak-sv-white' }), h('div', { className: 'proleak-sv-black' }),
          h('div', { className: 'proleak-sv-dot', style: { left: (st.s * 100) + '%', top: ((1 - st.v) * 100) + '%' } }),
          h('div', sv)),
        h('div', { className: 'proleak-hue' },
          h('div', { className: 'proleak-hue-dot', style: { left: (st.h / 3.6) + '%' } }),
          h('div', hue)),
        h('input', { type: 'text', className: 'proleak-input proleak-color-hex', defaultValue: shown, key: shown,
          onBlur: function (ev) { send(ev.target.value); },
          onKeyDown: function (ev) { if (ev.keyCode === 13) { send(ev.target.value); } } }))));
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
      var move = function (ev) {
        var r = ev.currentTarget.getBoundingClientRect();
        var x = clamp01((ev.clientX - r.left) / r.width);
        st.draft = clean(min + Math.round((x * (max - min)) / step) * step);
        redraw();
      };
      var end = function () {
        if (!st.drag) { return; }
        st.drag = false;
        if (st.draft !== (Number(p.value) || 0)) { event(node.wid, 'change', st.draft); }
      };
      var fill = max > min ? ((value - min) / (max - min)) * 100 : 0;
      return field(node, h('div', { className: 'proleak-slider' },
        h('div', { className: 'option-slider-value', onMouseDown: function (ev) { resetOnRightClick(node, ev); } }, String(value)),
        h('div', { className: 'option-slider' },
          h('div', { className: 'rangeSlider rangeSlider__horizontal' },
            h('div', { className: 'rangeSlider__fill rangeSlider__fill__horizontal', style: { width: fill + '%' } }),
            h('div', { className: 'rangeSlider__handle rangeSlider__handle__horizontal', style: { left: 'calc(' + fill + '% - 20px)' } }),
            h('div', { className: 'proleak-track-hit',
              onMouseDown: function (ev) {
                if (resetOnRightClick(node, ev)) { return; }
                st.drag = true;
                move(ev);
              },
              onMouseMove: function (ev) { if (st.drag) { move(ev); } },
              onMouseUp: end,
              onMouseLeave: end })))));
    }

    // The game's match history markup (its profile page), so its own styles apply.
    var RESULTS = { Won: ['victory', 'Victory!'], Lost: ['defeat', 'Defeat!'], Tied: ['tie', 'Tie'] };

    function towers(list) {
      return (list || []).filter(function (t) { return t.icon && t.count > 0; }).map(function (t, i) {
        return h('div', { key: i, className: 'tower' }, h('img', { src: t.icon }),
          h('span', { className: 'count' + (t.count === 1 ? ' one' : '') }, String(t.count)));
      });
    }

    // A line of units kept to one line: past `most`, the first ones, then dots that show them all
    // under the mouse in a box as the replay boards show a lane's fighters: big icons, each with
    // how many on its corner, UnitsAcross a row.
    function unitLine(list, most) {
      var all = towers(list);
      if (all.length <= most) { return all; }
      var units = (list || []).filter(function (t) { return t.icon && t.count > 0; });
      var box = h('div', { className: 'proleak-match-units', style: { width: unitsWidth(units.length) + 'px', height: unitsHeight(units.length) + 'px' } },
        units.map(function (t, i) {
          return h('span', { key: i, className: 'proleak-match-unit' }, h('img', { src: t.icon }),
            t.count > 1 ? h('span', { className: 'proleak-match-unit-count' }, String(t.count)) : null);
        }));
      var enter = function (ev) { placeUnits(ev && ev.currentTarget, unitsHeight(units.length)); };
      return all.slice(0, most - 1).concat([h('div', { key: 'more', className: 'proleak-match-more', onMouseEnter: enter }, '...', box)]);
    }

    function stat(icon, value) {
      return h('span', { className: 'stat' }, h('img', { src: 'hud/img/icons/' + icon + '.png' }), h('span', { style: { color: '#fff' } }, value));
    }

    function match(node, kids) {
      var p = node.props || {};
      var c = p.card;
      var known = RESULTS[p.result];
      var result = known ? h('div', { className: known[0] }, known[1])
        : h('div', { className: 'proleak-match-' + (p.tone || 'neutral') }, String(p.result || ''));
      var legion = c && c.legion_icon ? [h('span', { key: 'l', className: 'label' }, 'Legion: '),
        h('div', { key: 'li', className: 'spell' }, h('img', { src: c.legion_icon }))] : [];
      var spell = c && c.spell_icon ? [h('span', { key: 's', className: 'label' + (legion.length ? ' proleak-match-gap' : '') }, 'Spell: '),
        h('div', { key: 'si', className: 'spell' }, h('img', { src: c.spell_icon }))] : [];
      return h('li', { key: node.wid, className: 'match-history-row proleak-match' },
        h('div', { className: 'proleak-match-game' },
          h('div', { className: 'wave-icon' }, (c && c.wave_icon) || p.wave_icon ? h('img', { src: (c && c.wave_icon) || p.wave_icon })
            : h('div', { className: 'proleak-match-noicon' })),
          h('div', { className: 'vitals' },
            h('div', { className: 'gameresult' }, result, h('span', { className: 'queue' }, String(p.queue || '')),
              p.wave ? h('div', { className: 'game-length' }, 'Wave ' + p.wave) : null,
              h('div', { className: 'game-date' }, String(p.date || '')))),
          // Without a card the stats and build columns stay, empty, so the facts keep their place.
          c ? h('div', { className: 'stats' }, stat('Value', String(c.value)), stat('Worker', String(c.workers)), stat('Income', String(c.income)),
            h('div', { className: 'stat' }, h('img', { src: 'hud/img/icons/LeakRatio.png' }),
              h('span', { style: { color: '#fff' } }, c.leak_first + '/' + c.leak_second))) : h('div', { className: 'stats' }),
          c ? h('div', { className: 'build' },
            h('div', { className: 'build-container' }, unitLine(c.build, BuildLine)),
            c.opening && c.opening.length ? h('div', { className: 'build-container' }, h('span', { className: 'label' }, 'Opening: '),
              unitLine(c.opening, OpeningLine)) : null,
            legion.length || spell.length ? h('div', { className: 'build-container' }, legion.concat(spell)) : null) : h('div', { className: 'build' }),
          h('div', { className: 'proleak-match-facts' }, h('div', null, String(p.place || '')), h('div', null, String(p.size || '')),
            p.note ? h('div', { className: 'proleak-match-' + (p.note_tone || 'neutral') }, String(p.note)) : null)),
        h('div', { className: 'proleak-match-actions' }, kids()));
    }

    // A list's page links: back, the page numbers (the one shown lit) with dots between, on. Always
    // as wide: the arrows keep their place at the first and last page, unseen.
    function pager(node) {
      var p = node.props || {};
      var pages = Math.max(1, Number(p.pages) || 1);
      var at = Math.min(pages - 1, Math.max(0, Number(p.page) || 0));
      var go = function (to) { return function () { event(node.wid, 'change', to); }; };
      var link = function (key, label, to, lit, hidden) {
        return h('div', { key: key, className: 'button proleak-small proleak-pager-link' + (lit ? ' em' : ' proleak-quiet') +
          (hidden ? ' proleak-pager-hidden' : ''), onMouseDown: hidden ? undefined : go(to) }, label);
      };
      var parts = [];
      if (pages > 1) {
        parts.push(link('back', '<', at - 1, false, at === 0));
        pagerSlots(at, pages).forEach(function (i, n) {
          parts.push(i === null ? h('span', { key: 'dots' + n, className: 'proleak-pager-dots' }, '...')
            : link('p' + n, String(i + 1), i, i === at, false));
        });
        parts.push(link('on', '>', at + 1, false, at === pages - 1));
      }
      return h('div', { key: node.wid, className: 'proleak-pager' }, parts);
    }

    function build(node) {
      if (!node) { return null; }
      var p = node.props || {};
      var kids = function () { return (node.children || []).map(build); };
      switch (node.type) {
        case 'column': return h('div', { key: node.wid, className: 'proleak-column' }, kids());
        case 'row': {
          if (p.align === 'split') {
            var all = node.children || [];
            return h('div', { key: node.wid, className: 'proleak-row proleak-row-split' }, all.slice(0, -1).map(build),
              all.length ? h('div', { key: 'last', className: 'proleak-row-last' }, build(all[all.length - 1])) : null);
          }
          return h('div', { key: node.wid, className: 'proleak-row' + (p.align === 'end' ? ' proleak-row-end' : '') }, kids());
        }
        case 'matches': return h('ul', { key: node.wid, className: 'match-history-container proleak-matches' }, kids());
        case 'match': return match(node, kids);
        case 'group': {
          // A short label in the entry's top right corner.
          var corner = p.corner ? h('span', { className: 'proleak-entry-corner' }, String(p.corner)) : null;
          if (p.icon === undefined) { return h('li', { key: node.wid, className: 'proleak-group' }, corner, kids()); }
          // An entry with its icon on the left, framed (empty when it has none, to line up with the rest).
          return h('li', { key: node.wid, className: 'proleak-group proleak-group-with-icon' },
            p.icon ? h('img', { className: 'proleak-entry-icon', src: String(p.icon), alt: '' }) : h('div', { className: 'proleak-entry-icon' }),
            h('div', { className: 'proleak-entry-body' }, kids()), corner);
        }
        // A line in a tone (the log's warnings and errors): its colour.
        case 'text': return h('p', { key: node.wid, className: 'proleak-text' + (p.tone ? ' proleak-tone-' + p.tone : '') }, String(p.text));
        case 'byline':
          return h('p', { key: node.wid, className: 'proleak-byline' },
            h('span', { className: 'proleak-byline-author' }, 'By ' + String(p.author)),
            p.version ? ' ' : null,
            p.version ? h('span', { className: 'proleak-byline-version' }, '(v' + String(p.version) + ')') : null);
        case 'heading':
          return h('h1', { key: node.wid, className: 'proleak-heading' + (p.tag ? ' proleak-heading-tagged' : '') +
            (p.sub ? ' proleak-subheading' : '') },
            p.icon ? h('img', { className: 'proleak-heading-icon', src: String(p.icon), alt: '' }) : null, String(p.text),
            p.badge ? h('span', { className: 'proleak-badge proleak-badge-' + (p.tone || 'neutral') }, String(p.badge)) : null,
            // A second, plain tag at the heading's right end (a plugin not from the registry).
            p.tag ? h('span', { className: 'proleak-badge proleak-badge-neutral proleak-badge-tag' }, String(p.tag)) : null);
        case 'image': return h('img', { key: node.wid, className: 'proleak-image', src: p.src });
        // ProLeak's whole logo, its layers stacked as on the logo tab.
        case 'logo':
          if (typeof ProLeakLogo === 'undefined') { return null; }
          return h('div', { key: node.wid, className: 'proleak-about-logo' }, ProLeakLogo.layers().map(function (l) {
            return h('img', { key: l.part, src: l.src, 'data-part': l.part, className: l.className });
          }));
        case 'button': return button(node);
        case 'toggle': return toggle(node);
        case 'choice': return dropdown(node, false);
        case 'multi': return dropdown(node, true);
        case 'key': return keyBinding(node);
        case 'slider': return slider(node);
        case 'color': return colorPicker(node);
        case 'input':
          return field(node, h('input', { type: 'text', className: 'proleak-input', defaultValue: p.value,
            placeholder: p.placeholder ? text(String(p.placeholder).toLowerCase(), String(p.placeholder)) : undefined,
            onBlur: function (ev) { event(node.wid, 'change', ev.target.value); },
            onKeyDown: function (ev) { if (ev.keyCode === 13) { event(node.wid, 'change', ev.target.value); } } }));
        // A page of a list, as many rows as fit the open tab without scrolling: once drawn, it says
        // how many fit (Python lists that many from then on), from the tallest row, the room from
        // the list's top to the tab's foot, and what stands under the list (its page links).
        case 'fit':
          return h('div', { key: node.wid, className: 'proleak-fit proleak-fit-' + String(p.name),
            ref: function (el) { if (el) { fitted(el, p); } else { delete pg.fitted[p.name]; } } }, kids());
        // The lobby's teams, side by side and as wide as each other.
        case 'teams': return h('div', { key: node.wid, className: 'proleak-teams' }, kids());
        // A team: its title on a banner in its color, how many of its slots are taken, then its slots.
        case 'team':
          return h('div', { key: node.wid, className: 'proleak-team proleak-team-' + String(p.side || 'none') },
            h('div', { className: 'proleak-team-head' },
              h('span', { className: 'proleak-team-title' }, String(p.title)),
              h('span', { className: 'proleak-team-count' }, String(p.count || 0) + ' of ' + String(p.seats || 0))),
            kids());
        // A slot of a team, one height whatever it holds: its occupant, or a tile where the avatar
        // stands (Join or Empty, or a lock), its label, and its buttons in the occupant's column.
        case 'slot': {
          var state = String(p.state || 'empty');
          var slotProps = { key: node.wid, className: 'proleak-slot proleak-slot-' + state + dropClasses(p) };
          dropZone(node, slotProps);
          if (state !== 'empty' && state !== 'locked') { return h('div', slotProps, kids()); }
          var join = state === 'empty' && p.join;
          var joinClick = join ? function () { event(node.wid, 'click'); } : undefined;
          return h('div', slotProps,
            h('div', { className: 'proleak-slot-tile' + (join ? ' proleak-slot-join' : ''), onMouseDown: joinClick },
              state === 'locked' ? h('img', { src: 'hud/img/shop/lock_big.png', alt: '' }) : h('span', { className: 'proleak-slot-plus' }, '+')),
            h('span', { className: 'proleak-slot-label' + (join ? ' proleak-slot-join' : ''), onMouseDown: joinClick },
              state === 'locked' ? 'Locked' : join ? 'Join' : 'Empty'),
            h('div', { className: 'proleak-member-actions' }, kids()));
        }
        // The players with no team: a head with its title, note and buttons, then the players in rows of four.
        case 'pool': {
          var all = node.children || [];
          var heads = all.filter(function (c) { return c.type === 'button'; });
          var members = all.filter(function (c) { return c.type !== 'button'; });
          var poolProps = { key: node.wid, className: 'proleak-pool' + dropClasses(p) };
          dropZone(node, poolProps);
          return h('div', poolProps,
            h('div', { className: 'proleak-pool-head' },
              h('span', { className: 'proleak-pool-title' }, String(p.title)),
              h('span', { className: 'proleak-pool-note' }, String(p.note || '')),
              heads.length ? h('div', { className: 'proleak-pool-actions' }, heads.map(build)) : null),
            p.empty ? h('div', { className: 'proleak-pool-empty' }, 'Nobody is waiting.')
              : h('div', { className: 'proleak-pool-grid' }, members.map(function (c) {
                return h('div', { key: c.wid, className: 'proleak-pool-cell' }, build(c));
              })));
        }
        // A lobby player on one line: avatar, name and tags over their state, then a column of
        // buttons as wide with none, so that each button stands at the same place on every card.
        // A card with a drag token follows the mouse onto a slot that takes it.
        case 'member':
          return h('div', { key: node.wid, className: 'proleak-member' + (p.drag ? ' proleak-draggable' : ''),
            onMouseDown: p.drag ? function (ev) { dragStart(p, ev); } : undefined },
            h('img', { className: 'proleak-member-avatar', src: String(p.icon), alt: '' }),
            h('div', { className: 'proleak-member-body' },
              h('div', { className: 'proleak-member-line' },
                h('span', { className: 'proleak-member-name' }, String(p.name))),
              h('div', { className: 'proleak-member-meta' },
                h('span', { className: 'proleak-member-state proleak-badge-' + String(p.tone || 'neutral') }, String(p.state)),
                (p.tags || []).map(function (t) {
                  return h('span', { key: t, className: 'proleak-member-tag proleak-member-tag-' + String(t).toLowerCase() }, String(t));
                }))),
            h('div', { className: 'proleak-member-actions' }, kids()));
        // The lobby chat: its last lines, kept scrolled to the newest, and a field that sends its
        // text on Enter and empties itself.
        case 'chat':
          return h('div', { key: node.wid, className: 'proleak-chat' },
            h('div', { className: 'proleak-chat-lines', ref: function (el) { if (el) { el.scrollTop = el.scrollHeight; } } },
              (p.lines || []).length ? p.lines.map(function (l, i) {
                return h('div', { key: i, className: 'proleak-chat-line' + (l.me ? ' proleak-chat-mine' : '') },
                  h('span', { className: 'proleak-chat-name' }, String(l.name) + ':'), ' ', h('span', { className: 'proleak-chat-text' }, String(l.text)));
              }) : h('div', { className: 'proleak-chat-empty' }, 'No messages yet.')),
            h('input', { type: 'text', className: 'proleak-input proleak-chat-input', maxLength: p.most || undefined,
              placeholder: p.placeholder ? String(p.placeholder) : undefined,
              onKeyDown: function (ev) {
                if (ev.keyCode !== 13) { return; }
                var said = String(ev.target.value || '');
                ev.target.value = '';
                if (said.trim()) { event(node.wid, 'change', said); }
              } }));
        // The line over a list: its search, page links, filter and buttons.
        case 'bar': return h('li', { key: node.wid, className: 'proleak-bar' }, kids());
        // The game's "?" alone, beside a button, its text the tooltip.
        case 'hint':
          return h('div', { key: node.wid, className: 'simple-tooltip proleak-help proleak-hint', onMouseEnter: placeTip },
            h('img', { src: 'hud/img/small-icons/help.png', style: { width: '16px' } }),
            h('span', { className: 'tooltiptext' }, String(p.text)));
        // The part of a tab that scrolls on its own (the log): it stays at its end while it is
        // there, so new lines show, and where it was put otherwise.
        case 'scroll': {
          var spot = 'scroll:' + (keys[node.wid] || node.wid);
          return h('li', { key: node.wid, className: 'proleak-scroll',
            onScroll: function (ev) {
              var t = ev.target;
              pg.scroll[spot] = t.scrollTop + t.clientHeight >= t.scrollHeight - 4 ? 'end' : t.scrollTop;
            },
            ref: function (el) {
              if (!el) { return; }
              var at = pg.scroll[spot];
              el.scrollTop = at === undefined || at === 'end' ? el.scrollHeight : at;
            } }, kids());
        }
        case 'pager': return pager(node);
        case 'table':
          return h('table', { key: node.wid, className: 'proleak-table' },
            h('thead', null, h('tr', null, (p.headers || []).map(function (c, i) { return h('th', { key: i }, String(c)); }))),
            h('tbody', null, (p.rows || []).map(function (r, i) {
              return h('tr', { key: i }, r.map(function (c, j) { return h('td', { key: j }, String(c)); }));
            })));
        case 'tabs': {
          var tabs = node.children || [];
          // Kept by the tabs' place on the page and the chosen label: a rebuilt page has new widget ids.
          var labels = tabs.map(function (t) { return (t.props || {}).label || ''; });
          var key = 'tabs' + (tabsSeen++);
          // An unavailable tab never opens: asked for, the first one that can opens instead.
          var open = function (i) { return i >= 0 && !(tabs[i].props || {}).unavailable; };
          var active = labels.indexOf(pg.tabs[key]);
          for (var first = 0; !open(active) && first < tabs.length; first++) { if (open(first)) { active = first; } }
          active = Math.max(0, active);
          var head = tabs.map(function (t, i) {
            var props = { key: t.wid, 'data-tab': i, className: 'proleak-tab' + (i === active ? ' active' : ''),
              onClick: function () { pg.tabs[key] = labels[i]; if (pg.redraw) { pg.redraw(); } } };
            // An unavailable tab is greyed out, its reason its tooltip.
            if ((t.props || {}).unavailable) {
              return h('div', { key: t.wid, 'data-tab': i, className: 'proleak-tab proleak-tab-unavailable simple-tooltip', onMouseEnter: placeTip },
                labels[i], h('span', { className: 'tooltiptext' }, String(t.props.unavailable)));
            }
            // A logo tab is ProLeak's logo, at the right end of the bar, its label its tooltip.
            if ((t.props || {}).logo && typeof ProLeakLogo !== 'undefined') {
              props.className += ' proleak-tab-logo';
              props.title = labels[i];
              return h('div', props, h('div', { className: 'proleak-tab-logo-box' }, ProLeakLogo.layers().map(function (l) {
                return h('img', { key: l.part, src: l.src, 'data-part': l.part, className: l.className });
              })));
            }
            return h('div', props, labels[i]);
          });
          var body = tabs[active] ? (tabs[active].children || []).map(build) : [];
          // A tab with a list paged to fit never scrolls; one with a part that scrolls on its own
          // gives that part the rest of its height.
          var holds = function (type) { return tabs[active] && (tabs[active].children || []).some(function (c) { return c && c.type === type; }); };
          var fits = holds('fit');
          var fills = holds('scroll');
          // A rebuilt page keeps each tab's scroll: the menu rebuilds on every change it shows.
          var at = key + '/' + labels[active];
          var scroll = {
            key: at, className: 'proleak-tabbody' + (fills ? ' proleak-tabbody-fill' : fits ? ' proleak-tabbody-fit' : ' scrollable'),
            onScroll: function (ev) { pg.scroll[at] = ev.target.scrollTop; },
            ref: function (el) { if (el && pg.scroll[at]) { el.scrollTop = pg.scroll[at]; } },
          };
          return h('div', { key: key, className: 'proleak-tabs' }, h('div', { className: 'proleak-tabbar' }, head),
            h('div', scroll, body));
        }
        default:
          return h('div', { key: node.wid, className: 'proleak-error' }, 'unknown widget ' + node.type);
      }
    }

    // The game frame around the page shows its title. A page that is one tab bar fills the frame,
    // its bar staying put while the open tab's content scrolls.
    return h('ul', { className: 'options-container proleak-page' + (onlyTabs(pg.tree) ? ' proleak-page-tabbed' : '') }, build(pg.tree));
  }

  return { page: page, helpBelow: helpBelow, tipShift: tipShift, placeTip: placeTip, pagerSlots: pagerSlots, placeUnits: placeUnits };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakRender; }
