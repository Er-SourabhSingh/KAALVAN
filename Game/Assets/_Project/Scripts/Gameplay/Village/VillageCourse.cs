using System;

namespace Kaalvan.Gameplay.Village
{
    public enum VillageStep { Arrival, Fire, Doors, Listening, Harvest, Alarm, Evening, End }

    /// <summary>The steps of "Closed Doors" (SPEC-23) and the rule of the harvest. No scene objects, so it can be tested.</summary>
    public sealed class VillageCourse
    {
        public const float GuardNear = 24f, Patience = 5f, Courage = 1.5f;
        public const int AlarmAfter = 2;

        private float _away, _back;

        public VillageStep Step { get; private set; }
        public int FieldsCut { get; private set; }
        /// <summary>The field they work in now.</summary>
        public int Field => Math.Min(FieldsCut, VillagePlan.Fields - 1);
        /// <summary>The reapers dare to be out.</summary>
        public bool Working { get; private set; }
        public bool HeardHeadman { get; private set; }
        public bool HeardWoman { get; private set; }
        private bool _alarmed;

        public event Action<VillageStep> Changed;
        /// <summary>He went away and they ran.</summary>
        public event Action LeftAlone;

        private void To(VillageStep step) { Step = step; _away = _back = 0f; Changed?.Invoke(step); }

        /// <summary>Goes on from a saved place. The alarm is taken as over.</summary>
        public void Restore(VillageStep step, int fields, bool headman, bool woman)
        {
            FieldsCut = Math.Max(0, Math.Min(VillagePlan.Fields, fields));
            HeardHeadman = headman;
            HeardWoman = woman;
            _alarmed = FieldsCut >= AlarmAfter;
            Working = false;
            To(step == VillageStep.Alarm ? VillageStep.Harvest : step == VillageStep.End ? VillageStep.Evening : step);
        }

        public void InTheYard() { if (Step == VillageStep.Arrival) To(VillageStep.Fire); }
        public void Lit() { if (Step == VillageStep.Fire) To(VillageStep.Doors); }
        public void PeopleCameOut() { if (Step == VillageStep.Doors) To(VillageStep.Listening); }

        public void Heard(bool headman)
        {
            if (Step != VillageStep.Listening) return;
            if (headman) HeardHeadman = true;
            else HeardWoman = true;
            if (HeardHeadman && HeardWoman) To(VillageStep.Harvest);
        }

        /// <summary>Distance is from the player to the place where they cut.</summary>
        public void Guard(float seconds, float distance)
        {
            if (Step != VillageStep.Harvest) return;
            bool near = distance < GuardNear;
            _away = near ? 0f : _away + seconds;
            _back = near ? _back + seconds : 0f;
            if (!Working && _back > Courage) Working = true;
            else if (Working && _away > Patience) { Working = false; LeftAlone?.Invoke(); }
        }

        /// <summary>One field is down. Nothing is cut while nobody guards.</summary>
        public bool CutField()
        {
            if (Step != VillageStep.Harvest || !Working) return false;
            FieldsCut++;
            if (FieldsCut == AlarmAfter && !_alarmed) { _alarmed = true; Working = false; To(VillageStep.Alarm); }
            else if (FieldsCut == VillagePlan.Fields) { Working = false; To(VillageStep.Evening); }
            return true;
        }

        public void LookedAtTheForest() { if (Step == VillageStep.Alarm) To(VillageStep.Harvest); }
        public void Frighten() { if (Step == VillageStep.Harvest) { Working = false; _back = -8f; } }
        public void SaidGoodbye() { if (Step == VillageStep.Evening) To(VillageStep.End); }
    }
}
