mergeInto(LibraryManager.library, {
  SLDownloadText: function (namePtr, textPtr) {
    var link = document.createElement('a');
    link.href = URL.createObjectURL(new Blob([UTF8ToString(textPtr)], { type: 'text/csv' }));
    link.download = UTF8ToString(namePtr);
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    setTimeout(function () { URL.revokeObjectURL(link.href); }, 1000);
  }
});
