// ProLeak's author on a loading screen: whenever the game's name cards show Kidev, that card
// wears the game's animated Standard Essence shine, as the shop's buttons that spend it do.
var ProLeakStickers = (function () {
  'use strict';
  var Author = /^Kidev(\s|$)/;
  var Shine = 'hud/videos/animations/buttonPE.webm';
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

  function create(doc, every, stop) {
    var timer = null;

    function authors() {
      var stickers = doc.querySelectorAll ? Array.prototype.slice.call(doc.querySelectorAll('.loadingSticker, .loadingStickerSpectator')) : [];
      return stickers.filter(function (s) { return Author.test(nameOf(s)); });
    }

    // Each donor's card gets its animation laid over it; a card gone takes its animation along.
    function look() {
      var cards = authors();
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
      cards.forEach(function (card, i) {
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
          video.setAttribute('src', Shine);
          holder.appendChild(video);
        }
        var r = card.getBoundingClientRect();
        video.style.left = r.left + 'px';
        video.style.top = r.top + 'px';
        video.style.width = r.width + 'px';
        video.style.height = r.height + 'px';
      });
      if (timer === null) { timer = (every || setInterval)(look, LookEvery); }
    }

    return { changed: look };
  }

  return { create: create, nameOf: nameOf };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakStickers; }
