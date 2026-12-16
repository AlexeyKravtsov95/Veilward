using System;
using Veilward.Domain;

namespace Veilward.Infrastructure
{
    // Только выпуски BALANCE.1. Параметры карты, каталоги и базовые определения врагов
    // остаются в сценарии. Числа группы задают количество, первый тик и интервал.
    internal sealed class CampaignSchedule
    {
        internal string ContentId { get; }
        internal int Bonus { get; }
        private readonly int _reward, _swarmReward;
        private readonly int? _armoredHealth, _flyerHealth;
        private readonly Group[][] _waves;

        private CampaignSchedule(string id, int bonus, int reward, int swarmReward, int? armoredHealth,
            int? flyerHealth, params Group[][] waves)
        {
            ContentId = id;
            Bonus = bonus;
            _reward = reward;
            _swarmReward = swarmReward;
            _armoredHealth = armoredHealth;
            _flyerHealth = flyerHealth;
            _waves = waves;
        }

        internal WaveDefinition[] Build(EnemyDefinition shade, EnemyDefinition armored, EnemyDefinition swarm,
            EnemyDefinition flyer, EnemyDefinition warden)
        {
            EnemyDefinition Enemy(EnemyDefinition source, int reward, int? health = null, float? speed = null)
            {
                if (source == null) throw new ArgumentException($"Missing enemy for {ContentId}.");
                return new EnemyDefinition(source.Id, health ?? source.MaxHealth, speed ?? source.Speed,
                    source.LeakDamage, reward, source.Armor);
            }

            var sequence = new WaveDefinition[_waves.Length];
            for (int w = 0; w < sequence.Length; w++)
            {
                var groups = new WaveSpawnGroup[_waves[w].Length];
                for (int i = 0; i < groups.Length; i++)
                {
                    var g = _waves[w][i];
                    var enemy = g.Kind switch
                    {
                        Kind.Shade => Enemy(shade, _reward, speed: g.Speed),
                        Kind.Armored => Enemy(armored, _reward, _armoredHealth),
                        Kind.Swarm => Enemy(swarm, _swarmReward),
                        Kind.Flyer => Enemy(flyer, _reward, _flyerHealth),
                        Kind.Warden => warden,
                        _ => throw new ArgumentException($"Unknown group for {ContentId}.")
                    };
                    groups[i] = new WaveSpawnGroup(enemy, g.Count, g.First, g.Interval);
                }
                sequence[w] = new WaveDefinition(groups);
            }
            return sequence;
        }

        private enum Kind { Shade, Armored, Swarm, Flyer, Warden }

        private readonly struct Group
        {
            public readonly Kind Kind;
            public readonly int Count, First, Interval;
            public readonly float Speed;

            public Group(Kind kind, int count, int first, int interval, float speed = 0) =>
                (Kind, Count, First, Interval, Speed) = (kind, count, first, interval, speed);
        }

        private static Group[] Wave(params Group[] groups) => groups;
        private static Group Shades(int count, int first, int interval, float speed) => new(Kind.Shade, count, first, interval, speed);
        private static Group Armor(int count, int first, int interval) => new(Kind.Armored, count, first, interval);
        private static Group Swarm(int count, int first, int interval) => new(Kind.Swarm, count, first, interval);
        private static Group Flyers(int count, int first, int interval) => new(Kind.Flyer, count, first, interval);
        private static Group Warden(int first, int interval) => new(Kind.Warden, 1, first, interval);

        internal static readonly CampaignSchedule Sanctuary = new("eight-wave-ability-boss-v9",
            bonus: 20, reward: 5, swarmReward: 0, armoredHealth: null, flyerHealth: null,
            Wave(Shades(5, 0, 30, 0.9f)),
            Wave(Shades(6, 0, 30, 0.9f)),
            Wave(Shades(7, 0, 30, 0.9f)),
            Wave(Shades(8, 0, 30, 1.2f)),
            Wave(Shades(9, 0, 24, 1.5f)),
            Wave(Shades(5, 0, 16, 1.5f), Shades(5, 114, 15, 1.5f)),
            Wave(Shades(12, 0, 13, 1.5f)),
            Wave(Shades(11, 0, 27, 1.5f), Warden(265, 30)));

