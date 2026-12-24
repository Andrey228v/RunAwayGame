mergeInto(LibraryManager.library, {
  RunAwayAccount: function() {
    var p = window.runAwayProfile;
    return p ? stringToNewUTF8(p.id) : 0;
  },
  RunAwayLoad: function() {
    var p = window.runAwayProfile;
    return p && p.save ? stringToNewUTF8(p.save) : 0;
  },
  RunAwaySave: function(value) {
    if (window.runAwaySave) window.runAwaySave(UTF8ToString(value));
  },
  RunAwayRecords: function(cups, time) {
    if (window.runAwayRecords) window.runAwayRecords(cups, time);
  },
  RunAwayReady: function() {
    window.dispatchEvent(new Event('runaway-ready'));
  },
  RunAwayMeasure: function() { return window.runAwayFrame ? 1 : 0; },
  RunAwayFrame: function(bots, coins, allocated) {
    window.runAwayFrame(bots, coins, allocated, HEAPU8.byteLength);
  }
});