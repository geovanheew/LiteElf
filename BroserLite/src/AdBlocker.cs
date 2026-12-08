using System;
using System.Collections.Generic;
using System.Threading;

namespace BroserLite
{
    public static class AdBlocker
    {
        public static bool IsEnabled = true;
        private static long _blockedCount = 0;

        public static long BlockedCount
        {
            get { return Interlocked.Read(ref _blockedCount); }
        }

        public static void IncrementBlocked()
        {
            Interlocked.Increment(ref _blockedCount);
        }

        private static readonly HashSet<string> BlockedDomains = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            // Google Ads & DoubleClick (never youtube.com or googlevideo.com)
            "doubleclick.net",
            "googlesyndication.com",
            "googleadservices.com",
            "google-analytics.com",
            "googletagmanager.com",
            "googletagservices.com",
            "adservice.google.com",
            "adservice.google.com.br",
            "2mdn.net",
            "pagead2.googlesyndication.com",

            // Major Programmatic & Banner Networks
            "adnxs.com",
            "adsrvr.org",
            "amazon-adsystem.com",
            "criteo.com",
            "criteo.net",
            "pubmatic.com",
            "rubiconproject.com",
            "openx.net",
            "casalemedia.com",
            "smartadserver.com",
            "taboola.com",
            "outbrain.com",
            "mgid.com",
            "revcontent.com",
            "teads.tv",
            "moatads.com",
            "sharethrough.com",
            "triplelift.com",
            "indexww.com",
            "33across.com",
            "sovrn.com",
            "lijit.com",
            "media.net",
            "medianet.com",
            "yieldmo.com",
            "zemanta.com",
            "zedo.com",
            "bidswitch.net",
            "adform.net",
            "serving-sys.com",
            "flashtalking.com",
            "SpotXchange.com",

            // Telemetry, Fingerprinting & Heavy Trackers
            "scorecardresearch.com",
            "quantserve.com",
            "hotjar.com",
            "mixpanel.com",
            "mouseflow.com",
            "fullstory.com",
            "clarity.ms",
            "connect.facebook.net",
            "analytics.tiktok.com",
            "ads-twitter.com",
            "bat.bing.com",
            "chartbeat.com",
            "chartbeat.net",
            "newrelic.com",
            "nr-data.net",
            "omtrdc.net",
            "demdex.net",
            "krxd.net",
            "bluekai.com",
            "rlcdn.com",
            "tapad.com",

            // Popup, Popunder, Streaming & Adult Ad Networks
            "popads.net",
            "popcash.net",
            "propellerads.com",
            "adsterra.com",
            "adsterratools.com",
            "exoclick.com",
            "exosrv.com",
            "realsrv.com",
            "juicyads.com",
            "trafficjunky.net",
            "trafficjunky.com",
            "trafficstars.com",
            "ero-advertising.com",
            "plugrush.com",
            "hilltopads.net",
            "clickadu.com",
            "clickaine.com",
            "admaven.com",
            "galaksion.com",
            "mondiad.com",
            "richads.com",
            "evadav.com",
            "bidvertiser.com",
            "tsyndicate.com",
            "twinrdsyn.com",
            "acint.net",
            "betrad.com",
            "adcash.com",
            "propeller-tracking.com",
            "onclkds.com",
            "yllix.com",
            "adtng.com",
            "contentabc.com"
        };

