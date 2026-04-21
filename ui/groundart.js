// What each kind of ground item looks like, laid out at its box's size (ground.js lays the box on
// the map): a fighter's icon filling its square; a leak (LEAK over the percent in red, or the
// proleak emote over it in white); a player's name card as the loading screen draws it; crossed
// swords in a player's colour; and a plugin's text, picture or black board. Every text from a
// recording or a plugin is set as text.
var ProLeakGroundArt = (function () {
  'use strict';
  // A path inside the game's images: no way out of the folder, no markup.
  var Path = /^(?!.*\.\.)[A-Za-z0-9_ .\/-]+$/;
  var Country = /^[a-z]{2}$/;
  var Color = /^#[0-9a-fA-F]{3,8}$/;

  function create(game) {
    var g = game || {};

    function el(doc, tag, className, text) {
      var e = doc.createElement(tag);
      if (className) { e.className = className; }
      if (text !== undefined) { e.textContent = text; }
      return e;
    }

    function image(doc, src, className) {
      var img = el(doc, 'img', className);
      img.setAttribute('src', src);
      return img;
    }

    function fighter(doc, data) {
      if (!Path.test(data.image || '')) { return null; }
      return image(doc, 'hud/img/' + data.image, 'proleak-ground-fighter' + (data.opener ? ' proleak-board-opener' : ''));
    }

    function leak(doc, data, w, h) {
      var box = el(doc, 'div', 'proleak-ground-leak-box' + (data.pro ? ' pro' : ''));
      if (data.pro) {
        var emote = box.appendChild(image(doc, 'hud/img/emotesbig/proleak.png', 'proleak-ground-leak-emote'));
        emote.style.height = Math.round(h * 0.6) + 'px';
      } else {
        box.appendChild(el(doc, 'div', 'proleak-ground-leak-word', 'LEAK')).style.fontSize = Math.round(h * 0.42) + 'px';
      }
      box.appendChild(el(doc, 'div', 'proleak-ground-leak-percent', String(Math.round(Number(data.percent) || 0)) + '%')).style.fontSize = Math.round(h * 0.3) + 'px';
      return box;
    }

    // As the game's loading screen draws a name card: its rank class and border, avatar frame, flag.
    function card(doc, data) {
      var ratingClass = g.ratingClass ? g.ratingClass(data.lastSeasonRating || 0) : 'rating-none';
      var sticker = el(doc, 'div', 'loadingSticker done proleak-ground-card ' + ratingClass);
      var border = g.border ? g.border(ratingClass) : null;
      if (data.showRanks && border && Path.test(border)) { sticker.appendChild(image(doc, border, 'loadingBorder')); }
      var names = sticker.appendChild(el(doc, 'div', 'loadingStickerNameContainer'));
      if (data.guild) { names.appendChild(el(doc, 'div', 'loadingStickerGuild', data.guild)); }
      var line = names.appendChild(el(doc, 'div', 'loadingStickerName'));
      if (Country.test(data.countryCode || '')) { line.appendChild(el(doc, 'span', 'flag-icon flag-icon-' + data.countryCode)); }
      var name = line.appendChild(el(doc, 'span', '', ' ' + (data.name || '')));
      if (Color.test(data.color || '')) { name.style.color = data.color; }
      names.appendChild(el(doc, 'div', 'loadingStickerTagline', data.tagline || ''));
      var picture = sticker.appendChild(el(doc, 'div', 'loadingStickerImageContainer'));
      var frame = picture.appendChild(el(doc, 'div', g.stacksClass ? g.stacksClass(data.avatarStacks || 0) : ''));
      if (Path.test(data.image || '')) { frame.appendChild(image(doc, 'hud/img/' + data.image, 'loadingStickerImage')); }
      return sticker;
    }

    function swords(doc, data) {
      var disc = el(doc, 'div', 'proleak-ground-swords');
      if (Color.test(data.color || '')) { disc.style.backgroundColor = data.color; }
      disc.appendChild(image(doc, 'hud/img/ui/attack_wht.png'));
      return disc;
    }

    return { fighter: fighter, leak: leak, card: card, swords: swords };
  }

  return { create: create };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakGroundArt; }
