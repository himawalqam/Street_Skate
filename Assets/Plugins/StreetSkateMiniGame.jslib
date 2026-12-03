mergeInto(LibraryManager.library, {
    StreetSkateReadPreference: function (key) {
        if (typeof tap === "undefined" || typeof tap.getStorageSync !== "function") return 0;

        try {
            var value = tap.getStorageSync("StreetSkatePrefs:" + UTF8ToString(key));
            if (typeof value !== "string" || !value.length) return 0;

            var size = lengthBytesUTF8(value) + 1;
            var buffer = _malloc(size);
            if (!buffer) return 0;

            stringToUTF8(value, buffer, size);
            return buffer;
        } catch (error) {
            console.warn("[StreetSkate] Unable to read a TapTap preference", error);
            return 0;
        }
    },

    StreetSkateWritePreference: function (key, value) {
        if (typeof tap === "undefined" || typeof tap.setStorageSync !== "function") return 0;

        try {
            tap.setStorageSync("StreetSkatePrefs:" + UTF8ToString(key), UTF8ToString(value));
            return 1;
        } catch (error) {
            console.warn("[StreetSkate] Unable to write a TapTap preference", error);
            return 0;
        }
    },

    StreetSkateReportHomeReady: function () {
        if (typeof window === "undefined" || !window.TJWASMSDK ||
            typeof window.TJWASMSDK.TJReportGameStart !== "function") return;

        try {
            window.TJWASMSDK.TJReportGameStart();
        } catch (error) {
            console.warn("[StreetSkate] Startup report unavailable", error);
        }
    }
});
