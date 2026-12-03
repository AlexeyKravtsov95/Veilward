using UnityEngine;

namespace Veilward.Presentation
{
    // Выравнивает 2.5D-плоскость башни на верхней грани строительной плиты InkFlameFoundation.
    // Pivot спрайтов оснований (v = 0.03) лежит на передней кромке 2.5D-силуэта, поэтому без сдвига
    // вдоль -forwardXZ камеры всё пятно контакта уходит в заднюю половину плиты.
    internal static class InkTowerAlignment
    {
        // Смещение передней кромки основания вперёд от центра верхней грани (полуширина верхней грани = 0.413u),
        // чтобы центр опорного пятна совпадал с центром верхней грани плиты без Z-отсечения и бокового дрейфа.
        internal const float BaseContactForwardOffset = 0.28f;

        internal static void AlignBillboard(Transform modelRoot, Transform billboard, Vector3 restLocalPosition, Camera camera)
        {
            if (billboard == null || camera == null) return;
            billboard.rotation = camera.transform.rotation;

            var horizontalForward = camera.transform.forward;
            horizontalForward.y = 0f;
            if (horizontalForward.sqrMagnitude < 1e-6f)
            {
                billboard.localPosition = restLocalPosition;
                return;
            }

            horizontalForward.Normalize();
            var localForward = modelRoot != null
                ? Quaternion.Inverse(modelRoot.rotation) * horizontalForward
                : horizontalForward;
            billboard.localPosition = restLocalPosition - localForward * BaseContactForwardOffset;
        }
    }
}
