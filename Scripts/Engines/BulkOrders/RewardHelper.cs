using System.Collections.Generic;

namespace Server.Engines.BulkOrders
{
	public static class RewardHelper
	{
		public static List<Item> Compute( RewardCalculator calc, SmallBOD bod, bool full )
		{
			return Compute( calc.LookupRewards( calc.ComputePoints( bod ) ), full );
		}

		public static List<Item> Compute( RewardCalculator calc, LargeBOD bod, bool full )
		{
			return Compute( calc.LookupRewards( calc.ComputePoints( bod ) ), full );
		}

		public static List<Item> Compute( RewardGroup rewardGroup, bool full )
		{
			List<Item> list = new List<Item>();

			if ( rewardGroup != null )
			{
				if ( full )
				{
					for ( int i = 0; i < rewardGroup.Items.Length; ++i )
					{
						Item item = rewardGroup.Items[i].Construct();

						if ( item != null )
							list.Add( item );
					}
				}
				else
				{
					RewardItem rewardItem = rewardGroup.AcquireItem();

					if ( rewardItem != null )
					{
						Item item = rewardItem.Construct();

						if ( item != null )
							list.Add( item );
					}
				}
			}

			return list;
		}
	}
}
