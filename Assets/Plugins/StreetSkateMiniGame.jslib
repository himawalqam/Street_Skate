mergeInto(LibraryManager.library, {
    StreetSkateIsTouchDevice: function () {
        try {
            if (typeof tap !== "undefined" && typeof tap.getSystemInfoSync === "function") {
                var info = tap.getSystemInfoSync();
                var platform = info && String(info.platform).toLowerCase();
                if (platform === "android" || platform === "ios") return 1;
            }
        } catch (error) {
            // Unity's own device classification remains available.
        }
        return 0;
    },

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

    StreetSkatePresentHome: function () {
        var game = typeof GameGlobal !== "undefined" ? GameGlobal : null;
        var browser = typeof window !== "undefined" ? window : null;
        var sdk = (game && game.TJWASMSDK) || (browser && browser.TJWASMSDK);
        var manager = (game && game.manager) || (browser && browser.manager);
        if (game && !manager) return 0;
        if (!sdk && !manager) return typeof tap === "undefined" && typeof tj === "undefined" ? 1 : 0;

        var host = game || browser;
        var state = host.StreetSkateStartup || (host.StreetSkateStartup = { shown: false, reported: false });
        try {
            if (!state.shown) {
                if (sdk && typeof sdk.TJHideLoadingPage === "function") {
                    sdk.TJHideLoadingPage();
                } else if (manager && typeof manager.hideLoadingPage === "function") {
                    manager.hideLoadingPage();
                } else {
                    return 0;
                }
                state.shown = true;
            }
        } catch (error) {
            if (!state.warnedHide) console.warn("[StreetSkate] Loading cover could not be closed yet", error);
            state.warnedHide = true;
            return 0;
        }

        try {
            if (!state.reported) {
                if (sdk && typeof sdk.TJReportGameStart === "function") {
                    sdk.TJReportGameStart();
                } else if (manager && typeof manager.reportCustomLaunchInfo === "function") {
                    manager.reportCustomLaunchInfo();
                } else {
                    return 0;
                }
                state.reported = true;
            }
            return 1;
        } catch (error) {
            if (!state.warnedReport) console.warn("[StreetSkate] Startup report unavailable", error);
            state.warnedReport = true;
            return 0;
        }
    }
});
