using UnityEngine;

namespace StreetSkate
{
    public sealed class RooftopStageDefinition : ScriptableObject
    {
        internal const string ResourceFolder = "Campaign Stages/";

        [SerializeField] private string stageId;
        [SerializeField] private GameObject stagePrefab;

        internal string StageId => stageId;
        internal GameObject StagePrefab => stagePrefab;
    }
}