        internal static readonly CampaignSchedule Bridge = new("bridge-between-islands-v8",
            bonus: 86, reward: 2, swarmReward: 0, armoredHealth: null, flyerHealth: null,
            Wave(Shades(4, 0, 65, 0.85f)),
            Wave(Shades(6, 0, 50, 0.95f)),
            Wave(Shades(8, 0, 42, 1.15f)),
            Wave(Shades(6, 0, 31, 1.18f), Armor(1, 68, 30)),
            Wave(Armor(2, 0, 124), Shades(5, 48, 29, 1.25f)),
            Wave(Armor(2, 0, 112), Shades(7, 25, 20, 1.45f)),
            Wave(Armor(3, 0, 74), Shades(12, 18, 16, 1.65f)),
            Wave(Shades(9, 0, 28, 1.5f), Armor(1, 72, 30), Warden(255, 30)));

        internal static readonly CampaignSchedule Observatory = new("observatory-v8",
            bonus: 75, reward: 3, swarmReward: 2, armoredHealth: null, flyerHealth: null,
            Wave(Shades(5, 0, 52, 1.02f)),
            Wave(Shades(7, 0, 42, 1.16f)),
            Wave(Shades(9, 0, 34, 1.3f)),
            Wave(Armor(3, 0, 96), Shades(8, 20, 24, 1.55f)),
            Wave(Armor(4, 0, 74), Swarm(18, 12, 7)),
            Wave(Shades(16, 0, 10, 2.4f), Armor(3, 12, 72)),
            Wave(Armor(3, 0, 88), Swarm(13, 56, 8)),
            Wave(Armor(3, 0, 94), Shades(10, 18, 25, 1.8f), Warden(288, 30)));

        internal static readonly CampaignSchedule Garden = new("wind-garden-v6",
            bonus: 49, reward: 4, swarmReward: 0, armoredHealth: null, flyerHealth: null,
            Wave(Shades(4, 0, 49, 0.94f)),
            Wave(Shades(6, 0, 42, 1.1f)),
            Wave(Shades(9, 0, 35, 1.4f)),
            Wave(Shades(7, 0, 26, 1.42f), Armor(1, 34, 30)),
            Wave(Armor(3, 0, 82), Shades(8, 16, 23, 1.63f)),
            Wave(Armor(3, 0, 74), Shades(6, 54, 17, 1.7f)),
            Wave(Armor(4, 0, 76), Shades(11, 16, 19, 1.82f)),
            Wave(Shades(8, 0, 15, 1.9f), Armor(4, 39, 52)),
            Wave(Armor(7, 0, 36), Shades(18, 16, 9, 2.55f)));

        internal static readonly CampaignSchedule Terraces = new("mist-terraces-v6",
            bonus: 38, reward: 5, swarmReward: 0, armoredHealth: null, flyerHealth: 68,
            Wave(Shades(5, 0, 42, 1.1f)),
            Wave(Shades(7, 0, 36, 1.35f)),
            Wave(Shades(6, 0, 39, 1.45f), Flyers(3, 45, 65)),
            Wave(Shades(5, 0, 36, 1.48f), Flyers(3, 98, 29)),
            Wave(Armor(3, 0, 95), Shades(5, 18, 37, 1.63f), Flyers(4, 48, 54)),
            Wave(Armor(2, 0, 90), Flyers(9, 65, 10), Shades(6, 18, 21, 1.74f)),
            Wave(Armor(4, 0, 82), Shades(7, 20, 31, 1.82f), Flyers(5, 40, 47)),
            Wave(Flyers(8, 0, 15), Armor(3, 26, 68), Shades(5, 41, 24, 1.87f)),
            Wave(Armor(6, 0, 46), Shades(9, 21, 15, 2.02f), Flyers(13, 68, 8)));

        internal static readonly CampaignSchedule Ruins = new("moonlit-ruins-v6",
            bonus: 45, reward: 4, swarmReward: 0, armoredHealth: null, flyerHealth: 75,
            Wave(Shades(6, 0, 46, 1.15f)),
            Wave(Shades(8, 0, 34, 1.42f)),
            Wave(Shades(10, 0, 34, 1.52f)),
            Wave(Armor(2, 0, 88), Shades(5, 31, 29, 1.5f)),
            Wave(Shades(7, 10, 32, 1.69f), Armor(3, 0, 86), Flyers(5, 58, 31)),
            Wave(Shades(7, 0, 21, 1.75f), Armor(3, 12, 62), Flyers(10, 52, 9)),
            Wave(Shades(7, 20, 33, 1.91f), Armor(5, 0, 72), Flyers(4, 50, 55)),
            Wave(Armor(6, 0, 36), Flyers(15, 45, 7)),
            Wave(Warden(0, 1), Armor(5, 22, 49), Flyers(10, 75, 12)));

