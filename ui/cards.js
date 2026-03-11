// The game modes' cards on the game's Solo & Co-op screen, after the game's own: each a card as
// the game's (BillboardMenuButton), with its hover glow turned to the mode's hue, its tooltip below
// its description as the PvE card's, and a link under it that opens the mode's information as the
// Ranked FAQ does. The screen keeps the game's layout while the cards fit in one row; past that,
// the cards shrink into rows set apart for the links, and the rows scroll.
var ProLeakCards = (function () {
  'use strict';
  // The game's hover glow (billboardMain.webm) is cyan; a mode's hue rotates it from there.
  var GlowHue = 180;
  var DefaultHue = 275;
  // The hover's lit bottom edge (btf.css: .billboard.button:hover).
  var HoverEdge = [54, 89, 102];
  var StyleId = 'proleak-card-hues';
  // The tooltip's offset from the cursor, and its gap from the screen's edge when it flips.
  var TipOffset = [18, 22];
  var TipEdge = 8;

  function escapeHtml(text) {
    return String(text).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
  }

  function lines(text) { return escapeHtml(text).replace(/\r?\n/g, '<br>'); }

  function hueOf(card) {
    var h = Number(card.hue);
    return card.hue === null || card.hue === undefined || !isFinite(h) ? DefaultHue : ((Math.round(h) % 360) + 360) % 360;
  }

  // RGB rotated round the colour wheel by `deg`, its lightness and saturation kept.
  function rotate(rgb, deg) {
    var r = rgb[0] / 255, g = rgb[1] / 255, b = rgb[2] / 255;
    var max = Math.max(r, g, b), min = Math.min(r, g, b), l = (max + min) / 2, d = max - min;
    var s = d === 0 ? 0 : d / (1 - Math.abs(2 * l - 1));
    var h = d === 0 ? 0 : max === r ? ((g - b) / d) % 6 : max === g ? (b - r) / d + 2 : (r - g) / d + 4;
    h = (((h * 60 + deg) % 360) + 360) % 360;
    var c = (1 - Math.abs(2 * l - 1)) * s, x = c * (1 - Math.abs((h / 60) % 2 - 1)), m = l - c / 2;
    var parts = h < 60 ? [c, x, 0] : h < 120 ? [x, c, 0] : h < 180 ? [0, c, x] : h < 240 ? [0, x, c] : h < 300 ? [x, 0, c] : [c, 0, x];
    return parts.map(function (v) { return Math.round((v + m) * 255); });
  }

  // The style rules for the hues in use: the glow video rotated, the hover's edge with it.
  function hueRules(cards) {
    var seen = {};
    return cards.map(hueOf).filter(function (h) { return seen[h] ? false : (seen[h] = true); }).map(function (h) {
      var turn = h - GlowHue, edge = rotate(HoverEdge, turn).join(',');
      return '.proleak-hue-' + h + ' .billboard-video-bg{-webkit-filter:hue-rotate(' + turn + 'deg);filter:hue-rotate(' + turn + 'deg)}'
        + '.billboard.button.proleak-hue-' + h + ':hover:not(.disabled),.billboard.button.proleak-hue-' + h + '.active'
        + '{background:linear-gradient(180deg,rgba(14,22,27,1) 0%,rgba(14,22,27,1) 78%,rgba(' + edge + ',1) 100%)}';
    }).join('\n');
  }

  function applyHues(doc, cards) {
    var style = doc.getElementById(StyleId);
    if (!style) {
      style = doc.createElement('style');
      style.id = StyleId;
      (doc.head || doc.body).appendChild(style);
    }
    style.textContent = hueRules(cards);
  }

  // A mode's information as the game's FAQ popups lay it out: its title, then paragraphs (split on
  // blank lines), a paragraph whose lines start with "- " a list.
  function infoPopup(React, card) {
    var blocks = String(card.info_popup || '').split(/\r?\n\s*\r?\n/).filter(function (b) { return b.trim().length > 0; });
    var body = blocks.map(function (block, i) {
      var rows = block.split(/\r?\n/);
      if (rows.every(function (r) { return /^\s*- /.test(r); })) {
        return React.createElement('ul', { key: i }, rows.map(function (r, j) {
          return React.createElement('li', { key: j }, r.replace(/^\s*- /, ''));
        }));
      }
      return React.createElement('div', { key: i, style: { marginBottom: '24px' } }, rows.join(' '));
    });
    return React.createElement('div', { id: 'ProLeakModeInfo', className: 'faq-container' },
      React.createElement('div', { className: 'content' },
        React.createElement('div', { className: 'left' },
          [React.createElement('div', { key: 'title', className: 'title category' }, card.info || card.title)].concat(body))));
  }

  // A card's description: its subtitle, which shows the tooltip below it on hover as the game's
  // PvE card does (config.js). The subtitle has a box of its own, which a smaller card cuts at its
  // foot; the tooltip lies outside it, so nothing around the tooltip cuts it.
  function items(cards, play, showInfo) {
    return cards.map(function (c, i) {
      var item = {
        key: 'proleak-mode-' + i, menuId: 'proleak-mode-' + i, name: 'proleak-mode', proleak: true,
        displayName: escapeHtml(c.title), description: escapeHtml(c.subtitle), image: c.image, content: null, disabled: false,
        disabledTooltip: '', tip: c.tooltip ? lines(c.tooltip) : '',
        extraClasses: 'proleak-card proleak-card-' + i + ' proleak-hue-' + hueOf(c),
        behavior: function () { play(c); },
      };
      if (c.info) {
        item.attachedLinkText = String(c.info);
        item.attachedLinkAction = function () { showInfo(c); };
      }
      return item;
    });
  }

  // The game's card items for the modes' cards.
  function cardAt(node, stop) {
    for (; node && node !== stop; node = node.parentNode) {
      var m = typeof node.className === 'string' ? /(?:^| )proleak-card-(\d+)(?: |$)/.exec(node.className) : null;
      if (m) { return Number(m[1]); }
    }
    return -1;
  }

  // How many smaller cards one row holds on a `w` by `h` screen.
  function tipPlace(x, y, w, h, vw, vh) {
    var left = x + TipOffset[0] + w > vw - TipEdge ? x - TipOffset[0] - w : x + TipOffset[0];
    var top = y + TipOffset[1] + h > vh - TipEdge ? y - TipOffset[1] - h : y + TipOffset[1];
    return { left: Math.max(TipEdge, left), top: Math.max(TipEdge, top) };
  }

  // The game's card menu (BillboardMenu) for a screen holding ProLeak's cards: its regular layout
  // whatever the count (the game's own picks other layouts by how many cards it holds), wide as the
  // game's own cards alone would make it. Past one row of cards at the game's size, the cards
  // shrink into balanced rows set apart for the links under the cards; past two rows, the rows
  // scroll (a scrolling list would clip the tooltip below a card of the last row, so two rows do
  // not).
  // `game()` gives the game's BillboardMenuButton, StandardMenuButton and its word for Back.
  function menuClass(React, gameMenu, game) {
    return React.createClass({
      getInitialState: function () { return { rows: false, count: 0 }; },
      componentDidMount: function () { this.measure(); },
      componentDidUpdate: function () { this.measure(); },
      measure: function () {
        var list = this.refs.list;
        if (!list || !list.children || list.children.length === 0) { return; }
        var count = list.children.length;
        if (this.state.rows) {
          if (this.state.count !== count) { this.setState({ rows: false, count: count }); }
          return;
        }
        if (list.children[count - 1].offsetTop > list.children[0].offsetTop) { this.setState({ rows: true, count: count }); }
      },
      moveTip: function (e) {
        var tip = this.refs.tip;
        if (!tip) { return; }
        var n = cardAt(e.target, this.refs.list);
        var item = n < 0 ? null : (this.props.items || []).filter(function (i) { return i && i.menuId === 'proleak-mode-' + n; })[0];
        if (!item || !item.tip) {
          tip.style.display = 'none';
          return;
        }
        if (tip.innerHTML !== item.tip) { tip.innerHTML = item.tip; }
        tip.style.display = 'block';
        var at = tipPlace(e.clientX, e.clientY, tip.offsetWidth, tip.offsetHeight, window.innerWidth, window.innerHeight);
        tip.style.left = at.left + 'px';
        tip.style.top = at.top + 'px';
      },
      hideTip: function () {
        if (this.refs.tip) { this.refs.tip.style.display = 'none'; }
      },
      render: function () {
        var all = this.props.items || [];
        var buttons = game();
        if (!all.some(function (i) { return i && i.proleak; })) { return React.createElement(gameMenu, this.props); }
        var own = all.filter(function (i) { return i && !i.proleak; }).length;
        return React.createElement('div', { className: 'centered-text overlay' },
          React.createElement('div', { className: 'centered-text-wrapper' },
            React.createElement('div', { className: 'billboards' + (own <= 4 ? ' wide' : '') },
              React.createElement('ul', { ref: 'list', className: 'regular-billboards' + (this.state.rows ? ' proleak-card-rows' : ''),
                style: { width: 'auto', margin: 'auto' }, onMouseMove: this.moveTip, onMouseLeave: this.hideTip },
              all.map(function (item) {
                if (!item) { return null; }
                return React.createElement(buttons.BillboardMenuButton, {
                  key: item.menuId, name: item.name, displayName: item.displayName != null ? item.displayName : item.name,
                  description: item.description, behavior: item.behavior, disabled: item.disabled, highlighted: item.highlighted,
                  disabledTooltip: item.disabledTooltip, image: item.image, mouseoverImage: item.mouseoverImage,
                  mouseoverVideo: item.mouseoverVideo, inverted: item.inverted, tooltip: item.tooltip, tooltipTitle: item.tooltipTitle,
                  greenTooltip: item.greenTooltip, greenTooltipTitle: item.greenTooltipTitle, yellowTooltip: item.yellowTooltip,
                  yellowTooltipTitle: item.yellowTooltipTitle, redTooltip: item.redTooltip, redTooltipTitle: item.redTooltipTitle,
                  attachedIcons: item.attachedIcons, descriptionClass: item.descriptionClass, attachedLinkText: item.attachedLinkText,
                  attachedLinkAction: item.attachedLinkAction, widthOverride: '', extraClasses: item.extraClasses, isNew: item.isNew,
                });
              })),
              React.createElement('div', { ref: 'tip', className: 'proleak-card-tip', style: { display: 'none' } }),
              React.createElement('div', { className: 'confirmation-buttons' },
                !this.props.disableBackButton && React.createElement(buttons.StandardMenuButton, {
                  name: buttons.back, displayName: buttons.back, behavior: function () { engine.trigger('escape'); },
                })))));
      },
    });
  }

  var api = { items: items, hueRules: hueRules, applyHues: applyHues, infoPopup: infoPopup, menuClass: menuClass, rotate: rotate,
    cardAt: cardAt, tipPlace: tipPlace, DefaultHue: DefaultHue };
  if (typeof module !== 'undefined' && module.exports) { module.exports = api; }
  return api;
}());
