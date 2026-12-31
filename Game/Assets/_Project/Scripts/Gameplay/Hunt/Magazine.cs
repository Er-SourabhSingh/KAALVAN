namespace Kaalvan.Gameplay.Hunt
{
    /// <summary>Counts every cartridge: two barrels and a pocket. Nothing is ever refilled by itself.</summary>
    public sealed class Magazine
    {
        public const int Barrels = 2;

        public int Loaded { get; private set; }
        public int Pocket { get; private set; }
        public int Total => Loaded + Pocket;
        public bool CanLoad => Loaded < Barrels && Pocket > 0;

        /// <summary>New cartridges go into the pocket.</summary>
        public void Add(int cartridges) => Pocket += cartridges;

        public Magazine(int cartridges)
        {
            Pocket = cartridges;
            Load();
        }

        public bool Fire()
        {
            if (Loaded == 0) return false;
            Loaded--;
            return true;
        }

        public void Load()
        {
            while (CanLoad)
            {
                Pocket--;
                Loaded++;
            }
        }
    }
}
