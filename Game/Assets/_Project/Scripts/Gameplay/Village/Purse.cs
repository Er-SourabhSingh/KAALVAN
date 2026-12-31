using System;

namespace Kaalvan.Gameplay.Village
{
    public enum Ware { RifleCartridges, ShotgunCartridges, Shotgun, Bread }
    public enum Work { None, GuardField, LostGoat, CarryPost }

    /// <summary>
    /// Money and guns of free roaming (SPEC-26). All of it is fiction: the real Corbett took no pay for the tigress.
    /// Counted in annas; 16 annas are a rupee. Only finished work brings money, never a killed animal.
    /// </summary>
    public sealed class Purse
    {
        public const int Rupee = 16, FirstAnnas = 8, FirstCartridges = 2;

        public int Annas { get; private set; } = FirstAnnas;
        public bool HasShotgun { get; private set; }
        /// <summary>He has shot a person: no work and no store until he comes back another day.</summary>
        public bool Outlawed { get; private set; }

        public Purse() { }
        public Purse(int annas, bool shotgun) { Annas = Math.Max(0, annas); HasShotgun = shotgun; }

        public static int Pay(Work work) => work switch { Work.GuardField => 8, Work.LostGoat => 6, Work.CarryPost => 5, _ => 0 };
        public static int Price(Ware ware) => ware switch { Ware.Shotgun => 2 * Rupee, Ware.Bread => 1, _ => 4 };
        public static int Count(Ware ware) => ware switch { Ware.RifleCartridges => 2, Ware.ShotgunCartridges => 4, _ => 1 };
        /// <summary>What a killed animal is worth to its family.</summary>
        public static int Worth(string animal) => animal switch { "Cow" => 5 * Rupee, "Buffalo" => 6 * Rupee, "Goat" => 24, "Dog" => 12, "Hen" => 4, "Cock" => 4, _ => 0 };

        public void Finish(Work work) { if (!Outlawed) Annas += Pay(work); }

        public bool CanBuy(Ware ware) => !Outlawed && Annas >= Price(ware) && !(ware == Ware.Shotgun && HasShotgun) && !(ware == Ware.ShotgunCartridges && !HasShotgun);

        public bool Buy(Ware ware)
        {
            if (!CanBuy(ware)) return false;
            Annas -= Price(ware);
            if (ware == Ware.Shotgun) HasShotgun = true;
            return true;
        }

        /// <summary>He pays for a village animal as far as his money goes. Returns what he paid.</summary>
        public int PayFor(string animal)
        {
            int paid = Math.Min(Annas, Worth(animal));
            Annas -= paid;
            return paid;
        }

        public void ShotAPerson() => Outlawed = true;

        public static string Words(int annas)
        {
            int r = annas / Rupee, a = annas % Rupee;
            string rupees = r == 1 ? "1 rupee" : r + " rupees", small = a == 1 ? "1 anna" : a + " annas";
            return r == 0 ? small : a == 0 ? rupees : rupees + " " + small;
        }
    }
}
