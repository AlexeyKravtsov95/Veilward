using UnityEngine;
using UnityEngine.UI;

namespace Veilward.Presentation
{
    [DisallowMultipleComponent, RequireComponent(typeof(Text))]
    public sealed class LocalizedUiLabel : MonoBehaviour
    {
        [SerializeField] private string key;
        private Text _label;

        public string Key => key;

        private void OnEnable()
        {
            _label = GetComponent<Text>();
            UiStrings.LanguageChanged += Refresh;
            Refresh();
        }

        private void OnDisable() => UiStrings.LanguageChanged -= Refresh;

        private void Refresh() => _label.text = UiStrings.Get(key);
    }
}
