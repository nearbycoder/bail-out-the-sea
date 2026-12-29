// Keeps the sea safe in a browser: a second copy in localStorage, a flush of IndexedDB, and one tab at a time.
mergeInto(LibraryManager.library, {
  $bailS: { me: '', busy: false, again: false, lost: 0, hid: 0, clip: '' },
  BailInit__deps: ['$bailS'],
  BailInit: function () {
    if (bailS.me) return; bailS.me = String(Date.now()) + '-' + Math.floor(Math.random() * 1e9);
    try { localStorage.setItem('bail.tab', bailS.me); } catch (e) {}
    window.addEventListener('storage', function (e) { if (e.key === 'bail.tab' && e.newValue && e.newValue !== bailS.me) bailS.lost = 1; });
    var hide = function () { bailS.hid = 1; try { SendMessage('Game', 'OnApplicationFocus', 0); } catch (e) {} };
    document.addEventListener('visibilitychange', function () { if (document.visibilityState === 'hidden') hide(); });
    window.addEventListener('pagehide', hide);
    window.addEventListener('paste', function (e) { try { var t = e.clipboardData.getData('text'); if (t) bailS.clip = t; } catch (x) {} });
  },
  BailLost__deps: ['$bailS'],
  BailLost: function () { return bailS.lost; },
  BailClaim__deps: ['$bailS'],
  BailClaim: function () { bailS.lost = 0; try { localStorage.setItem('bail.tab', bailS.me); } catch (e) {} },
  BailFlush__deps: ['$bailS'],
  BailFlush: function () {
    if (bailS.busy) { bailS.again = true; return; }
    var go = function () { bailS.busy = true; bailS.again = false; try { FS.syncfs(false, function () { bailS.busy = false; if (bailS.again) go(); }); } catch (e) { bailS.busy = false; } };
    go();
  },
  BailPut: function (k, v) { try { localStorage.setItem(UTF8ToString(k), UTF8ToString(v)); } catch (e) {} },
  BailGet: function (k) { var s = ''; try { s = localStorage.getItem(UTF8ToString(k)) || ''; } catch (e) {} var n = lengthBytesUTF8(s) + 1, p = _malloc(n); stringToUTF8(s, p, n); return p; },
  BailDel: function (k) { try { localStorage.removeItem(UTF8ToString(k)); } catch (e) {} },
  BailPaste__deps: ['$bailS'],
  BailPaste: function () { try { navigator.clipboard.readText().then(function (t) { if (t) bailS.clip = t; }, function () {}); } catch (e) {} },
  BailPasted__deps: ['$bailS'],
  BailPasted: function () { var s = bailS.clip, n = lengthBytesUTF8(s) + 1, p = _malloc(n); bailS.clip = ''; stringToUTF8(s, p, n); return p; },
  BailCopy: function (t) { var s = UTF8ToString(t); try { if (navigator.clipboard) navigator.clipboard.writeText(s); } catch (e) {} }
});
