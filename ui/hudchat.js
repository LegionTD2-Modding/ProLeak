// The Hide interface switch while a game is watched: the game's chat icon over the HUD's menu
// buttons (bottom right). A click hides the chat (it empties and takes no line, but its input works
// and a command's answer shows), the game's messages above it (who leaked, who cleared), the chat's
// sounds, the damage tracker and wave guide buttons and a replay's speed slider, and shows the
// muted icon; another brings them back. A replay starts with the interface hidden or shown as its
// setting says (replay_start_hide_interface); a game spectated, until the switch is first used,
// hides it while the overview shows. From then on the choice lasts until the next replay starts.
var ProLeakHudChat = (function () {
  'use strict';
  var Id = 'proleak-chat-switch';
  var Shown = 'hud/img/scoreboard/name-chat.png';
  var Hidden = 'hud/img/scoreboard/name-chat-muted.png';
  var MutedClass = 'proleak-chat-muted';
  var LookEvery = 250;
  // Where the switch goes without the menu buttons: as far from the screen's corner as they stand.
  var Right = 6;
  var Bottom = 226;
  var Gap = 12;
  // The menu buttons hidden with the chat, by their icons: the damage tracker and the wave guide.
  var HiddenButtons = ['small-icons/stats.png', 'small-icons/guide.png'];

  // send(message) tells the game whether the chat is hidden; clear() empties the game's chat.
  function create(doc, every, stop, send, clear) {
    var shown = false;
    var muted = false;
    var touched = false;
    var told = false;
    var timer = null;

    function bodyClass(on) {
      var body = doc.body;
      var others = (body.className || '').split(' ').filter(function (c) { return c && c !== MutedClass; });
      body.className = (on ? others.concat([MutedClass]) : others).join(' ');
    }

    function menuButtons() {
      return doc.querySelectorAll ? Array.prototype.slice.call(doc.querySelectorAll('.Module.menubuttons .hud-button')) : [];
    }

    // The game redraws its buttons: they are hidden again each time, in place, so the others keep theirs.
    function hideButtons() {
      menuButtons().forEach(function (b) {
        var icon = [b.style.backgroundImage, b.style.background, b.getAttribute ? b.getAttribute('style') : ''].join(' ');
        var hidden = HiddenButtons.some(function (h) { return icon.indexOf(h) >= 0; });
        if (hidden) { b.style.visibility = shown && muted ? 'hidden' : ''; }
      });
    }

    function rectsOf(buttons) {
      return buttons.map(function (b) { return b.getBoundingClientRect ? b.getBoundingClientRect() : null; })
        .filter(function (r) { return r && r.height > 0; })
        .sort(function (a, b) { return a.top - b.top; });
    }

    // Right above the highest of the menu buttons the game shows.
    function place() {
      hideButtons();
      var button = doc.getElementById(Id);
      if (!button) { return; }
      var buttons = menuButtons();
      var every = rectsOf(buttons);
      var visible = rectsOf(buttons.filter(function (b) { return b.style.visibility !== 'hidden'; }));
      var top = visible[0];
      if (top) {
        // The same gap as between the game's own buttons, whatever the game's UI scale.
        var gap = every.length > 1 ? every[1].top - (every[0].top + every[0].height) : Gap;
        var above = top.top - top.height - gap;
        // Without room above them (the overview puts them at the top of the screen), under the lowest.
        var low = visible[visible.length - 1];
        button.style.left = top.left + 'px';
        button.style.top = (above >= 0 ? above : low.top + low.height + gap) + 'px';
        button.style.right = button.style.bottom = 'auto';
      } else {
        button.style.left = button.style.top = 'auto';
        button.style.right = Right + 'px';
        button.style.bottom = Bottom + 'px';
      }
    }

    function tell() {
      var now = shown && muted;
      if (now === told) { return; }
      told = now;
      if (send) { send({ op: 'chat.muted', id: 'core/chat', muted: now }); }
      if (now && clear) { clear(); }
    }

    function draw() {
      tell();
      var button = doc.getElementById(Id);
      if (!shown) {
        if (button && button.parentNode) { button.parentNode.removeChild(button); }
        bodyClass(false);
        hideButtons();
        return;
      }
      if (!button) {
        button = doc.createElement('div');
        button.id = Id;
        // One of the game's HUD buttons, as the menu buttons under it: their size at every UI scale.
        button.className = 'hud-button proleak-chat-switch';
        button.style.backgroundSize = '100% 100%';
        button.style.margin = '0';
        button.addEventListener('mousedown', function (e) {
          if (e && e.stopPropagation) { e.stopPropagation(); }
          touched = true;
          muted = !muted;
          draw();
        });
        doc.body.appendChild(button);
      }
      button.style.backgroundImage = 'url(' + (muted ? Hidden : Shown) + ')';
      button.setAttribute('title', muted ? 'Show interface' : 'Hide interface');
      bodyClass(muted);
      place();
    }

    return {
      // While a game is watched; whether the overview shows.
      set: function (on, overview) {
        shown = !!on;
        if (!touched) { muted = shown && !!overview; }
        draw();
        if (shown && timer === null) { timer = (every || setInterval)(place, LookEvery); }
        if (!shown && timer !== null) {
          (stop || clearInterval)(timer);
          timer = null;
        }
      },
      // A replay starts: the interface hidden or shown, as if the switch had been used.
      start: function (hidden) {
        touched = true;
        muted = !!hidden;
        draw();
      },
    };
  }

  return { create: create };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakHudChat; }
