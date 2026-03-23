// The screen over the whole game while the assets plugins registered load: at the game's start
// before its main menu, and after a plugin loads from the Mods page. It shows ProLeak's logo, the
// line "Precaching ProLeak assets", a bar and how many of the assets have loaded, and takes every
// click until it goes.
var ProLeakPrecache = (function () {
  'use strict';
  var Id = 'proleak-precache';
  var Title = 'Precaching ProLeak assets';

  function create(doc, layers) {
    var fill = null;
    var count = null;

    function remove() {
      var old = doc.getElementById(Id);
      if (old) { old.parentNode.removeChild(old); }
      fill = null;
      count = null;
    }

    function part(className, text) {
      var el = doc.createElement('div');
      el.className = className;
      if (text !== undefined) { el.textContent = text; }
      return el;
    }

    function build() {
      var box = part('proleak-precache');
      box.id = Id;
      var logo = part('proleak-precache-logo');
      (layers || []).forEach(function (layer) {
        var img = doc.createElement('img');
        img.setAttribute('src', layer.src);
        img.setAttribute('data-part', layer.part);
        img.className = layer.className;
        logo.appendChild(img);
      });
      box.appendChild(logo);
      box.appendChild(part('proleak-precache-title', Title));
      var bar = part('proleak-precache-bar');
      fill = bar.appendChild(part('proleak-precache-fill'));
      box.appendChild(bar);
      count = box.appendChild(part('proleak-precache-count'));
      doc.body.appendChild(box);
    }

    // m: { show, done, total }.
    function set(m) {
      if (!m.show) { remove(); return; }
      if (!doc.getElementById(Id)) { build(); }
      var total = Math.max(0, m.total | 0);
      var done = Math.min(total, Math.max(0, m.done | 0));
      fill.style.width = (total > 0 ? Math.round(done * 100 / total) : 0) + '%';
      count.textContent = done + ' of ' + total;
    }

    return { set: set, shown: function () { return !!doc.getElementById(Id); } };
  }

  return { create: create, title: Title };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakPrecache; }
