namespace Strew
{
    /// <summary>A small seeded random sequence (xorshift), the same on every platform and runtime.</summary>
    public struct StrewRandom
    {
        uint state;

        public StrewRandom(int seed)
        {
            // Mix the seed so nearby seeds don't start alike; never zero.
            uint s = unchecked((uint)seed * 0x9E3779B9u + 0x7F4A7C15u);
            s ^= s >> 16;
            s = unchecked(s * 0x85EBCA6Bu);
            s ^= s >> 13;
            state = s == 0 ? 0x6D2B79F5u : s;
        }

        public uint NextUInt()
        {
            uint x = state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            state = x;
            return x;
        }

        /// <summary>0 (inclusive) to 1 (exclusive).</summary>
        public float Value() => (NextUInt() >> 8) * (1f / 16777216f);

        /// <summary>min (inclusive) to max (exclusive). min when the range is empty.</summary>
        public int Range(int min, int max) => max <= min ? min : min + (int)(NextUInt() % (uint)(max - min));
    }
}
