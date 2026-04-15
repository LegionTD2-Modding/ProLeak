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

  function create(doc, every, stop) {
    var shown = false;
    var muted = false;
    var timer = null;

    function bodyClass(on) {
      var body = doc.body;
      var others = (body.className || '').split(' ').filter(function (c) { return c && c !== MutedClass; });
      body.className = (on ? others.concat([MutedClass]) : others).join(' ');
    }

    // Right above the highest of the menu buttons the game shows.
    function place() {
      var button = doc.getElementById(Id);
      if (!button) { return; }
      var others = doc.querySelectorAll ? Array.prototype.slice.call(doc.querySelectorAll('.Module.menubuttons .hud-button')) : [];
      var top = null;
      others.forEach(function (b) {
        var r = b.getBoundingClientRect ? b.getBoundingClientRect() : null;
        if (r && r.height > 0 && (top === null || r.top < top.top)) { top = r; }
      });
      if (top) {
        button.style.left = top.left + 'px';
        button.style.top = (top.top - top.height - 12) + 'px';
        button.style.right = button.style.bottom = 'auto';
      } else {
        button.style.left = button.style.top = 'auto';
        button.style.right = Right + 'px';
        button.style.bottom = Bottom + 'px';
      }
    }

    function draw() {
      var button = doc.getElementById(Id);
      if (!shown) {
        if (button && button.parentNode) { button.parentNode.removeChild(button); }
        bodyClass(false);
        return;
      }
      if (!button) {
        button = doc.createElement('div');
        button.id = Id;
        button.className = 'proleak-chat-switch';
        var img = doc.createElement('img');
        button.appendChild(img);
        button.addEventListener('mousedown', function (e) {
          if (e && e.stopPropagation) { e.stopPropagation(); }
          muted = !muted;
          draw();
        });
        doc.body.appendChild(button);
      }
      button.children[0].setAttribute('src', muted ? Hidden : Shown);
      bodyClass(muted);
      place();
    }

    return {
      // While a game is watched; whether the overview shows.
      set: function (on) {
        shown = !!on;
        draw();
        if (shown && timer === null) { timer = (every || setInterval)(place, LookEvery); }
        if (!shown && timer !== null) {
          (stop || clearInterval)(timer);
          timer = null;
        }
      },
    };
  }

  return { create: create };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakHudChat; }
