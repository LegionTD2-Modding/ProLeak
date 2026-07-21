// The sends a lane receives, over its cave: the game's page draws an icon for each mercenary and
// king upgrade; ProLeak's copy of it draws each kind once, its count over the icon's bottom right
// corner in a thick black outline, as the watching boards count them. The mythium sent stays
// above, as the game shows it.
var ProLeakCaveIcons = (function () {
  'use strict';
  var Path = /^(?!.*\.\.)[A-Za-z0-9_ .\/-]+$/;
  // Each icon this wide; its count over its corner in a thick black outline, no box behind it.
  var IconPixels = 112;
  var Outline = ['-3px -3px', '3px -3px', '-3px 3px', '3px 3px', '0 -3px', '0 3px', '-3px 0', '3px 0'].map(function (o) { return o + ' 0 #000'; })
    .concat(['0 0 6px #000']).join(', ');

  // The icons, each kind once with how many times it came, in the order each kind first came.
  function group(icons) {
    var out = [];
    var at = {};
    (icons || []).forEach(function (icon) {
      if (typeof icon !== 'string' || !Path.test(icon)) { return; }
      if (at[icon] === undefined) {
        at[icon] = out.length;
        out.push({ icon: icon, count: 0 });
      }
      out[at[icon]].count++;
    });
    return out;
  }

  function draw(doc, root, icons, mythium) {
    while (root.firstChild) { root.removeChild(root.firstChild); }
    var box = doc.createElement('div');
    box.id = 'MercenaryCaveIcons';
    if (mythium > 0) {
      var text = box.appendChild(doc.createElement('div'));
      text.className = 'mythium-text';
      var gem = text.appendChild(doc.createElement('img'));
      gem.setAttribute('src', 'hud/img/icons/Mythium.png');
      var amount = text.appendChild(doc.createElement('span'));
      amount.textContent = ' ' + Math.round(mythium);
    }
    group(icons).forEach(function (g) {
      var sent = box.appendChild(doc.createElement('span'));
      sent.className = 'proleak-cave-sent';
      var img = sent.appendChild(doc.createElement('img'));
      img.setAttribute('src', 'hud/img/' + g.icon);
      var count = sent.appendChild(doc.createElement('span'));
      count.className = 'proleak-cave-count';
      count.textContent = String(g.count);
    });
    root.appendChild(box);
  }

  // Takes the page over from the game's own drawing: what the game sends is drawn here instead.
  function install(doc, engine, reactDom) {
    var root = doc.getElementById('main');
    if (!root || !engine || !engine.on) { return false; }
    if (reactDom && reactDom.unmountComponentAtNode) {
      try { reactDom.unmountComponentAtNode(root); } catch (e) { /* the page is drawn over */ }
    }
    var style = doc.createElement('style');
    style.textContent = '.proleak-cave-sent { position: relative; display: inline-block; margin: 2px; line-height: 0; }'
      + '.proleak-cave-sent img { border: 2px solid rgba(0, 0, 0, 0.75); width: ' + IconPixels + 'px; }'
      + '.proleak-cave-count { position: absolute; right: 4px; bottom: 2px; font-size: 44px; line-height: 44px; font-weight: bold;'
      + ' color: #fff; text-shadow: ' + Outline + '; }';
    (doc.head || doc.body).appendChild(style);
    draw(doc, root, [], 0);
    engine.on('updateMercenaryIcons', function (icons, mythium) { draw(doc, root, icons, mythium); });
    return true;
  }

  return { group: group, install: install, draw: draw };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakCaveIcons; }
