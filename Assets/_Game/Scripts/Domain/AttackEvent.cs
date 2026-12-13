namespace Veilward.Domain
{
    public readonly struct SpreadHit
    {
        internal SpreadHit(EnemyId id, PathPosition position) { Id = id; Position = position; }
        public EnemyId Id { get; }
        public PathPosition Position { get; }
        public bool Present => Id.Value > 0;
    }

    public readonly struct AttackEvent
    {
        public AttackEvent(
            TowerId attackerTowerId,
            EnemyId targetEnemyId,
            PathPosition targetPosition,
            long tick,
            int damage,
            bool wasLethal, SpreadHit first = default, SpreadHit second = default)
        {
            AttackerTowerId = attackerTowerId;
            TargetEnemyId = targetEnemyId;
            TargetPosition = targetPosition;
            Tick = tick;
            Damage = damage;
            WasLethal = wasLethal;
            FirstSpread = first;
            SecondSpread = second;
        }

        public TowerId AttackerTowerId { get; }
        public EnemyId TargetEnemyId { get; }
        public PathPosition TargetPosition { get; }
        public long Tick { get; }
        public int Damage { get; }
        public SpreadHit FirstSpread { get; }
        public SpreadHit SecondSpread { get; }
        public bool WasLethal { get; }
    }
}
