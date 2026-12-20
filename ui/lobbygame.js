// The lobby's rules in the leader's game. When only the leader may pause, a friend's masthead
// shows no pause button. The leader's quit popup says that leaving ends the game for everyone,
// because the game runs on the leader's computer.
var ProLeakLobbyGame = (function () {
  'use strict';

  // The masthead's pause values (HudPause): hidden, unpaused, paused.
  var Hidden = 0;
  var QuitPopups = { quit: true, quitpvp: true };
  var QuitText = 'YOU ARE HOSTING THIS GAME. LEAVING IT ENDS THE GAME FOR EVERYONE.';
  // The colors of the game's own team game warning.
  var QuitLooks = {
    customHeaderStyle: { background: 'rgba(201, 26, 26, 0.75)' },
    customDescriptionStyle: { background: 'rgba(108, 41, 41, 0.75)' },
  };

  // `win` holds bindings, the game's quitMenu and setTimeout; `engine` is the game's.
  function create(win, engine) {
    var leaderPauses = false;
    var hosting = false;
    // The pause value the game last showed, while ProLeak's own resend is told apart.
    var shown = null;
    var resending = false;

    // Sent after the game's handlers ran, whichever registered first.
    function show(value) {
      var send = function () {
        resending = true;
        try { engine.trigger('refreshMastheadPauseValue', value); } finally { resending = false; }
      };
      if (typeof win.setTimeout === 'function') { win.setTimeout(send, 0); } else { send(); }
    }

    engine.on('refreshMastheadPauseValue', function (value) {
      if (resending) { return; }
      shown = value;
      if (leaderPauses && value !== Hidden) { show(Hidden); }
    });

    function quitting(fn) {
      return function (name) {
        if (hosting && typeof name === 'string' && QuitPopups[name.toLowerCase()] && typeof holder.loadPopupExplicit === 'function') {
          return holder.loadPopupExplicit(win.loc ? win.loc('confirm_quit', 'Leaving game early. Are you sure?') : 'Leaving game early. Are you sure?',
            QuitText, null, win.quitMenu, false, false, null, false, QuitLooks);
        }
        return fn.apply(this, arguments);
      };
    }

    // The popup component assigns its binding each time it mounts: each assignment is wrapped.
    var holder = win.bindings;
    if (holder) {
      var current = holder.loadPopup;
      try {
        Object.defineProperty(holder, 'loadPopup', {
          configurable: true,
          get: function () { return current; },
          set: function (fn) { current = typeof fn === 'function' ? quitting(fn) : fn; },
        });
        if (typeof current === 'function') { current = quitting(current); }
      } catch (e) { /* left as the game made it */ }
    }

    // The lobby as ProLeak last sent it: whether only the leader pauses this player's game, and
    // whether this player hosts a game with friends.
    function set(m) {
      var was = leaderPauses;
      leaderPauses = !!(m && m.leader_pauses);
      hosting = !!(m && m.hosting);
      if (shown === null || was === leaderPauses) { return; }
      show(leaderPauses ? Hidden : shown);
    }

    return { set: set };
  }

  var api = { create: create };
  if (typeof module !== 'undefined' && module.exports) { module.exports = api; }
  return api;
}());
