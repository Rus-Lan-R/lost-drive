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

mergeInto(LibraryManager.library, {
  LostDriveRecord: function (yard, sold, level, disks, awards, found, json, flush) {
    if (window.yardOnline) window.yardOnline.record({
      yard: UTF8ToString(yard), sold: sold, level: level, disks: disks, awards: awards, found: !!found
    }, UTF8ToString(json), !!flush);
  },
  LostDriveOfferAccount: function (returning) {
    return window.yardOnline && window.yardOnline.offer && window.yardOnline.offer(!!returning) ? 1 : 0;
  },
  LostDriveBoard: function (open) {
    if (!window.yardOnline) return 0;
    if (open) window.yardOnline.open();
    return window.yardOnline.active() ? 1 : 0;
  }
});
