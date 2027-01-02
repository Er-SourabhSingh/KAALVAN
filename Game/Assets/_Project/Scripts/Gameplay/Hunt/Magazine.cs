namespace Kaalvan.Gameplay.Hunt
{
    /// <summary>Counts every cartridge: what is in the gun and what is in the pocket. Nothing is ever refilled by itself.</summary>
    public sealed class Magazine
    {
        public const int Barrels = 2;

        /// <summary>How many the gun holds: two barrels, or one in the Martini-Henry.</summary>
        public int Holds { get; }
        public int Loaded { get; private set; }
        public int Pocket { get; private set; }
        public int Total => Loaded + Pocket;
        public bool CanLoad => Loaded < Holds && Pocket > 0;

        /// <summary>New cartridges go into the pocket.</summary>
        public void Add(int cartridges) => Pocket += cartridges;

        public Magazine(int cartridges, int holds = Barrels)
        {
            Holds = holds;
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
