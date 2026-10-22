// The game's settings make a slider of its rangeSlider library for each range option every time
// they open, and leave it when they close: each one keeps listening to the window's size and to
// every press on the page. At the next resize, every slider of a closed settings page measures a
// handle that is no longer in the page, and the library throws "null is not an object (evaluating
// 'e.offsetWidth')" once per slider, which spends the game's five logged errors of the session.
//
// ProLeak keeps each slider the library makes and destroys the ones whose input left the page:
// when the library would measure one, and when the settings make their next sliders.
var ProLeakSliders = (function () {
  'use strict';

  function inPage(doc, el) {
    for (var node = el; node; node = node.parentNode) {
      if (node === doc) { return true; }
    }
    return false;
  }

  // win: the game's page, with its rangeSlider library. Returns false when the library is not
  // the one this patch knows.
  function install(win) {
    var Slider = win.rangeSlider;
    var proto = Slider && Slider.prototype;
    if (!proto || typeof Slider.create !== 'function' || typeof proto._update !== 'function'
      || typeof proto.destroy !== 'function') {
      return false;
    }
    var doc = win.document;
    var kept = [];

    // The library's destroy forgets every slider's presses on the page at the first one it
    // destroys, so each slider's are taken off here. It also takes the slider's markup out of its
    // parent; a slider whose markup has no parent any more has nothing left to take out.
    function destroy(slider) {
      var starts = (slider.options && slider.options.startEvent) || [];
      for (var i = 0; i < starts.length; i++) {
        doc.removeEventListener(starts[i], slider._startEventListener, false);
      }
      if (slider.range && !slider.range.parentNode) { slider.range = null; }
      slider.destroy();
      kept = kept.filter(function (k) { return k !== slider; });
    }

    function sweep() {
      kept.filter(function (k) { return !inPage(doc, k.element); }).forEach(destroy);
    }

    var update = proto._update;
    proto._update = function () {
      if (this.element && !inPage(doc, this.element)) {
        destroy(this);
        return;
      }
      return update.apply(this, arguments);
    };

    var create = Slider.create;
    Slider.create = function (elements) {
      sweep();
      var result = create.apply(this, arguments);
      var list = elements && elements.length ? elements : [elements];
      for (var i = 0; i < list.length; i++) {
        var slider = list[i] && list[i].rangeSlider;
        if (slider && kept.indexOf(slider) < 0) { kept.push(slider); }
      }
      return result;
    };
    return true;
  }

  return { install: install, inPage: inPage };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakSliders; }
