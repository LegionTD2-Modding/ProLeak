// The tooltips of the HUD's actions (the bottom bar's fighters, mercenaries and upgrades): each
// shown or hidden goes to ProLeak as tooltip.shown or tooltip.hidden, with its texts as the game
// draws them, and a plugin may open its extended text as Ctrl does (tooltip.extend). The game says
// a tooltip shows with its enableActionTooltip event; each action's texts are its button's.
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

  // engine: the game's event hub; redraw: a ProLeakRedraw; send(message) reaches ProLeak.
  function create(engine, redraw, send) {
    var actions = {};   // action id -> its button's props, as last drawn

    if (redraw) {
      redraw.after(['Action'], function (view) {
        if (view && view.props && typeof view.props.actionId === 'number') { actions[view.props.actionId] = view.props; }
      });
    }

    engine.on('enableActionTooltip', function (action, enabled) {
      if (typeof action !== 'number' || action < 1) { return; }
      if (!enabled) {
        send({ op: 'tooltip.hidden', id: Id, action: action });
        return;
      }
      var p = actions[action] || {};
      send({ op: 'tooltip.shown', id: Id, action: action, header: plain(p.header), subheader: plain(p.subheader),
        text: plain(p.description), long_text: plain(p.longDescription) });
    });

    // The game's own Ctrl: the action's tooltip shows its extended text, or its short one again.
    function extend(m) {
      if (typeof m.action === 'number' && m.action >= 1) { engine.trigger('showExtendedTooltip', m.action, m.on !== false); }
    }

    return { extend: extend };
  }

  return { create: create, plain: plain };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakTooltips; }
