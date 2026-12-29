using System;
using Server;

namespace Server.Mobiles
{
    public partial class BaseCreature
    {
        internal bool SoloBalanceScaled { get; set; }
        internal bool? SoloBalanceIsBoss { get; set; }
        internal int SoloBalanceBaseHitsMax { get; set; }
        internal int SoloBalanceBaseManaMax { get; set; }

        internal virtual int SoloBalanceOriginalHitsMax
        {
            get { return HitsMaxSeed > 0 ? HitsMaxSeed : HitsMax; }
        }

        internal virtual int SoloBalanceOriginalManaMax
        {
            get { return ManaMaxSeed > 0 ? ManaMaxSeed : ManaMax; }
        }

        internal virtual void ApplySoloBalanceScaledStats(int hitsMax, int manaMax)
        {
            if (hitsMax > 0)
            {
                HitsMaxSeed = hitsMax;
                Hits = HitsMax;
            }

            if (manaMax > 0)
            {
                ManaMaxSeed = manaMax;
                Mana = ManaMax;
            }
        }
    }
}
