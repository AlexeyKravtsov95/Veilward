using NUnit.Framework;
using Veilward.Presentation;

namespace Veilward.Tests.PlayMode
{
    // Скрипты до HYBRID.1 сохраняют обязательные выборы, покупки гибридов и исходные цены.
    public abstract class HistoricalCampaignFixture
    {
#if UNITY_EDITOR
        [SetUp]
        public void StartPreviousRelease() => BattleScenarioConfig.ReplayPreviousRelease = true;

        [TearDown]
        public void EndPreviousRelease() => BattleScenarioConfig.ReplayPreviousRelease = false;
#endif
    }
}
