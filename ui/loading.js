// ProLeak's loading in the game's own loading popup, as its "Connecting to" lines show it: the
// game's logo over "Loading ProLeak", its loader and its x. At the game's start it shows before
// the login (which waits for it), and the x quits as the game's own does; after a plugin loads
// from the Mods page the x only closes the popup.
var ProLeakLoading = (function () {
  'use strict';
  var Title = 'Loading ProLeak';

  function escapeAttr(text) {
    return String(text).replace(/&/g, '&amp;').replace(/"/g, '&quot;').replace(/</g, '&lt;');
  }

  // trigger: the game's engine.trigger; state: the game's globalState; cancel: the game's
  // createCancelMenu, when the page has it.
  function create(trigger, layers, state, cancel) {
    // The header of the popup on screen, while it is ProLeak's.
    var header = null;

    function heading() {
      var imgs = (layers || []).map(function (layer) {
        return '<img src="' + escapeAttr(layer.src) + '" data-part="' + escapeAttr(layer.part) + '" class="' + escapeAttr(layer.className) + '">';
      }).join('');
      return '<span class="proleak-loading-logo">' + imgs + '</span><br/>' + Title;
    }

    // m: { show, startup }.
    function set(m) {
      var s = state() || {};
      if (!m.show) {
        // A popup the game showed since (its login's, say) stays.
        if (header !== null && s.popup && s.lastPopupName === header) { trigger('hidePopup', true); }
        header = null;
        return;
      }
      var total = Math.max(0, m.total | 0);
      var done = Math.min(total, Math.max(0, m.done | 0));
      var text = total > 0 ? 'Precaching assets: ' + done + ' of ' + total : '';
      var items = m.startup && typeof cancel === 'function' ? cancel(function () { trigger('quitApplication'); }) : [];
      header = heading();
      trigger('loadPopupExplicit', header, text, null, items, false, false, null, true, { hasLoader: true });
    }

    return { set: set, shown: function () { return header !== null; } };
  }

  return { create: create, title: Title };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakLoading; }
