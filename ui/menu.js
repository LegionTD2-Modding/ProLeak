// Splices plugin menu entries into the game's menu arrays.
var ProLeakMenu = (function () {
  'use strict';

  function isPromo(it) {
    return !!it && it.name === '' && (it.displayName === '' || it.displayName === undefined || it.displayName === null);
  }

  function indexByName(items, name) {
    for (var i = 0; i < items.length; i++) {
      if (items[i] && items[i].name === name) { return i; }
    }
    return -1;
  }

  function splice(items, entries) {
    var out = items.slice();
    var tail = [];
    var placed = {};            // anchor key -> how many already inserted there
    for (var i = 0; i < entries.length; i++) {
      var e = entries[i];
      var anchor = e.after || e.before;
      var at = anchor ? indexByName(out, anchor) : -1;
      if (at < 0) { tail.push(e.item); continue; }
      var key = (e.after ? 'a:' : 'b:') + anchor;
      var n = placed[key] || 0;
      out.splice(e.after ? at + 1 + n : at, 0, e.item);
      placed[key] = n + 1;
    }
    var promo = -1;
    for (var j = out.length - 1; j >= 0; j--) {
      if (isPromo(out[j])) { promo = j; break; }
    }
    var where = promo < 0 ? out.length : promo;
    Array.prototype.splice.apply(out, [where, 0].concat(tail));
    return out;
  }

  return { splice: splice, isPromo: isPromo };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakMenu; }
