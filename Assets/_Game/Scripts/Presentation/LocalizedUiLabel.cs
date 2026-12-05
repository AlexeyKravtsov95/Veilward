using UnityEngine;
using UnityEngine.UI;

namespace Veilward.Presentation
{
    [DisallowMultipleComponent, RequireComponent(typeof(Text))]
    public sealed class LocalizedUiLabel : MonoBehaviour
    {
        [SerializeField] private string key;

        public string Key => key;

        private void OnEnable() => GetComponent<Text>().text = UiStrings.Get(key);
    }
}
