using System;

namespace Kaalvan.Gameplay.Hunt
{
    public enum HuntStep { TooEarly, Cover, TurnedBack, SheStops, SheTurns, EmptyRifle, TheRock, Silence, Charge }

    /// <summary>What the course needs to know about the scene in one moment.</summary>
    public struct HuntFacts
    {
        public bool AtCover, Crouching, TigressArrived, NearRock, HasShotgun;
        public float PlayerSpeed;
        public int Cartridges;
    }

    /// <summary>The order of the last hunt (SPEC-22 section 3). Rules only; the scene is moved by LastHunt.</summary>
    public sealed class HuntCourse
    {
        public const float WaitInCover = 4f, StandsFor = 8f, ComesFor = 24f, Crouches = 9f, Decides = 7f, Grace = 1f, StillBelow = 0.35f;

        private float _still, _arrivedFor;
        private bool _hitNow;

        public HuntStep Step { get; private set; } = HuntStep.TooEarly;
        public float Since { get; private set; }
        public event Action<HuntStep> Changed;

        /// <summary>The player starts again in the grass, never from the very beginning.</summary>
        public void Retry() => Go(HuntStep.Cover);

        public void Tick(float dt, HuntFacts f)
        {
            Since += dt;
            _arrivedFor = f.TigressArrived ? _arrivedFor + dt : 0f;
            switch (Step)
            {
                case HuntStep.TooEarly:
                    if (f.AtCover) Go(HuntStep.Cover);
                    break;
                case HuntStep.Cover:
                    _still = f.AtCover && f.Crouching && f.PlayerSpeed < StillBelow ? _still + dt : 0f;
                    if (_still >= WaitInCover) Go(HuntStep.TurnedBack);
                    break;
                case HuntStep.TurnedBack:
                    if (f.TigressArrived) Go(HuntStep.SheStops);
                    break;
                case HuntStep.SheStops:
                    if (_hitNow || _arrivedFor > StandsFor) Go(HuntStep.SheTurns);
                    break;
                case HuntStep.SheTurns:
                    if (f.Cartridges == 0 && _hitNow || _arrivedFor > Crouches || Since > ComesFor) Go(HuntStep.Charge);
                    break;
                case HuntStep.EmptyRifle:
                    if (Since > Grace && f.PlayerSpeed > StillBelow) Go(HuntStep.Charge);
                    else if (Since > Decides) Go(HuntStep.TheRock);
                    break;
            }
            _hitNow = false;
        }

        /// <summary>Tells the course about a shot. The second shot of the story always lands too far back.</summary>
        public Hit Shot(Hit hit, bool closeToRock)
        {
            switch (Step)
            {
                case HuntStep.SheStops:
                    if (hit == Hit.Deadly) hit = Hit.Wound;
                    _hitNow = true; // the noise alone makes her turn
                    break;
                case HuntStep.SheTurns:
                    if (hit == Hit.Deadly) Go(HuntStep.EmptyRifle);
                    else _hitNow = true;
                    break;
                case HuntStep.TurnedBack:
                    if (hit == Hit.Deadly) hit = Hit.Wound;
                    break;
                case HuntStep.TheRock:
                    if (hit != Hit.Miss && closeToRock) Go(HuntStep.Silence);
                    break;
            }
            return hit;
        }

        private void Go(HuntStep step)
        {
            Step = step;
            Since = _still = _arrivedFor = 0f;
            _hitNow = false;
            Changed?.Invoke(step);
        }
    }
}
