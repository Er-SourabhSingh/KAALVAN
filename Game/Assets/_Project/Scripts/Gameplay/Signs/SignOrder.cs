using System.Collections.Generic;

namespace Kaalvan.Gameplay.Signs
{
    /// <summary>The player puts what he has found in the order in which it happened (R-30.06). A wrong choice costs nothing.</summary>
    public sealed class SignOrder
    {
        private readonly string[] _right;

        public SignOrder(string[] right) => _right = right;

        /// <summary>How many are in their place.</summary>
        public int Found { get; private set; }
        public bool Done => Found >= _right.Length;

        /// <summary>What can still be chosen, mixed, but always in the same way.</summary>
        public List<int> Left()
        {
            var left = new List<int>();
            for (int k = 0; k < 7; k++)
                for (int i = Found; i < _right.Length; i++)
                    if ((i * 5 + 2) % 7 == k) left.Add(i);
            return left;
        }

        public bool Choose(int which)
        {
            if (Done || which != Found) return false;
            Found++;
            return true;
        }
    }
}
