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
  // One synchronous replacement, so a quota failure keeps the last checkpoint.
  LostDriveStoreWorld: function (key, json) {
    try {
      localStorage.setItem(UTF8ToString(key), UTF8ToString(json));
      return 1;
    } catch (e) { return 0; }
  },
  LostDriveReadWorld: function (key) {
    try {
      var data = localStorage.getItem(UTF8ToString(key));
      if (!data) return 0;
      var size = lengthBytesUTF8(data) + 1;
      var ptr = _malloc(size);
      stringToUTF8(data, ptr, size);
      return ptr;
    } catch (e) { return 0; }
  },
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
