mergeInto(LibraryManager.library, {
  BailSoundBegin__deps: ['$WEBAudio'],
  BailSoundBegin: function () {
    var ctx = function () { return (typeof WEBAudio !== 'undefined' && WEBAudio.audioContext) ? WEBAudio.audioContext : null; };
    var wake = function () { var c = ctx(); if (c && c.state !== 'running' && !document.hidden) { var p = c.resume(); if (p && p.catch) p.catch(function () {}); } };
    ['pointerdown', 'pointerup', 'touchend', 'mousedown', 'keydown', 'click'].forEach(function (n) { window.addEventListener(n, wake, { capture: true, passive: true }); });
    document.addEventListener('visibilitychange', function () { var c = ctx(); if (!c) return; if (document.hidden) { if (c.state === 'running') c.suspend(); } else wake(); });
  },
  BailSoundRunning__deps: ['$WEBAudio'],
  BailSoundRunning: function () { return (typeof WEBAudio !== 'undefined' && WEBAudio.audioContext && WEBAudio.audioContext.state === 'running') ? 1 : 0; }
});
