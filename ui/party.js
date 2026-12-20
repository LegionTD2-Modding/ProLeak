// The ProLeak lobby in the game's party bar. While the player is in a lobby, the bar lists its
// members (the leader first) in place of the official party, its rating label gives way to the
// ProLeak helmet and "ProLeak lobby", and the bar's Remove, Leave and invite act on the lobby. The
// official party the game reports meanwhile is kept and shows again once the player leaves. With
// another player in the lobby, the official play buttons are disabled.
var ProLeakParty = (function () {
  'use strict';
  var Locked = 'Leave your ProLeak lobby to play this';
  var MarkClass = 'proleak-party-mark';
  var BodyClass = 'proleak-party';
  // What the game's refreshParty handler sets from the party it is given (bindings.js).
  var Fields = ['party', 'partyLeader', 'partyPlayFabIds', 'partyDisplayNames', 'partySizeLimit', 'partyLeaderEnabled'];
  var LobbySize = 8;
  // The game's calls that start or join an official game, whichever screen they come from.
  var OfficialStarts = { OnTrySearchGame: true, OnPlayAgain: true, OnAcceptCustomGameInvite: true, OnTryJoinCustomGame: true };

  // The globalState party fields for a party list, as the game's handler sets them.
  function fieldsFor(party) {
    var list = party || [];
    var ids = [];
    var names = [];
    for (var i = 0; i < list.length; i++) {
      ids.push(list[i].playFabId);
      names.push(list[i].name);
    }
    return { party: list, partyLeader: list.length > 0 ? list[0].playFabId : '', partyPlayFabIds: ids, partyDisplayNames: names };
  }

  // `win` holds bindings and globalState, `engine` is the game's, `send` posts to ProLeak.
  function create(win, engine, send) {
    var holder = win.bindings;
    var active = false;
    var locked = false;
    var members = [];
    var official = null;
    var saved = null;
    var real = null;

    function state() { return win.globalState || null; }

    function draw(party) {
      if (typeof real === 'function') {
        try { real(party); } catch (e) { /* the bar keeps what it showed */ }
      }
      later(mark);
    }

    function later(fn) {
      if (typeof win.setTimeout === 'function') { win.setTimeout(fn, 0); } else { fn(); }
    }

    // The lobby's members in the game's globalState, so the game's own menus act on them.
    function apply() {
      var gs = state();
      if (!gs) { return; }
      var f = fieldsFor(members);
      for (var k in f) { if (Object.prototype.hasOwnProperty.call(f, k)) { gs[k] = f[k]; } }
      gs.partySizeLimit = LobbySize;
      gs.partyLeaderEnabled = true;
    }

    function restore() {
      var gs = state();
      if (!gs || !saved) { return; }
      gs.partySizeLimit = saved.partySizeLimit;
      gs.partyLeaderEnabled = saved.partyLeaderEnabled;
      var f = fieldsFor(official !== null ? official : saved.party);
      for (var k in f) { if (Object.prototype.hasOwnProperty.call(f, k)) { gs[k] = f[k]; } }
      saved = null;
    }

    // The game calls this with each official party; the sidebar assigns its own each time it mounts.
    function relay(party) {
      if (active) {
        official = party;
        draw(members);
      } else {
        draw(party);
      }
    }
    if (holder) {
      var current = holder.refreshParty;
      real = typeof current === 'function' ? current : null;
      try {
        Object.defineProperty(holder, 'refreshParty', {
          configurable: true,
          get: function () { return relay; },
          set: function (fn) { real = typeof fn === 'function' ? fn : null; },
        });
      } catch (e) { real = null; }
    }
    // The game's handler sets globalState from the official party after drawing it: put the lobby back.
    if (engine && typeof engine.on === 'function') {
      engine.on('refreshParty', function (party) {
        official = party;
        if (active) { apply(); }
      });
    }

    // The bar's label: the helmet and "ProLeak lobby" in place of the rating.
    function mark() {
      var doc = win.document;
      var tools = doc && doc.getElementById ? doc.getElementById('PartyTools') : null;
      if (doc && doc.body) { setClass(doc.body, BodyClass, active); }
      if (!tools) { return; }
      var found = null;
      var kids = tools.children || [];
      for (var i = 0; i < kids.length; i++) {
        if ((' ' + (kids[i].className || '') + ' ').indexOf(' ' + MarkClass + ' ') >= 0) { found = kids[i]; }
      }
      if (!active) {
        if (found) { tools.removeChild(found); }
        return;
      }
      if (found) { return; }
      var box = doc.createElement('div');
      box.className = MarkClass;
      var helmet = doc.createElement('span');
      helmet.className = 'proleak-party-helmet';
      ['a', 'b', 'c'].forEach(function (part) {
        var img = doc.createElement('img');
        img.setAttribute('src', 'proleak/bot-' + part + '.svg');
        helmet.appendChild(img);
      });
      box.appendChild(helmet);
      var label = doc.createElement('span');
      label.className = 'proleak-party-label';
      label.textContent = 'ProLeak lobby';
      box.appendChild(label);
      tools.appendChild(box);
    }

    function setClass(node, name, on) {
      var others = (node.className || '').split(' ').filter(function (c) { return c && c !== name; });
      node.className = (on ? others.concat([name]) : others).join(' ');
    }

    // The lobby as ProLeak last sent it: whether the player is in one, whether official play is
    // locked, and its members, the leader first. Returns whether the lock changed.
    function set(m) {
      var was = active;
      var wasLocked = locked;
      members = (m && m.members) || [];
      active = !!(m && m.active);
      locked = active && !!m.lock;
      var gs = state();
      if (active && !was && gs) {
        saved = {};
        for (var i = 0; i < Fields.length; i++) { saved[Fields[i]] = gs[Fields[i]]; }
        if (official === null) { official = gs.party || null; }
      }
      if (active) {
        apply();
        draw(members);
      } else if (was) {
        restore();
        draw(official || []);
      }
      // A search started before the others came is cancelled as the game's own button does.
      if (locked && !wasLocked && gs && gs.searchingForMatch) { engine.trigger('tryCancelSearchGame'); }
      return locked !== wasLocked;
    }

    function steamOf(playFabId) {
      for (var i = 0; i < members.length; i++) {
        if (members[i].playFabId === playFabId) { return members[i].steam; }
      }
      return '';
    }

    // The bar's party calls, on their way to the game: while in a lobby they act on it. Returns
    // true when the call is handled here and must not reach the game.
    function call(name, args) {
      if (name === 'OnAcceptPartyInvite' && active) {
        // An official party and a ProLeak lobby exclude each other.
        send({ op: 'lobby.party.act', id: 'core/party', action: 'leave' });
        return false;
      }
      if (!active) { return false; }
      if (locked && OfficialStarts[name] === true) {
        engine.trigger('displayClientNotification', 'Multiplayer', Locked, 5);
        return true;
      }
      if (name === 'OnRemoveFromParty') {
        send({ op: 'lobby.party.act', id: 'core/party', action: 'remove', steam: steamOf(args[0]) });
        return true;
      }
      if (name === 'OnLeaveParty') {
        send({ op: 'lobby.party.act', id: 'core/party', action: 'leave' });
        return true;
      }
      if (name === 'OnSendPartyInvite') {
        send({ op: 'lobby.party.act', id: 'core/party', action: 'invite' });
        return true;
      }
      return false;
    }

    // The bar's "+" asks the game for a name to invite: in a lobby it opens ProLeak's picker instead.
    function trigger(name) {
      if (name === 'searchPartyInvite' && active) {
        send({ op: 'lobby.party.act', id: 'core/party', action: 'invite' });
        return true;
      }
      return false;
    }

    // A play menu's items, the official ones disabled while the lock holds (ProLeak's cards stay).
    function lock(items) {
      if (!locked || !items) { return items; }
      for (var i = 0; i < items.length; i++) {
        if (items[i] && !items[i].proleak) {
          items[i].disabled = true;
          items[i].disabledTooltip = Locked;
        }
      }
      return items;
    }

    return { set: set, call: call, trigger: trigger, lock: lock, mark: mark,
      active: function () { return active; }, locked: function () { return locked; } };
  }

  var api = { create: create, Locked: Locked };
  if (typeof module !== 'undefined' && module.exports) { module.exports = api; }
  return api;
}());