        public static bool ShouldBlockUrl(string url, string pageUrl)
        {
            if (!IsEnabled || string.IsNullOrEmpty(url))
                return false;

            if (url.StartsWith("https://broser.home", StringComparison.OrdinalIgnoreCase) ||
                url.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ||
                url.StartsWith("blob:", StringComparison.OrdinalIgnoreCase))
                return false;

            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri))
                return false;

            string host = uri.Host;
            if (string.IsNullOrEmpty(host))
                return false;

            // O(1) suffix walk: e.g. a.b.doubleclick.net -> b.doubleclick.net -> doubleclick.net
            string check = host;
            while (!string.IsNullOrEmpty(check))
            {
                if (BlockedDomains.Contains(check))
                {
                    IncrementBlocked();
                    return true;
                }
                int dot = check.IndexOf('.');
                if (dot < 0)
                    break;
                check = check.Substring(dot + 1);
            }

            string lowerPath = uri.AbsolutePath.ToLowerInvariant();
            if (lowerPath.Contains("/pagead/") ||
                lowerPath.Contains("/adserver/") ||
                lowerPath.Contains("/popunder") ||
                lowerPath.Contains("/ads/measurement"))
            {
                // Do not block main youtube watch/player endpoints
                if (!host.EndsWith("youtube.com", StringComparison.OrdinalIgnoreCase) || lowerPath.Contains("/pagead/"))
                {
                    IncrementBlocked();
                    return true;
                }
            }

            return false;
        }

        public static string GetDocumentStartScript()
        {
            return @"
(function() {
    if (window.__broserShieldActive) return;
    window.__broserShieldActive = true;

    // 1. Safe Cosmetic Ad Filter (never touches #masthead or #masthead-container!)
    var css = [
        'ytd-ad-slot-renderer',
        'ytd-in-feed-ad-layout-renderer',
        'ytd-banner-promo-renderer',
        'ytd-statement-banner-renderer',
        'ytd-display-ad-renderer',
        'ytd-promoted-sparkles-web-renderer',
        'ytd-promoted-video-renderer',
        'ytd-compact-promoted-video-renderer',
        'ytd-action-companion-ad-renderer',
        'ytd-engagement-panel-section-list-renderer[target-id=""engagement-panel-ads""]',
        '#masthead-ad',
        '#player-ads',
        '.ytp-ad-overlay-container',
        '.ytp-ad-image-overlay',
        'ytm-promoted-sparkles-web-renderer',
        'ins.adsbygoogle',
        'div[id^=""div-gpt-ad""]',
        'div[id^=""google_ads_iframe""]',
        'div[id^=""taboola-""]',
        'div.OUTBRAIN',
        '[data-ad-slot]',
        'iframe[src*=""doubleclick.net""]',
        'iframe[src*=""googlesyndication.com""]',
        'iframe[src*=""exoclick.com""]',
        'iframe[src*=""juicyads.com""]',
        'iframe[src*=""trafficjunky""]'
    ].join(', ') + ' { display: none !important; visibility: hidden !important; height: 0 !important; min-height: 0 !important; pointer-events: none !important; }';

    function injectCss() {
        var root = document.head || document.documentElement;
        if (!root) return false;
        var st = document.createElement('style');
        st.id = 'broser-shield-css';
        st.textContent = css;
        root.appendChild(st);
        return true;
    }
    if (!injectCss()) {
        document.addEventListener('DOMContentLoaded', injectCss, { once: true });
    }

    // 2. YouTube Native Video Ad Auto-Skipper
    if (location.hostname.indexOf('youtube.com') !== -1) {
        var wasAdMuted = false;
        function cleanYouTubeAds() {
            var player = document.getElementById('movie_player');
            var video = document.querySelector('video.html5-main-video');
            var skipBtn = document.querySelector('.ytp-skip-ad-button, .ytp-ad-skip-button, .ytp-ad-skip-button-modern, .ytp-ad-skip-button-slot button');
            if (skipBtn) {
                skipBtn.click();
            }
            if (player && player.classList.contains('ad-showing') && video) {
                if (!video.muted) {
                    video.muted = true;
                    wasAdMuted = true;
                }
                if (isFinite(video.duration) && video.duration > 0 && video.duration < 180) {
                    video.currentTime = video.duration;
                } else {
                    video.playbackRate = 16.0;
                }
            } else if (wasAdMuted && video) {
                video.muted = false;
                wasAdMuted = false;
                if (video.playbackRate > 2) video.playbackRate = 1.0;
            }
        }
        setInterval(cleanYouTubeAds, 450);
    }
})();
";
        }
    }
}
