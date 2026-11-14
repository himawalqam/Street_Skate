using UnityEngine;
using UnityEngine.EventSystems;

namespace StreetSkate
{
    /// <summary>
    /// 挂在「开 / 关」状态图上：点击时把所属开关直接设为目标状态。
    /// 拦截点击事件，避免父级 Button 再把状态反转一次。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RooftopAudioToggleBadge : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private bool turnOn = true;
        private RooftopAudioToggle owner;

        private void Awake()
        {
            owner = GetComponentInParent<RooftopAudioToggle>(true);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (owner != null) owner.SetState(turnOn);
        }
    }
}
