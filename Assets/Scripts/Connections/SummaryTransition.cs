namespace Uptime.Connections
{
    // The unsuitable condition enters immediately; recovery needs sustained room.
    public sealed class SummaryTransition
    {
        public bool Active { get; private set; }
        public float RecoveryStartedAt { get; private set; } = -1f;

        public bool Update(bool individualSuitable, float now, float recoverySeconds)
        {
            if (!individualSuitable)
            {
                Active = true;
                RecoveryStartedAt = -1f;
            }
            else if (Active)
            {
                if (RecoveryStartedAt < 0f) RecoveryStartedAt = now;
                if (now - RecoveryStartedAt >= recoverySeconds)
                {
                    Active = false;
                    RecoveryStartedAt = -1f;
                }
            }
            return Active;
        }
    }
}
