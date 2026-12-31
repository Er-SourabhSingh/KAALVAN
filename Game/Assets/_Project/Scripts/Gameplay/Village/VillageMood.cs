using UnityEngine;

namespace Kaalvan.Gameplay.Village
{
    public enum DoorState { Barred, Crack, Half, Open }
    public enum MoodCause { FireLit, HeadmanCame, Listened, FieldCut, AllClear, Alarm, LeftAlone, Shot, AnimalShot }

    /// <summary>What people dare to do.</summary>
    public readonly struct Daring
    {
        public readonly DoorState Doors;
        public readonly bool OutInGroups, WorkWhenGuarded, WaterAndFire, FreeTalk;
        public Daring(DoorState doors, bool groups, bool guarded, bool life, bool talk) { Doors = doors; OutInGroups = groups; WorkWhenGuarded = guarded; WaterAndFire = life; FreeTalk = talk; }
    }

    /// <summary>The fear of a village, 0 to 100 (SPEC-21, section 5). It changes only by what happens, never by waiting.</summary>
    public sealed class VillageMood
    {
        public float Fear { get; private set; } = 92f;

        public void Feel(MoodCause cause)
        {
            switch (cause)
            {
                case MoodCause.FireLit: Fear = Mathf.Min(Fear, 80f); break;
                case MoodCause.HeadmanCame: Fear = Mathf.Min(Fear, 66f); break;
                case MoodCause.Listened: Fear -= 3f; break;
                case MoodCause.FieldCut: Fear -= 5f; break;
                case MoodCause.AllClear: Fear -= 14f; break;
                case MoodCause.Alarm: Fear += 10f; break;
                case MoodCause.LeftAlone: Fear += 3f; break;
                case MoodCause.Shot: Fear += 12f; break;
                case MoodCause.AnimalShot: Fear += 8f; break;
            }
            // Once they trust him, one fright does not bar the doors again.
            Fear = Mathf.Clamp(Fear, 5f, 95f);
        }

        /// <summary>For the automatic check and later missions.</summary>
        public void Set(float fear) => Fear = Mathf.Clamp(fear, 0f, 100f);

        public static Daring At(float fear)
        {
            if (fear >= 85f) return new Daring(DoorState.Barred, false, false, false, false);
            if (fear >= 70f) return new Daring(DoorState.Crack, false, false, false, false);
            if (fear >= 40f) return new Daring(DoorState.Half, true, true, false, false);
            return new Daring(DoorState.Open, true, true, true, true);
        }

        public Daring Now => At(Fear);
    }
}
