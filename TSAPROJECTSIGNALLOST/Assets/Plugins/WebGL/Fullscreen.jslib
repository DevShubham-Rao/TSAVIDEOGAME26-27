mergeInto(LibraryManager.library, {
  SLSetFullscreen: function (on) {
    var canvas = Module['canvas'], enter = canvas.requestFullscreen || canvas.webkitRequestFullscreen;
    var exit = document.exitFullscreen || document.webkitExitFullscreen, change;
    if (on && enter) change = enter.call(canvas); // iPhones have no fullscreen
    else if (!on && exit && (document.fullscreenElement || document.webkitFullscreenElement)) change = exit.call(document);
    if (change && change.catch) change.catch(function (e) { console.warn('Fullscreen: ' + e.message); });
  }
});
