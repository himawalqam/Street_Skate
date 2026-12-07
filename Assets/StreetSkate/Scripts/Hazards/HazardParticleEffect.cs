using UnityEngine;

namespace StreetSkate
{
    [DisallowMultipleComponent]
    public sealed class HazardParticleEffect : MonoBehaviour
    {
        [SerializeField] private ParticleSystem prefab;

        private ParticleSystem instance;

        internal ParticleSystem GetInstance()
        {
            if (instance == null && prefab != null)
                instance = Instantiate(prefab, transform, false);

            return instance;
        }
    }
}
