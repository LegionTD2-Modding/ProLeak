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
  // The cards one row holds at the game's size: each is 13vw wide with 1vw of margin either side.
  var RowCards = 6;
  // A smaller card in rows: 14vh wide with 1vw of margin either side (proleak.css).
  var RowCard = [0.14, 0.02];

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
  function description(c) {
    var text = '<span class="proleak-card-subtitle">' + escapeHtml(c.subtitle) + '</span>';
    if (!c.tooltip) { return text; }
    return '<span class="simple-tooltip tab-tooltip-below" style="cursor: help;">' + text
      + '<span class="tooltiptext wider">' + lines(c.tooltip) + '</span></span>';
  }

  // The game's card items for the modes' cards.
  function items(cards, play, showInfo) {
    return cards.map(function (c, i) {
      var item = {
        key: 'proleak-mode-' + i, menuId: 'proleak-mode-' + i, name: 'proleak-mode', proleak: true,
        displayName: escapeHtml(c.title), description: description(c), image: c.image, content: null, disabled: false,
        disabledTooltip: '', extraClasses: 'proleak-card proleak-card-' + i + ' proleak-hue-' + hueOf(c),
        behavior: function () { play(c); },
      };
      if (c.info) {
        item.attachedLinkText = String(c.info);
        item.attachedLinkAction = function () { showInfo(c); };
      }
      return item;
    });
  }

  // The rows `count` cards take past one row at the game's size: as many as RowCards to a row
  // needs, the cards spread evenly over them (the first rows hold the extra one).
  function rowsFor(count) {
    var rows = Math.ceil(count / RowCards);
    return { rows: rows, perRow: Math.ceil(count / rows) };
  }

  // The list's width in pixels for `perRow` smaller cards on a `w` by `h` screen (a pixel spare
  // for each card's rounding).
  function rowWidth(perRow, w, h) {
    return Math.ceil(perRow * (RowCard[0] * h + RowCard[1] * w + 1));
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
      render: function () {
        var all = this.props.items || [];
        var buttons = game();
        if (!all.some(function (i) { return i && i.proleak; })) { return React.createElement(gameMenu, this.props); }
        var own = all.filter(function (i) { return i && !i.proleak; }).length;
        var count = all.filter(function (i) { return i; }).length;
        var rows = count > RowCards ? rowsFor(count) : null;
        var scroll = rows !== null && rows.rows > 2;
        var style = rows === null ? { width: 'auto', margin: 'auto' }
          : { width: rowWidth(rows.perRow, window.innerWidth, window.innerHeight) + 'px', margin: 'auto' };
        return React.createElement('div', { className: 'centered-text overlay' },
          React.createElement('div', { className: 'centered-text-wrapper' },
            React.createElement('div', { className: 'billboards' + (own <= 4 ? ' wide' : '') },
              React.createElement('ul', { className: 'regular-billboards' + (rows ? ' proleak-card-rows' : '') + (scroll ? ' proleak-card-scroll' : ''),
                style: style },
              all.filter(function (item) { return item; }).map(function (item, at) {
                // In rows, a card in the right half of its row opens its tooltip leftwards: the
                // tooltip is wider than a card, and a scrolling list cuts what passes its right edge.
                var extra = item.extraClasses || '';
                if (rows && at % rows.perRow >= rows.perRow / 2) { extra += ' proleak-tip-left'; }
                return React.createElement(buttons.BillboardMenuButton, {
                  key: item.menuId, name: item.name, displayName: item.displayName != null ? item.displayName : item.name,
                  description: item.description, behavior: item.behavior, disabled: item.disabled, highlighted: item.highlighted,
                  disabledTooltip: item.disabledTooltip, image: item.image, mouseoverImage: item.mouseoverImage,
                  mouseoverVideo: item.mouseoverVideo, inverted: item.inverted, tooltip: item.tooltip, tooltipTitle: item.tooltipTitle,
                  greenTooltip: item.greenTooltip, greenTooltipTitle: item.greenTooltipTitle, yellowTooltip: item.yellowTooltip,
                  yellowTooltipTitle: item.yellowTooltipTitle, redTooltip: item.redTooltip, redTooltipTitle: item.redTooltipTitle,
                  attachedIcons: item.attachedIcons, descriptionClass: item.descriptionClass, attachedLinkText: item.attachedLinkText,
                  attachedLinkAction: item.attachedLinkAction, widthOverride: '', extraClasses: extra, isNew: item.isNew,
                });
              })),
              React.createElement('div', { className: 'confirmation-buttons' },
                !this.props.disableBackButton && React.createElement(buttons.StandardMenuButton, {
                  name: buttons.back, displayName: buttons.back, behavior: function () { engine.trigger('escape'); },
                })))));
      },
    });
  }

  var api = { items: items, hueRules: hueRules, applyHues: applyHues, infoPopup: infoPopup, menuClass: menuClass, rotate: rotate,
    rowsFor: rowsFor, rowWidth: rowWidth, DefaultHue: DefaultHue, RowCards: RowCards };
  if (typeof module !== 'undefined' && module.exports) { module.exports = api; }
  return api;
}());
