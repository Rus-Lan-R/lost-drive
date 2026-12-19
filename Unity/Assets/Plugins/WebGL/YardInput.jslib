mergeInto(LibraryManager.library, {
  LostDriveTouch: function () {
    return (window.matchMedia('(pointer: coarse)').matches || navigator.maxTouchPoints > 0) ? 1 : 0;
  }
});

mergeInto(LibraryManager.library, {
  LostDriveLocale: function (existing) {
    return window.yardLanguage ? window.yardLanguage.start(existing) : Math.max(0, existing);
  },
  LostDriveSetLocale: function (index) {
    if (window.yardLanguage) window.yardLanguage.choose(index);
  }
});
