using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace StreetSkate
{
    internal static class RooftopStageBundles
    {
        private static AssetBundle shared;
        private static Uri sharedUri;
        private static UnityWebRequest prefetch;

        internal static IEnumerator Load(Uri directory, string stageId, Action<float> progress, Action<AssetBundle> complete)
        {
            var commonUri = new Uri(directory, RooftopStageDistribution.SharedBundle);
            if (shared == null || sharedUri != commonUri)
            {
                ReleaseShared();
                yield return Download(commonUri, value => progress(value * 0.33f), bundle => shared = bundle, allowPrefetch: false);
                if (shared == null)
                {
                    complete(null);
                    yield break;
                }
                sharedUri = commonUri;
            }

            var stageUri = new Uri(directory, RooftopStageDefinition.BundleName(stageId));
            yield return Download(stageUri, value => progress(0.33f + value * 0.67f), complete);
        }

        internal static void Prefetch(string stageId)
        {
            // Only warm one remote bundle on the results screen. The host manages the disk cache.
            if (prefetch != null) return;

            RooftopStageDistribution settings = RooftopStageDistribution.Load();
            if (settings == null || !settings.RemoteEnabled || !settings.PreloadNextOnResults ||
                !settings.TryGetBundleDirectory(out Uri directory)) return;

            prefetch = CreateRequest(new Uri(directory, RooftopStageDefinition.BundleName(stageId)));
            prefetch.SendWebRequest();
        }

        internal static void CancelPrefetch()
        {
            if (prefetch == null) return;

            if (!prefetch.isDone) prefetch.Abort();
            else if (prefetch.result == UnityWebRequest.Result.Success)
                DownloadHandlerAssetBundle.GetContent(prefetch)?.Unload(true);
            prefetch.Dispose();
            prefetch = null;
        }

        internal static void ReleaseShared()
        {
            if (shared != null) shared.Unload(false);
            shared = null;
            sharedUri = null;
        }

        private static IEnumerator Download(Uri uri, Action<float> progress, Action<AssetBundle> complete, bool allowPrefetch = true)
        {
            UnityWebRequest request;
            if (allowPrefetch && prefetch != null && prefetch.uri == uri &&
                (!prefetch.isDone || prefetch.result == UnityWebRequest.Result.Success))
            {
                request = prefetch;
                prefetch = null;
            }
            else
            {
                if (allowPrefetch) CancelPrefetch();
                request = CreateRequest(uri);
                request.SendWebRequest();
            }

            using (request)
            {
                while (!request.isDone)
                {
                    progress(Mathf.Max(0f, request.downloadProgress));
                    yield return null;
                }

                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning($"[StreetSkate] Stage bundle download failed ({request.responseCode}): {uri.AbsolutePath}");
                    complete(null);
                    yield break;
                }

                complete(DownloadHandlerAssetBundle.GetContent(request));
            }
        }

        private static UnityWebRequest CreateRequest(Uri uri)
        {
            UnityWebRequest request = UnityWebRequestAssetBundle.GetAssetBundle(uri.AbsoluteUri);
            request.timeout = 25;
            return request;
        }
    }
}