        internal static readonly CampaignSchedule Pass = new("storm-pass-v6",
            bonus: 38, reward: 5, swarmReward: 0, armoredHealth: null, flyerHealth: 76,
            Wave(Shades(5, 0, 60, 1.05f)),
            Wave(Shades(7, 0, 48, 1.3f)),
            Wave(Shades(8, 0, 43, 1.3f)),
            Wave(Shades(4, 0, 36, 1.4f), Flyers(3, 69, 33)),
            Wave(Shades(5, 18, 36, 1.52f), Armor(2, 0, 82), Flyers(2, 54, 62)),
            Wave(Armor(4, 0, 58), Flyers(8, 52, 10)),
            Wave(Shades(6, 16, 30, 1.83f), Armor(5, 0, 64), Flyers(4, 50, 45)),
            Wave(Shades(6, 0, 21, 1.85f), Flyers(4, 130, 25)),
            Wave(Armor(7, 0, 33), Flyers(12, 36, 10)),
            Wave(Armor(8, 0, 32), Shades(9, 17, 16, 1.95f), Flyers(13, 62, 9)));

        internal static readonly CampaignSchedule Archive = new("sunken-archive-v6",
            bonus: 37, reward: 3, swarmReward: 2, armoredHealth: 275, flyerHealth: null,
            Wave(Shades(5, 0, 56, 1.12f)),
            Wave(Shades(7, 0, 43, 1.35f)),
            Wave(Swarm(12, 0, 7)),
            Wave(Armor(4, 0, 50), Swarm(9, 68, 6)),
            Wave(Armor(6, 0, 52)),
            Wave(Swarm(16, 0, 5)),
            Wave(Armor(6, 0, 38), Swarm(12, 52, 6)),
            Wave(Swarm(14, 0, 6), Armor(7, 30, 32)),
            Wave(Armor(8, 0, 31), Swarm(12, 93, 6)),
            Wave(Armor(11, 0, 19), Swarm(16, 72, 6)));

        internal static readonly CampaignSchedule Gate = new("crimson-gate-v6",
            bonus: 73, reward: 3, swarmReward: 2, armoredHealth: null, flyerHealth: null,
            Wave(Shades(5, 0, 62, 1.12f)),
            Wave(Shades(6, 0, 44, 1.35f), Flyers(2, 110, 64)),
            Wave(Swarm(9, 0, 11)),
            Wave(Armor(5, 0, 92)),
            Wave(Armor(3, 0, 82), Flyers(3, 63, 28)),
            Wave(Swarm(12, 0, 7), Flyers(5, 84, 16)),
            Wave(Armor(4, 0, 62), Swarm(8, 58, 8)),
            Wave(Flyers(4, 0, 31), Armor(4, 26, 56)),
            Wave(Swarm(12, 0, 7), Flyers(6, 95, 16)),
            Wave(Armor(5, 0, 32), Swarm(18, 190, 6), Flyers(6, 215, 11)));

        internal static readonly CampaignSchedule Seal = new("last-seal-v6",
            bonus: 76, reward: 4, swarmReward: 2, armoredHealth: null, flyerHealth: 61,
            Wave(Shades(5, 0, 56, 1.12f)),
            Wave(Shades(6, 0, 44, 1.35f), Flyers(2, 130, 38)),
            Wave(Swarm(9, 0, 7)),
            Wave(Armor(5, 0, 92)),
            Wave(Armor(4, 0, 78), Flyers(4, 40, 39)),
            Wave(Swarm(12, 0, 8), Armor(5, 28, 72)),
            Wave(Swarm(11, 0, 8), Flyers(6, 82, 16)),
            Wave(Armor(7, 0, 41), Swarm(12, 63, 6)),
            Wave(Armor(6, 0, 36), Swarm(15, 54, 6), Flyers(10, 90, 9)),
            Wave(Armor(7, 0, 36), Swarm(15, 34, 6), Warden(185, 30), Flyers(11, 203, 9)));
    }
}
