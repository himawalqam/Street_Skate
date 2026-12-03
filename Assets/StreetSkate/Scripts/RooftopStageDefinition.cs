using UnityEngine;

namespace StreetSkate
{
    public sealed class RooftopStageDefinition : ScriptableObject
    {
        public const string ResourceFolder = "Campaign Stages/";

        [SerializeField] private string stageId;
        [SerializeField] private GameObject stagePrefab;

        public string StageId => stageId;
        public GameObject StagePrefab => stagePrefab;

        public static string BundleName(string id) => $"stage-{id.ToLowerInvariant()}.bundle";
    }
}
