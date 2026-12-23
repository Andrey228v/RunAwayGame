mergeInto(LibraryManager.library, {
  RunAwayReady: function() {
    window.dispatchEvent(new Event('runaway-ready'));
  },
  RunAwayMeasure: function() { return window.runAwayFrame ? 1 : 0; },
  RunAwayFrame: function(bots, coins, allocated) {
    window.runAwayFrame(bots, coins, allocated, HEAPU8.byteLength);
  }
});