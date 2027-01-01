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
  // The most rows a settings window shows without scrolling.
  var MostRows = 14;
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

  // The game's card items for the modes' cards. A card the lobby cannot play is greyed with the
  // reason as its tooltip; when members lack the mode's plugin, its link asks them to install it.
  function items(cards, play, showInfo, askInstall) {
    return cards.map(function (c, i) {
      var lobby = c.card || {};
      var off = lobby.enabled === false;
      var item = {
        key: 'proleak-mode-' + i, menuId: 'proleak-mode-' + i, name: 'proleak-mode', proleak: true,
        displayName: escapeHtml(c.title), description: description(c), image: c.image, content: null, disabled: off,
        disabledTooltip: off ? escapeHtml(lobby.reason || '') : '',
        extraClasses: 'proleak-card proleak-card-' + i + ' proleak-hue-' + hueOf(c) + (c.setup ? ' proleak-card-classic' : ''),
        behavior: function () { play(c); },
      };
      if (askInstall && lobby.ask_install && lobby.ask_install.length > 0) {
        item.attachedLinkText = 'Ask to install';
        item.attachedLinkAction = function () { askInstall(c); };
      } else if (c.info) {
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
                // A card in the right half of its row (or of the one row) opens its tooltip
                // leftwards: the tooltip is wider than a card, so opened rightwards near the
                // screen's right edge it leaves the screen, and a scrolling list cuts it.
                var extra = item.extraClasses || '';
                var perRow = rows ? rows.perRow : count;
                if (at % perRow >= perRow / 2) { extra += ' proleak-tip-left'; }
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

  // The ProLeak Local card's setup: the players a side, the sandbox's cheats, and the game's own
  // modes. Each name shows as the game's queues and lobbies call it.
  var Teams = [[null, 'Solo'], [1, '1v1'], [2, '2v2'], [4, '4v4']];
  var SpecialNames = {
    super_fiesta: 'Super Fiesta', ordered_chaos: 'Ordered Chaos', double_lock_in: 'Double Lock-In', lizard_invasion: 'Lizard Invasion',
    blitz: 'Blitz', dual_build_duel: 'Dual Build Duel', giga_mercs: 'Giga Mercs', leak_2_win: 'Leak 2 Win', superhero: 'Superhero',
    mini_and_wumbo: 'Mini and Wumbo', tower_defense: 'Tower Defense', pve: 'PvE', vanilla: 'Vanilla',
  };
  var ArcadeNames = {
    x2: 'X2', no_t1s: 'No T1s', duel: 'Duel', chaos: 'Chaos', all_visible: 'All Visible', hybrid: 'Hybrid', prophet: 'Prophet',
    team_mercenaries: 'Team Mercenaries', fog: 'Fog', no_saving: 'No Saving', extra_gold: 'Extra Gold', mastermind: 'Mastermind',
  };
  var ExperimentalNames = { random_spawns: 'Random wave spawns', shared_luck: 'Shared luck', no_enemy_team: 'No enemy team',
    every_lane: 'Control every lane' };
  // Each row's text in its "?" tooltip.
  var Help = {
    players: 'In Solo you play alone. 1v1 seats one ProLeak bot against you; 2v2 and 4v4 fill every other seat '
      + 'with ProLeak bots. Two players a side or fewer play on the 2v2 map, four on the classic map.',
    cheats: 'The sandbox: 10000 gold and mythium, an hour to build before wave 1, and its chat commands '
      + '(greedisgood, -wave N, -builder N and more).',
    experimental: 'Any number of them play together. Random wave spawns: each row of a wave and each boss comes at a random '
      + 'spot across the cave, the same on every lane and every wave. Shared luck: in each wave, units of the same type roll '
      + 'the same dodges, damage and procs in the same order on every lane, and a wave played again with the same build rolls the same. '
      + 'No enemy team: only your team plays, and your mercenaries attack your own side. Control every lane: you play your whole '
      + 'team alone, with the gold, mythium, workers and supply of every lane, and your mercenaries go to the enemy lanes one by one. Together they make a sandbox of two or four lanes.',
    modes: 'The special and arcade modes of the game\'s own queues, Gold Rush and Income and Chill. Off, the game plays its '
      + 'plain rules.',
    special: 'One special mode of the classic rotation, such as Giga Mercs or Leak 2 Win. None plays the plain rules.',
    arcade: 'Any number of arcade modes play together. Click a mode to tick or untick it.',
    goldRush: 'The game\'s Gold Rush event: each cleared wave pays every player its number squared in gold, a king upgrade '
      + 'gives 5 income and a mercenary a quarter of its mythium cost. It plays on either map.',
    incomeAndChill: 'Each wave\'s spawn sets the send choice back to Auto Income. In a Gold Rush, a player who keeps 20 '
      + 'mythium or more with the auto send off at a wave\'s rewards misses that wave\'s gold.',
  };

  function nameOf(names, key) { return names[key] || String(key).replace(/_/g, ' '); }

  // What the window sends: the game modes off leave every mode out.
  function choiceOf(s) {
    return {
      teams: s.teams, cheats: s.cheats, experimental: s.experimental.slice(), special_mode: s.modes ? s.special : null,
      arcade_modes: s.modes ? s.arcade.slice() : [],
      gold_rush: s.modes && s.goldRush, income_and_chill: s.modes && s.incomeAndChill,
    };
  }

  // The controls the setup and options windows draw as the game's options do. `game()` gives the
  // game's EmphasizedMenuButton and StandardMenuButton (none: plain buttons in their look).
  function widgets(React, game) {
    var h = React.createElement;
    // The Mods pages' tooltip placement, when loaded: a tooltip the screen's top would cut opens below.
    var placeTip = typeof ProLeakRender !== 'undefined' && ProLeakRender.placeTip ? ProLeakRender.placeTip : null;

    // Buttons side by side, the picked one lit: `items` are [key, text, on], and pick(key) answers a click.
    function segments(items, pick) {
      return h('div', { className: 'proleak-setup-segments' }, items.map(function (item) {
        return h('div', { key: String(item[0]), className: 'button proleak-setup-pick' + (item[2] ? ' picked' : ''),
          onMouseDown: function () { pick(item[0]); } }, item[1]);
      }));
    }

    function toggle(on, act) {
      return h('div', { className: 'proleak-setup-segments proleak-setup-switch', onMouseDown: act },
        h('div', { className: 'button proleak-setup-half' + (on ? '' : ' picked') }, 'Off'),
        h('div', { className: 'button proleak-setup-half' + (on ? ' picked' : '') }, 'On'));
    }

    // A number between its minus and plus, typed or stepped, with its unit after it. `low` and
    // `high` say it stands at its least or most.
    function stepper(text, unit, low, high, type, leave, by) {
      return h('div', { className: 'proleak-setup-stepper' },
        h('div', { className: 'button proleak-setup-step' + (low ? ' ended' : ''), onMouseDown: function () { by(-1); } }, '-'),
        h('div', { className: 'proleak-setup-value' },
          h('input', { type: 'text', className: 'proleak-setup-number', value: text,
            onChange: function (e) { type(e.target.value); }, onBlur: leave }),
          unit ? h('span', { className: 'proleak-setup-unit' }, unit) : null),
        h('div', { className: 'button proleak-setup-step' + (high ? ' ended' : ''), onMouseDown: function () { by(1); } }, '+'));
    }

    function button(kind, label, act) {
      var buttons = game();
      if (buttons[kind]) { return h(buttons[kind], { name: label, displayName: label, behavior: act }); }
      return h('div', { className: 'button big' + (kind === 'EmphasizedMenuButton' ? ' em' : ''), onMouseDown: act }, label);
    }

    // A row as the game's options lay one out: the label with the game's "?" beside it when there
    // is help, its text the tooltip, a subtitle under the label, and the control.
    function row(label, help, controls, subtitle) {
      var parts = [label];
      if (help) {
        parts.push(h('div', { className: 'simple-tooltip proleak-help', onMouseEnter: placeTip },
          h('img', { src: 'hud/img/small-icons/help.png', style: { width: '16px', marginLeft: '8px' } }),
          h('span', { className: 'tooltiptext' }, help)));
      }
      if (subtitle) { parts.push(h('div', { className: 'proleak-setup-subtitle' }, subtitle)); }
      return h('div', { className: 'proleak-setup-row' },
        h('div', { className: 'proleak-setup-label' }, parts),
        h('div', { className: 'proleak-setup-controls' }, controls));
    }

    // The game's dropdown: its button shows `label`, its panel `items` ([key, text, on]), and
    // pick(key) answers a click; `open` is whether its panel shows, and setOpen(bool) shows it. A
    // dropdown that ticks keeps its panel open.
    function dropdown(open, setOpen, label, items, pick, ticks) {
      return h('div', { className: 'proleak-setup-dropdown' },
        h('div', { className: 'hide-popup-backer fixed' + (open ? '' : ' hidden'), onMouseDown: function () { setOpen(false); } }),
        h('div', { className: 'dropdown-button button', onMouseDown: function () { setOpen(true); } },
          h('span', null, label),
          h('span', { className: 'proleak-dropdown-arrow' }, h('img', { src: 'hud/img/small-icons/sort-triangle.png' }))),
        h('div', { className: 'dropdown-panel' + (open ? '' : ' hidden') }, items.map(function (item) {
          return h('div', { key: String(item[0]), className: 'dropdown-item' + (item[2] ? ' selected' : ''),
            onMouseDown: function () { pick(item[0]); } },
            ticks ? h('span', { className: 'proleak-tick' }, item[2] ? '\u2713' : '') : null, item[1]);
        })));
    }

    function heading(text) { return h('div', { key: 'heading ' + text, className: 'proleak-setup-heading' }, text); }

    // The whole window: its title, its rows and its buttons. A long list of rows scrolls.
    function frame(id, title, rows, back, reset, start) {
      return h('div', { id: id, className: 'proleak-setup' },
        h('div', { className: 'proleak-setup-title' }, title),
        h('div', { className: 'proleak-setup-rows' + (rows.length > MostRows ? ' long' : '') }, rows),
        h('div', { className: 'proleak-setup-buttons' },
          button('StandardMenuButton', 'Back', back),
          button('StandardMenuButton', 'Reset', reset),
          button('EmphasizedMenuButton', 'Play', start)));
    }

    return { toggle: toggle, segments: segments, stepper: stepper, row: row, dropdown: dropdown, heading: heading, frame: frame };
  }

  // The ProLeak Local window's class: play(choice, mode) starts the game and close() closes the
  // window. Its props: the card's setup and mode.
  function setupClass(React, game, play, close) {
    var h = React.createElement;
    var ui = widgets(React, game);
    var toggle = ui.toggle;
    function row(label, help, controls) { return ui.row(label, help, controls); }

    return React.createClass({
      getInitialState: function () {
        var c = this.props.setup || {};
        var arcade = (c.arcade_modes || []).slice();
        var teams = Teams.some(function (t) { return t[0] === c.teams; }) ? c.teams : null;
        return {
          teams: teams, cheats: !!c.cheats, experimental: (c.experimental || []).slice(), special: c.special_mode || null, arcade: arcade,
          goldRush: !!c.gold_rush, incomeAndChill: !!c.income_and_chill, open: null,
          modes: !!(c.special_mode || arcade.length || c.gold_rush || c.income_and_chill),
        };
      },
      render: function () {
        var self = this;
        var s = this.state;
        var c = this.props.setup || {};
        var flip = function (key) { return function () { var change = {}; change[key] = !self.state[key]; self.setState(change); }; };

        function dropdown(name, label, items, pick, ticks) {
          return ui.dropdown(s.open === name, function (on) { self.setState({ open: on ? name : null }); }, label, items, pick, ticks);
        }

        // A row whose dropdown ticks any number of `names` into the state's `key`, in the order they are listed.
        function ticks(label, help, key, names, shown) {
          var items = names.map(function (m) { return [m, nameOf(shown, m), s[key].indexOf(m) >= 0]; });
          var ticked = items.filter(function (i) { return i[2]; }).map(function (i) { return i[1]; });
          return row(label, help, dropdown(key, ticked.length ? ticked.join(', ') : 'None', items, function (m) {
            var on = self.state[key].indexOf(m) < 0;
            var change = {};
            change[key] = names.filter(function (n) { return n === m ? on : self.state[key].indexOf(n) >= 0; });
            self.setState(change);
          }, true));
        }

        var rows = [
          row('Players', Help.players, ui.segments(Teams.map(function (t) { return [t[0], t[1], s.teams === t[0]]; }),
            function (teams) { self.setState({ teams: teams }); })),
          row('Cheats', Help.cheats, toggle(s.cheats, flip('cheats'))),
          ticks('Experimental features', Help.experimental, 'experimental', c.experimental_names || [], ExperimentalNames),
          row('Game modes', Help.modes, toggle(s.modes, flip('modes'))),
        ];
        if (s.modes) {
          var specials = [null].concat(c.special_modes || []).map(function (m) {
            return [m, m ? nameOf(SpecialNames, m) : 'None', m === s.special];
          });
          rows.push(row('Special mode', Help.special, dropdown('special', s.special ? nameOf(SpecialNames, s.special) : 'None', specials,
            function (m) { self.setState({ special: m, open: null }); }, false)));
          rows.push(ticks('Arcade modes', Help.arcade, 'arcade', c.arcade_mode_names || [], ArcadeNames));
          rows.push(row('Gold Rush', Help.goldRush, toggle(s.goldRush, flip('goldRush'))));
          rows.push(row('Income and Chill', Help.incomeAndChill, toggle(s.incomeAndChill, flip('incomeAndChill'))));
        }
        return ui.frame('ProLeakLocalSetup', 'ProLeak Local', rows, close, function () {
          self.setState({ teams: null, cheats: false, experimental: [], special: null, arcade: [], goldRush: false, incomeAndChill: false,
            modes: false, open: null });
        }, function () { play(choiceOf(self.state), self.props.mode); });
      },
    });
  }

  // Whether a row's active_if holds for `values`: every named option has the value it names.
  function active(row, values) {
    var when = row.active_if || {};
    return Object.keys(when).every(function (k) { return String(values[k]) === String(when[k]); });
  }

  // The most a number may be for the other options' values: its own, or a lower one its max_if gives.
  function mostOf(row, values) {
    var most = row.max === null || row.max === undefined ? Infinity : Number(row.max);
    var when = row.max_if || {};
    Object.keys(when).forEach(function (k) {
      var limit = when[k][String(values[k])];
      if (limit !== undefined && Number(limit) < most) { most = Number(limit); }
    });
    return most;
  }

  // A number box's text as the option's value: a number within its range, or the value kept.
  function numberOf(row, text, kept, most) {
    var n = row.type === 'int' ? parseInt(text, 10) : parseFloat(text);
    if (isNaN(n)) { n = kept; }
    if (n > most) { n = most; }
    if (row.min !== null && row.min !== undefined && n < Number(row.min)) { n = Number(row.min); }
    return n;
  }

  function isNumber(row) { return row.type === 'int' || row.type === 'float'; }

  // A mode's options window, the setup window's look. Its props: the mode's title, its rows (each
  // option's declaration and value) and its id; play(values, mode) starts the game and close()
  // closes the window. A row whose active_if fails is left out, and a number stays within what the
  // other options allow, so every choice the window can show is one the mode declared playable.
  function optionsClass(React, game, play, close) {
    var ui = widgets(React, game);
    var Most = 4;

    function valuesOf(rows, field) {
      var values = {};
      rows.forEach(function (r) {
        var v = r[field] === undefined ? r.value : r[field];
        values[r.key] = isNumber(r) ? Number(v) : r.type === 'bool' ? v === true || v === 'true' : v;
      });
      return within(rows, values);
    }

    // The values with each number brought within its range for the others.
    function within(rows, values) {
      var out = {};
      rows.forEach(function (r) { out[r.key] = values[r.key]; });
      rows.filter(isNumber).forEach(function (r) { out[r.key] = numberOf(r, out[r.key], out[r.key], mostOf(r, out)); });
      return out;
    }

    return React.createClass({
      // `texts` holds what is being typed in a number box, until the player leaves it.
      getInitialState: function () { return { values: valuesOf(this.props.rows || [], 'value'), texts: {}, open: null }; },
      render: function () {
        var self = this;
        var s = this.state;
        var declared = this.props.rows || [];

        // The values shown: the picked ones, each number as typed.
        function typed() {
          var values = {};
          declared.forEach(function (r) {
            values[r.key] = isNumber(r) && s.texts[r.key] !== undefined ? numberOf(r, s.texts[r.key], s.values[r.key], mostOf(r, s.values)) : s.values[r.key];
          });
          return within(declared, values);
        }
        function set(key, value) {
          var values = typed();
          values[key] = value;
          self.setState({ values: within(declared, values), texts: {}, open: null });
        }
        function control(r) {
          var v = s.values[r.key];
          if (r.type === 'bool') { return ui.toggle(v, function () { set(r.key, !v); }); }
          if (r.type === 'choice') {
            var items = r.choices.map(function (c) { return [c, (r.choice_labels || {})[c] || c, c === v]; });
            var pick = function (c) { set(r.key, c); };
            if (items.length <= Most) { return ui.segments(items, pick); }
            var shown = items.filter(function (i) { return i[2]; });
            return ui.dropdown(s.open === r.key, function (open) { self.setState({ open: open ? r.key : null }); }, shown.length ? shown[0][1] : '', items, pick, false);
          }
          var now = typed()[r.key];
          var least = r.min === null || r.min === undefined ? -Infinity : Number(r.min);
          var most = mostOf(r, s.values);
          return ui.stepper(s.texts[r.key] === undefined ? String(v) : s.texts[r.key], r.unit, now <= least, now >= most, function (text) {
            var texts = {};
            Object.keys(s.texts).forEach(function (k) { texts[k] = s.texts[k]; });
            texts[r.key] = text;
            self.setState({ texts: texts });
          }, function () { self.setState({ values: typed(), texts: {} }); }, function (way) {
            // Rounded, so ten steps of 0.1 make 1.
            set(r.key, Number((now + way * (Number(r.step) || 1)).toFixed(6)));
          });
        }

        var rows = [];
        var group = '';
        declared.forEach(function (r) {
          if (r.group) { group = r.group; }
          if (!active(r, s.values)) { return; }
          if (group) { rows.push(ui.heading(group)); group = ''; }
          rows.push(ui.row(r.label, r.help, control(r), r.subtitle));
        });
        return ui.frame('ProLeakModeOptions', this.props.title, rows, close,
          function () { self.setState({ values: valuesOf(declared, 'default'), texts: {}, open: null }); },
          function () { play(typed(), self.props.mode); });
      },
    });
  }

  var api = { items: items, hueRules: hueRules, applyHues: applyHues, infoPopup: infoPopup, menuClass: menuClass, rotate: rotate,
    rowsFor: rowsFor, rowWidth: rowWidth, setupClass: setupClass, optionsClass: optionsClass, choiceOf: choiceOf, DefaultHue: DefaultHue, RowCards: RowCards };
  if (typeof module !== 'undefined' && module.exports) { module.exports = api; }
  return api;
}());
