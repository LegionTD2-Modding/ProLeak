// ProLeak's logo over the game's screens: a still base and one layer per emblem part, the parts
// lighting orange in turn as proleak-logo.svg animates them. One clock drives every layer, the
// bot helmets' too, so the parts stay in step however late each layer was drawn.
// It shows in a corner while a local game loads; the Mods page draws the same layers as its last
// tab, so the clock runs for either. On the loading screen a ProLeak bot's sticker (bot-base.svg)
// gets the same parts fading over it, laid over the game's own image rather than inside it.
var ProLeakLogo = (function () {
  'use strict';
  var Id = 'proleak-logo';
  var Layers = [['base', 'proleak-logo-base'], ['a', 'proleak-logo-part proleak-logo-a'],
    ['b', 'proleak-logo-part proleak-logo-b'], ['c', 'proleak-logo-part proleak-logo-c']];
  var HelmetsId = 'proleak-bot-helmets';
  var BotImage = 'proleak/bot-base.svg';
  var FollowMillis = 250;

  function create(doc, timers) {
    var reasons = {};
    // The page's own timers, called as plain functions: a browser refuses them on another object.
    var clock = timers || {
      setInterval: function (fn, ms) { return setInterval(fn, ms); },
      clearInterval: function (id) { clearInterval(id); },
    };
    var follow = null;

    // Each bot sticker's helmet parts, in a box over the sticker's image.
    function placeHelmets() {
      var holder = doc.getElementById(HelmetsId);
      if (!holder) {
        holder = doc.createElement('div');
        holder.id = HelmetsId;
        holder.className = 'proleak-bot-helmets';
        doc.body.appendChild(holder);
      }
      var bots = Array.prototype.filter.call(doc.querySelectorAll('img'), function (img) {
        var src = img.getAttribute('src') || '';
        return src.indexOf(BotImage, src.length - BotImage.length) !== -1;
      });
      while (holder.children.length > bots.length) { holder.removeChild(holder.children[holder.children.length - 1]); }
      bots.forEach(function (img, i) {
        var box = holder.children[i];
        if (!box) {
          box = doc.createElement('div');
          box.className = 'proleak-logo proleak-bot-helmet';
          Layers.slice(1).forEach(function (layer) {
            var part = doc.createElement('img');
            part.setAttribute('src', 'proleak/bot-' + layer[0] + '.svg');
            part.className = layer[1];
            box.appendChild(part);
          });
          holder.appendChild(box);
        }
        var r = img.getBoundingClientRect();
        box.style.left = r.left + 'px';
        box.style.top = r.top + 'px';
        box.style.width = r.width + 'px';
        box.style.height = r.height + 'px';
      });
    }

    function followHelmets(on) {
      if (on && follow === null) { follow = clock.setInterval(placeHelmets, FollowMillis); }
      if (!on && follow !== null) {
        clock.clearInterval(follow);
        follow = null;
        var holder = doc.getElementById(HelmetsId);
        if (holder) { holder.parentNode.removeChild(holder); }
      }
    }

    function count() {
      var n = 0;
      for (var k in reasons) { if (Object.prototype.hasOwnProperty.call(reasons, k)) { n++; } }
      return n;
    }

    // A loading screen alone fades it in; the Mods page shows it at once.
    function place(box) {
      box.className = reasons.loading && !reasons.mods ? 'proleak-logo proleak-logo-loading' : 'proleak-logo';
    }

    function show(reason) {
      reasons[reason] = true;
      if (reason === 'loading') { followHelmets(true); }
      var box = doc.getElementById(Id);
      if (!box) {
        box = doc.createElement('div');
        box.id = Id;
        Layers.forEach(function (layer) {
          var img = doc.createElement('img');
          img.setAttribute('src', 'proleak/logo-' + layer[0] + '.svg');
          img.className = layer[1];
          box.appendChild(img);
        });
        doc.body.appendChild(box);
      }
      place(box);
    }

    function hide(reason) {
      delete reasons[reason];
      if (reason === 'loading') { followHelmets(false); }
      var box = doc.getElementById(Id);
      if (!box) { return; }
      if (count() === 0) { box.parentNode.removeChild(box); } else { place(box); }
    }

    return { show: show, hide: hide };
  }

  return { create: create };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakLogo; }
