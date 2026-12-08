using System;
using UnityEngine;

namespace Veilward.Tests.Shared
{
    // Снимки английского UI в старых тестах не зависят от настроек игры на машине.
    public sealed class EnglishUiPreference : IDisposable
    {
        private readonly string _key;
        private readonly Action _reload;
        private readonly string _previousValue;

        public EnglishUiPreference(string key, Action reload)
        {
            _key = key;
            _reload = reload;
            _previousValue = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
            PlayerPrefs.DeleteKey(key);
            _reload();
        }

        public void Dispose()
        {
            if (_previousValue == null) PlayerPrefs.DeleteKey(_key);
            else PlayerPrefs.SetString(_key, _previousValue);
            PlayerPrefs.Save();
            _reload();
        }
    }
}
