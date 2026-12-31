// The tooltips of the HUD's actions (the bottom bar's fighters, mercenaries and upgrades): each
// shown or hidden goes to ProLeak as tooltip.shown or tooltip.hidden, with its texts as the game
// draws them, and a plugin may open its extended text as Ctrl does (tooltip.extend). The
// detailed_tooltips setting shows the extended text without Ctrl and the short one with it
// (tooltip.detailed). The game says a tooltip shows with its enableActionTooltip event; each
// action's texts are its button's.
var ProLeakTooltips = (function () {
  'use strict';
  var Id = 'core/tooltip';
  // A text is cut to this many characters (ProLeak's Tooltips.MostText).
  var MostText = 4000;

  // The game's styled text as plain text: its line breaks kept, its tags and entities read.
  function plain(html) {
    if (typeof html !== 'string') { return ''; }
    var text = html.replace(/<br\s*\/?>/gi, '\n').replace(/<[^>]*>/g, '')
      .replace(/&nbsp;/g, ' ').replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&quot;/g, '"').replace(/&#39;/g, "'").replace(/&amp;/g, '&');
    return text.length > MostText ? text.slice(0, MostText) : text;
  }

  // engine: the game's event hub; redraw: a ProLeakRedraw; send(message) reaches ProLeak; state and
  // bindings: the game's globalState and bindings.
  function create(engine, redraw, send, state, bindings) {
    var actions = {};   // action id -> its button's props, as last drawn

    if (redraw) {
      redraw.after(['Action'], function (view) {
        if (view && view.props && typeof view.props.actionId === 'number') { actions[view.props.actionId] = view.props; }
      });
    }

    engine.on('enableActionTooltip', function (action, enabled) {
      if (typeof action !== 'number' || action < 1) { return; }
      if (enabled) { shown = action; } else if (shown === action) { shown = 0; }
      var p = actions[action] || {};
      if (p.hideTooltip) { return; }
      if (!enabled) {
        send({ op: 'tooltip.hidden', id: Id, action: action });
        return;
      }
      send({ op: 'tooltip.shown', id: Id, action: action, header: plain(p.header), subheader: plain(p.subheader),
        text: plain(p.description), long_text: plain(p.longDescription) });
    });

    // The detailed_tooltips setting swaps Ctrl's part: a tooltip shows its extended text, and its
    // short one while Ctrl is held. The game's views draw the extended text while the page's
    // alwaysShowExtendedTooltips is on or Ctrl opened it, so the flag is on while Ctrl is up, and
    // what Ctrl opens is closed again. With the setting off, the flag is the game's option.
    var detailed = false;
    var optionOn = !!(state && state.alwaysShowExtendedTooltips);
    var ctrl = !!(state && state.isCtrlHeld);
    var shown = 0;          // the action whose tooltip shows
    var byPlugin = false;   // a plugin opens the extended text, not Ctrl

    function setFlag() {
      if (state) { state.alwaysShowExtendedTooltips = detailed ? !ctrl : optionOn; }
    }

    // Closes the extended text Ctrl opened. The view is drawn again from the page's flag alone.
    function undo(action) {
      var open = bindings && bindings.showExtendedActionTooltip ? bindings.showExtendedActionTooltip[action] : null;
      if (typeof open === 'function') { open(false); }
    }

    function undoReroll() {
      if (bindings && typeof bindings.refreshRerollShowExtended === 'function') { bindings.refreshRerollShowExtended(false); }
    }

    engine.on('alwaysShowExtendedTooltips', function (on) {
      optionOn = !!on;
      setFlag();
    });
    engine.on('enableCtrlHeld', function (held) {
      ctrl = !!held;
      setFlag();
      if (!detailed) { return; }
      if (shown) { undo(shown); }
      undoReroll();
    });
    engine.on('showExtendedTooltip', function (action) {
      if (detailed && !byPlugin) { undo(action); }
    });
    engine.on('refreshRerollShowExtended', function () {
      if (detailed) { undoReroll(); }
    });

    function detailedSet(m) {
      detailed = m.on === true;
      setFlag();
    }

    // The action's tooltip shows its extended text, or the text it shows by itself again.
    function extend(m) {
      if (typeof m.action !== 'number' || m.action < 1) { return; }
      byPlugin = true;
      try { engine.trigger('showExtendedTooltip', m.action, m.on !== false); } finally { byPlugin = false; }
    }

    return { extend: extend, detailed: detailedSet };
  }

  return { create: create, plain: plain };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakTooltips; }
