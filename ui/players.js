// The players the game's menus show: a profile open on its Overview (profile.shown, profile.hidden)
// and each player's card on a loading screen (loading.player_shown), told to ProLeak once each,
// however often the game draws them.
var ProLeakPlayers = (function () {
  'use strict';
  var Id = 'core/players';

  function text(value) { return typeof value === 'string' ? value.trim() : ''; }

  function mounted(view) { return typeof view.isMounted !== 'function' || view.isMounted(); }

  // redraw: a ProLeakRedraw; queue(): the queue of the game loading; send(message) reaches ProLeak.
  function create(redraw, queue, send) {
    var open = null;    // the profile told: { view, id, name }
    var cards = {};     // slot -> the card told: { view, name, queue }

    function hide() {
      if (open) { send({ op: 'profile.hidden', id: Id, player_id: open.id }); }
      open = null;
    }

    // `view` is null once a view is taken away (the page does not say which) and undefined on a resize.
    function profile(view) {
      if (!view) {
        if (open && !mounted(open.view)) { hide(); }
        return;
      }
      // Until the next profile arrives, the view holds the previous one behind its loading text.
      if (view.state.placeholderText) { return; }
      var player = view.state.profile || {};
      var name = text(player.name);
      var id = text(player.playFabId);
      if (open && open.id === id && open.name === name) {
        open.view = view;
        return;
      }
      hide();
      if (!name || !id) { return; }
      open = { view: view, id: id, name: name };
      send({ op: 'profile.shown', id: Id, name: name, player_id: id });
    }

    function card(view) {
      if (!view) {
        Object.keys(cards).forEach(function (slot) { if (!mounted(cards[slot].view)) { delete cards[slot]; } });
        return;
      }
      var slot = view.props.player;
      var name = view.state.disabled ? '' : text(view.state.name);
      if (!name) {
        delete cards[slot];
        return;
      }
      var known = cards[slot];
      var now = { view: view, name: name, queue: text(queue()) };
      cards[slot] = now;
      if (known && known.view === view && known.name === name && known.queue === now.queue) { return; }
      send({ op: 'loading.player_shown', id: Id, slot: slot, name: name, queue: now.queue });
    }

    redraw.after(['ProfileOverview'], profile);
    redraw.after(['LoadingSticker'], card);
  }

  return { create: create };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakPlayers; }
