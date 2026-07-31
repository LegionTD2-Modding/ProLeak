// Who gave to ProLeak, on a loading screen: whenever the game's name cards show one of them, that
// card wears the game's animation they were given (one of the game's own, from its animations
// folder), as the shop's buttons wear theirs. The donors come from the donors file the authority
// file links to; until it is read, no card wears one.
var ProLeakStickers = (function () {
  'use strict';
  var Folder = 'hud/videos/animations/';
  // A bare file name of the game's animations: nothing else is ever loaded.
  var Animation = /^[A-Za-z0-9_-]{1,64}\.webm$/;
  var HolderId = 'proleak-sticker-shines';
  var LookEvery = 250;

  // The name a card shows: its name line's last part (the flag before it carries a tooltip).
  function nameOf(sticker) {
    var line = sticker.querySelector ? sticker.querySelector('.loadingStickerName') : null;
    if (!line) { return ''; }
    var kids = line.children || [];
    var last = kids.length ? kids[kids.length - 1] : line;
    return String(last.textContent || '').trim();
  }

  // A card shows a donor's name: the name alone, or followed by a space (a party mark, a rank).
  function shows(shown, name) {
    return shown === name || (shown.indexOf(name) === 0 && /\s/.test(shown.charAt(name.length)));
  }

  function create(doc, every, stop) {
    var timer = null;
    var donors = [];

    // Each card that shows a donor, with the animation it wears.
    function worn() {
      if (!donors.length) { return []; }
      var stickers = doc.querySelectorAll ? Array.prototype.slice.call(doc.querySelectorAll('.loadingSticker, .loadingStickerSpectator')) : [];
      var found = [];
      stickers.forEach(function (s) {
        var shown = nameOf(s);
        var donor = donors.filter(function (d) { return shows(shown, d.name); })[0];
        if (donor) { found.push({ card: s, src: Folder + donor.animation }); }
      });
      return found;
    }

    // Each donor's card gets its animation laid over it; a card gone takes its animation along.
    function look() {
      var cards = worn();
      var holder = doc.getElementById(HolderId);
      if (!cards.length) {
        if (holder && holder.parentNode) { holder.parentNode.removeChild(holder); }
        if (timer !== null) {
          (stop || clearInterval)(timer);
          timer = null;
        }
        return;
      }
      if (!holder) {
        holder = doc.createElement('div');
        holder.id = HolderId;
        holder.className = 'proleak-sticker-shines';
        doc.body.appendChild(holder);
      }
      while (holder.children.length > cards.length) { holder.removeChild(holder.children[holder.children.length - 1]); }
      cards.forEach(function (c, i) {
        var video = holder.children[i];
        if (!video) {
          video = doc.createElement('video');
          video.className = 'proleak-sticker-shine';
          video.muted = true;
          video.autoplay = true;
          video.loop = true;
          video.setAttribute('muted', '');
          video.setAttribute('autoplay', '');
          video.setAttribute('loop', '');
          holder.appendChild(video);
        }
        // Set again only when the card's donor changed, so the animation plays on.
        if (video.proleakSrc !== c.src) {
          video.proleakSrc = c.src;
          video.setAttribute('src', c.src);
        }
        var r = c.card.getBoundingClientRect();
        video.style.left = r.left + 'px';
        video.style.top = r.top + 'px';
        video.style.width = r.width + 'px';
        video.style.height = r.height + 'px';
      });
      if (timer === null) { timer = (every || setInterval)(look, LookEvery); }
    }

    // The donors file was read: each { name, animation }; one without both, or with anything but
    // a bare .webm file name, is left out.
    function set(list) {
      donors = (list || []).filter(function (d) {
        return d && typeof d.name === 'string' && d.name.trim().length > 0 && typeof d.animation === 'string' && Animation.test(d.animation);
      }).map(function (d) { return { name: d.name.trim(), animation: d.animation }; });
      look();
    }

    return { changed: look, donors: set };
  }

  return { create: create, nameOf: nameOf, shows: shows };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakStickers; }
