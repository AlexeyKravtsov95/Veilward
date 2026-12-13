using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Veilward.Presentation
{
    // uGUI отправляет Click при отпускании. За время удержания второй палец может сменить рецепт.
    public sealed class EvolutionButton : Button
    {
        private int? _pressedBy;

        public override void OnPointerDown(PointerEventData eventData)
        {
            base.OnPointerDown(eventData);
            if (eventData.button == PointerEventData.InputButton.Left && IsInteractable())
                _pressedBy = eventData.pointerId;
        }

        public override void OnPointerClick(PointerEventData eventData)
        {
            if (_pressedBy != eventData.pointerId) return;
            CancelPress();
            base.OnPointerClick(eventData);
        }

        internal void CancelPress() => _pressedBy = null;

        protected override void OnDisable()
        {
            CancelPress();
            base.OnDisable();
        }
    }
}
