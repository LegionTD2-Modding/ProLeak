// ProLeak's loading in the game's own loading popup, as its "Connecting to" lines show it: the
// game's logo over "Loading ProLeak", its loader and its x. At the game's start it shows before
// the login (which waits for it), and the x quits as the game's own does; after a plugin loads
// from the Mods page the x only closes the popup.
var ProLeakLoading = (function () {
  'use strict';
  var Header = '<img src="hud/img/brand/logo.png"><br/>Loading ProLeak';

  // trigger: the game's engine.trigger; state: the game's globalState; cancel: the game's
  // createCancelMenu, when the page has it.
  function create(trigger, state, cancel) {
    var shown = false;

    // m: { show, startup }.
    function set(m) {
      var s = state() || {};
      if (!m.show) {
        // A popup the game showed since (its login's, say) stays.
        if (shown && s.popup && s.lastPopupName === Header) { trigger('hidePopup', true); }
        shown = false;
        return;
      }
      var behavior = m.startup ? function () { trigger('quitApplication'); } : function () { };
      var items = typeof cancel === 'function' ? cancel(behavior) : [];
      shown = true;
      trigger('loadPopupExplicit', Header, '', null, items, false, false, null, true, { hasLoader: true });
    }

    return { set: set, shown: function () { return shown; } };
  }

  return { create: create, header: Header };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakLoading; }
