mergeInto(LibraryManager.library, {
  RunAwayConsumeTab: function() {
    var pressed = window.runAwayTab;
    window.runAwayTab = false;
    return pressed ? 1 : 0;
  },
  RunAwayTrack: function(action, from, target, deaths, ms, skipped, resumed, goal) {
    if (window.runAwayTrack) window.runAwayTrack(UTF8ToString(action), from, target, deaths, ms, skipped, resumed, UTF8ToString(goal));
  },
  RunAwayReplay: function() { return window.runAwayReplay && window.runAwayReplay() ? 1 : 0; },
  RunAwayCurrency: function(index,slot,x,y,w,h) {
    if (window.runAwayCurrency) window.runAwayCurrency(index,slot,x,y,w,h);
  },
  RunAwayPremium: function(slot) { window.runAwayPremium(slot); },
  RunAwayHasVideo: function() { return window.runAwayVideo ? 1 : 0; },
  RunAwayShowVideo: function(placement) { window.runAwayVideo(UTF8ToString(placement)); },
  RunAwayLanguage: function() {
    return window.runAwayLanguage === "ru" ? 0 : window.runAwayLanguage === "tr" ? 2 : 1;
  },
  RunAwayAccount__deps: ['$stringToNewUTF8'],
  RunAwayAccount: function() {
    var p = window.runAwayProfile;
    return p ? stringToNewUTF8(p.id) : 0;
  },
  RunAwayLoad__deps: ['$stringToNewUTF8'],
  RunAwayLoad: function() {
    var p = window.runAwayProfile;
    return p && p.save ? stringToNewUTF8(p.save) : 0;
  },
  RunAwayPreferCloud: function() {
    return window.runAwayProfile && window.runAwayProfile.preference || 0;
  },
  RunAwaySave: function(value) {
    if (window.runAwaySave) window.runAwaySave(UTF8ToString(value));
  },
  RunAwayRecords: function(cups, time) {
    if (window.runAwayRecords) window.runAwayRecords(cups, time);
  },
  RunAwayInspectTouch: function() { return window.runAwayPose ? 1 : 0; },
  RunAwayPose: function(x,y,z,yaw,pitch,radius) {
    if (window.runAwayPose) window.runAwayPose(x,y,z,yaw,pitch,radius);
  },
  RunAwayReady: function() {
    window.dispatchEvent(new Event('runaway-ready'));
  },
  RunAwayMeasure: function() { return window.runAwayFrame ? 1 : 0; },
  RunAwayFrame: function(bots, coins, allocated) {
    window.runAwayFrame(bots, coins, allocated, HEAPU8.byteLength);
  }
});