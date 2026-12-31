using UnityEngine;

namespace Kaalvan.Gameplay.Player
{
    /// <summary>Hunger, thirst and what he carries to eat (SPEC-27). Only for free roaming; the story follows the book.</summary>
    public sealed class Needs
    {
        public const float FoodLasts = 1500f, WaterLasts = 900f, RunningCosts = 1.8f, Low = 20f;
        public const int PiecesOfOne = 4, Gift = 2;
        private const float Roasted = 35f, BreadFood = 25f, VillageMeal = 60f;

        public float Food { get; private set; } = 70f;
        public float Water { get; private set; } = 70f;
        public int Raw { get; private set; }
        public int Cooked { get; private set; }
        public int Bread { get; private set; }

        public Needs() { }
        public Needs(float food, float water, int raw, int cooked, int bread) { Food = Mathf.Clamp(food, 0f, 100f); Water = Mathf.Clamp(water, 0f, 100f); Raw = Mathf.Max(0, raw); Cooked = Mathf.Max(0, cooked); Bread = Mathf.Max(0, bread); }

        /// <summary>0 when he is well, 1 when he is about to fall. It makes his hands unsteady.</summary>
        public float Weak => 1f - Mathf.Clamp01(Mathf.Min(Food, Water) / Low);
        public bool CanRun => Weak < 0.6f;
        public bool Fainted => Food <= 0f || Water <= 0f;

        public void Live(float seconds, bool running)
        {
            float cost = seconds * (running ? RunningCosts : 1f) * 100f;
            Food = Mathf.Max(0f, Food - cost / FoodLasts);
            Water = Mathf.Max(0f, Water - cost / WaterLasts);
        }

        public void TakeMeat() => Raw += PiecesOfOne;
        public void Roast() { Cooked += Raw; Raw = 0; }
        public void AddBread() => Bread++;
        public void Drink() => Water = 100f;

        public bool EatMeat()
        {
            if (Cooked == 0) return false;
            Cooked--;
            Eat(Roasted, 4f);
            return true;
        }

        public bool EatBread()
        {
            if (Bread == 0) return false;
            Bread--;
            Eat(BreadFood, 2f);
            return true;
        }

        private void Eat(float food, float water) { Food = Mathf.Min(100f, Food + food); Water = Mathf.Max(1f, Water - water); }

        /// <summary>The village feeds him.</summary>
        public void Meal() { Food = Mathf.Max(Food, VillageMeal); Water = Mathf.Max(Water, VillageMeal); }

        public bool CanGive => Raw + Cooked >= Gift;
        /// <summary>He gives two pieces to the village, raw ones first. They thank him with a meal, not with money.</summary>
        public bool Give()
        {
            if (!CanGive) return false;
            int raw = Mathf.Min(Raw, Gift);
            Raw -= raw;
            Cooked -= Gift - raw;
            Meal();
            return true;
        }
    }
}
