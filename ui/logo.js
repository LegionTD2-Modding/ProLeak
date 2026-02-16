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
  // proleak-logo.svg's keyframes: a 2.4 s cycle; each part turns orange over its first 15%, stays
  // so to 35%, and fades back by the end (ease-in-out); the middle part starts 0.3 s after the
  // top one, the bottom part 0.6 s after.
  var Cycle = 2400;
  var Delays = { a: 0, b: 300, c: 600 };
  // A loading screen's logo fades in over this many milliseconds.
  var Fade = 600;

  function ease(x) { return x * x * (3 - 2 * x); }

  // How lit a part is (0 to 1), this many milliseconds into its own cycle.
  function level(ms) {
    var t = ((ms % Cycle) + Cycle) % Cycle / Cycle;
    if (t < 0.15) { return ease(t / 0.15); }
    if (t <= 0.35) { return 1; }
    return 1 - ease((t - 0.35) / 0.65);
  }
  var BotImage = 'proleak/bot-base.svg';

  function create(doc, now) {
    var reasons = {};
    var clock = now || function () { return Date.now(); };
    var timer = null;
    var fadeFrom = null;   // when the loading logo began to fade in, while it fades
    var still = false;
    try { still = !!(window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches); } catch (e) { still = false; }

    // Every part on the page, logo and helmets, lit from the same instant.
    function tick() {
      var t = clock();
      var parts = doc.querySelectorAll('.proleak-logo-part');
      for (var i = 0; i < parts.length; i++) {
        var key = parts[i].getAttribute('data-part');
        parts[i].style.opacity = still ? '0' : String(level(t - (Delays[key] || 0)));
      }
    }

    function run(on) {
      if (on && !timer) { tick(); timer = setInterval(tick, 40); if (timer && timer.unref) { timer.unref(); } }
      if (!on && timer) { clearInterval(timer); timer = null; }
    }

    // Each bot sticker's helmet parts, in a box over the sticker's image.
    function placeHelmets() {
      var bots = Array.prototype.filter.call(doc.querySelectorAll('img'), function (img) {
        var src = img.getAttribute('src') || '';
        return src.indexOf(BotImage, src.length - BotImage.length) !== -1;
      });
      var holder = doc.getElementById(HelmetsId);
      if (!holder) {
        if (bots.length === 0) { return; }
        holder = doc.createElement('div');
        holder.id = HelmetsId;
        holder.className = 'proleak-bot-helmets';
        doc.body.appendChild(holder);
      }
      while (holder.children.length > bots.length) { holder.removeChild(holder.children[holder.children.length - 1]); }
      bots.forEach(function (img, i) {
        var box = holder.children[i];
        if (!box) {
          box = doc.createElement('div');
          box.className = 'proleak-logo proleak-bot-helmet';
          Layers.slice(1).forEach(function (layer) {
            var part = doc.createElement('img');
            part.setAttribute('src', 'proleak/bot-' + layer[0] + '.svg');
            part.setAttribute('data-part', layer[0]);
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

    function removeHelmets() {
      var holder = doc.getElementById(HelmetsId);
      if (holder) { holder.parentNode.removeChild(holder); }
    }

    // The game redrew the loading screen's stickers (or the window changed size): the helmets
    // are laid over them again.
    function stickersChanged() {
      if (reasons.loading) { placeHelmets(); }
    }

    function count() {
      var n = 0;
      for (var k in reasons) { if (Object.prototype.hasOwnProperty.call(reasons, k)) { n++; } }
      return n;
    }

    // A loading screen alone fades it in; the Mods page shows it at once.
    function place(box) {
      var fading = reasons.loading && !reasons.mods;
      if (fading && box.className.indexOf('proleak-logo-loading') === -1) { fadeFrom = clock(); }
      if (!fading) { fadeFrom = null; }
      box.className = fading ? 'proleak-logo proleak-logo-loading' : 'proleak-logo';
      box.style.animation = fading ? 'proleak-logo-in ' + Fade + 'ms ease-out both' : '';
    }

    // Milliseconds until the logo shows in full: what is left of its fade, or 0.
    function settling() {
      if (fadeFrom === null) { return 0; }
      return Math.max(0, Fade - (clock() - fadeFrom));
    }

    function show(reason) {
      reasons[reason] = true;
      if (reason === 'loading') { placeHelmets(); }
      var box = doc.getElementById(Id);
      if (!box) {
        box = doc.createElement('div');
        box.id = Id;
        Layers.forEach(function (layer) {
          var img = doc.createElement('img');
          img.setAttribute('src', 'proleak/logo-' + layer[0] + '.svg');
          img.setAttribute('data-part', layer[0]);
          img.className = layer[1];
          box.appendChild(img);
        });
        doc.body.appendChild(box);
      }
      place(box);
      run(true);
    }

    function hide(reason) {
      delete reasons[reason];
      if (reason === 'loading') { removeHelmets(); }
      var box = doc.getElementById(Id);
      if (!box) { return; }
      if (count() === 0) { box.parentNode.removeChild(box); run(false); } else { place(box); }
    }

    return { show: show, hide: hide, stickersChanged: stickersChanged, tick: tick, settling: settling };
  }

  return { create: create, level: level };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakLogo; }
