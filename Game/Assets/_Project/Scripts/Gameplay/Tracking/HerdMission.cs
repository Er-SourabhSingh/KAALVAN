using System;

namespace Kaalvan.Gameplay.Tracking
{
    public enum MissionStep { FindPrint, FollowTrail, Observe, Succeeded, Failed }

    /// <summary>Rules of "Find the herd without scaring it". No Unity code, so it can be tested quickly.</summary>
    public sealed class HerdMission
    {
        private readonly float _observeDistance;
        private readonly float _observeSeconds;
        private float _observed;
        private bool _printRead;

        public MissionStep Step { get; private set; } = MissionStep.FindPrint;
        public bool Finished => Step == MissionStep.Succeeded || Step == MissionStep.Failed;
        public event Action<MissionStep> StepChanged;

        public HerdMission(float observeDistance, float observeSeconds)
        {
            _observeDistance = observeDistance;
            _observeSeconds = observeSeconds;
        }

        public void PrintExamined()
        {
            _printRead = true;
            if (Step == MissionStep.FindPrint) Change(MissionStep.FollowTrail);
        }

        public void HerdFled()
        {
            if (!Finished) Change(MissionStep.Failed);
        }

        public void Tick(float seconds, float distanceToNearestDeer)
        {
            if (Finished) return;
            if (distanceToNearestDeer > _observeDistance)
            {
                _observed = 0f;
                if (Step == MissionStep.Observe)
                    Change(_printRead ? MissionStep.FollowTrail : MissionStep.FindPrint);
                return;
            }
            if (Step != MissionStep.Observe) Change(MissionStep.Observe);
            _observed += seconds;
            if (_observed >= _observeSeconds) Change(MissionStep.Succeeded);
        }

        private void Change(MissionStep step)
        {
            Step = step;
            StepChanged?.Invoke(step);
        }
    }
}
