using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Velum.Audio
{
    public sealed class MenuSoundHook : MonoBehaviour, IPointerEnterHandler
    {
        internal MenuAudio Owner;
        private Selectable _selectable;

        private void Awake() => _selectable = GetComponent<Selectable>();

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (Owner != null && _selectable != null && _selectable.interactable) Owner.PlayHover();
        }
    }
}
