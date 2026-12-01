namespace WildSummit.Core
{
    /// <summary>
    /// Earned stars for one level run (D-67): ★ finished, ★ no setbacks (no fails, no damaging falls, no hazard hits),
    /// ★ hidden discovery found. Every catalog level has one optional discovery, so three stars are always possible.
    /// </summary>
    public struct LevelStars
    {
        public bool Finished, NoSetbacks, Discovery;

        public int Count => (Finished ? 1 : 0) + (NoSetbacks ? 1 : 0) + (Discovery ? 1 : 0);

        public bool this[int i] => i == 0 ? Finished : i == 1 ? NoSetbacks : Discovery;

        public static LevelStars Evaluate(bool finished, int falls, int hits, bool discovery) => new LevelStars
        {
            Finished = finished,
            NoSetbacks = finished && falls <= 0 && hits <= 0,
            Discovery = finished && discovery,
        };
    }
}
