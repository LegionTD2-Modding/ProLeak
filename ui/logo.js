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

  function create(doc) {
    var reasons = {};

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
      var box = doc.getElementById(Id);
      if (!box) { return; }
      if (count() === 0) { box.parentNode.removeChild(box); } else { place(box); }
    }

    return { show: show, hide: hide };
  }

  return { create: create };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakLogo; }
