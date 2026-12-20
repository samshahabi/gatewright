using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Gatewright.Core
{
    /// <summary>MT19937 seeded exactly like CPython random.Random(int) so wave variance matches the Python model.</summary>
    public sealed class MersenneTwister
    {
        private readonly uint[] mt = new uint[624]; private int idx;
        public MersenneTwister(ulong seed)
        {
            InitGenrand(19650218u);
            var key = new System.Collections.Generic.List<uint>();
            if (seed == 0) key.Add(0);
            while (seed != 0) { key.Add((uint)(seed & 0xFFFFFFFF)); seed >>= 32; }
            int i = 1, j = 0, k = Math.Max(624, key.Count);
            for (; k > 0; k--)
            {
                mt[i] = (mt[i] ^ ((mt[i - 1] ^ (mt[i - 1] >> 30)) * 1664525u)) + key[j] + (uint)j;
                i++; j++; if (i >= 624) { mt[0] = mt[623]; i = 1; } if (j >= key.Count) j = 0;
            }
            for (k = 623; k > 0; k--)
            {
                mt[i] = (mt[i] ^ ((mt[i - 1] ^ (mt[i - 1] >> 30)) * 1566083941u)) - (uint)i;
                i++; if (i >= 624) { mt[0] = mt[623]; i = 1; }
            }
            mt[0] = 0x80000000u; idx = 624;
        }
        private void InitGenrand(uint s)
        {
            mt[0] = s;
            for (int i = 1; i < 624; i++) mt[i] = 1812433253u * (mt[i - 1] ^ (mt[i - 1] >> 30)) + (uint)i;
            idx = 624;
        }
        public uint NextUInt()
        {
            if (idx >= 624)
            {
                for (int k = 0; k < 624; k++)
                {
                    uint y = (mt[k] & 0x80000000u) | (mt[(k + 1) % 624] & 0x7fffffffu);
                    mt[k] = mt[(k + 397) % 624] ^ (y >> 1) ^ ((y & 1) != 0 ? 0x9908b0dfu : 0);
                }
                idx = 0;
            }
            uint r = mt[idx++];
            r ^= r >> 11; r ^= (r << 7) & 0x9d2c5680u; r ^= (r << 15) & 0xefc60000u; r ^= r >> 18; return r;
        }
        /// <summary>Python random.choice index: _randbelow via getrandbits with rejection.</summary>
        public int RandBelow(int n)
        {
            int bits = 0; for (uint v = (uint)n; v != 0; v >>= 1) bits++; // Bitlaenge von n, ohne BitOperations (in Unity nicht oeffentlich)
            uint r; do { r = NextUInt() >> (32 - bits); } while (r >= n); return (int)r;
        }
    }
}
