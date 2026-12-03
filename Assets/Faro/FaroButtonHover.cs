using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Faro
{
    [RequireComponent(typeof(Button))]
    internal sealed class FaroButtonHover : MonoBehaviour, IPointerEnterHandler
    {
        private Button button;
        public Action play;

        private void Awake() => button = GetComponent<Button>();

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (button.IsInteractable()) play?.Invoke();
        }
    }
}
