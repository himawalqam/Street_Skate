using System;
using UnityEngine;

namespace StreetSkate
{
    public sealed class RooftopStageDistribution : ScriptableObject
    {
        public const string ResourceName = "Stage Distribution";
        public const string SharedBundle = "campaign-shared.bundle";

        [SerializeField] private string bundleDirectoryUrl;
        [SerializeField] private bool preloadNextOnResults;
        [SerializeField, HideInInspector] private bool remoteEnabled;

        public bool RemoteEnabled => remoteEnabled;
        public bool PreloadNextOnResults => preloadNextOnResults;

        public bool TryGetBundleDirectory(out Uri directory)
        {
            directory = null;
            if (string.IsNullOrWhiteSpace(bundleDirectoryUrl) ||
                !Uri.TryCreate(bundleDirectoryUrl.Trim(), UriKind.Absolute, out Uri configured) ||
                configured.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(configured.Query) ||
                !string.IsNullOrEmpty(configured.Fragment) || !string.IsNullOrEmpty(configured.UserInfo))
                return false;

            directory = new Uri(configured.AbsoluteUri.TrimEnd('/') + "/", UriKind.Absolute);
            return true;
        }

        internal static RooftopStageDistribution Load() => Resources.Load<RooftopStageDistribution>(ResourceName);
    }
}
