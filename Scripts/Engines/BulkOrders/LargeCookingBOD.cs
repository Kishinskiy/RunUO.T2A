using System;
using System.Collections.Generic;

namespace Server.Engines.BulkOrders
{
	public class LargeCookingBOD : LargeBOD
	{
		public override BODType BODType{ get{ return BODType.Cooking; } }

		[Constructable]
		public LargeCookingBOD()
		{
			SmallBulkEntry[] set = PickEntries(
				LargeBulkEntry.LargeBarbeque,
				LargeBulkEntry.LargeDough,
				LargeBulkEntry.LargeFruits,
				LargeBulkEntry.LargeMiso,
				LargeBulkEntry.LargeSushi,
				LargeBulkEntry.LargeSweets,
				LargeBulkEntry.LargeUnbakedPies );

			bool nonexceptional = ( set == LargeBulkEntry.LargeBarbeque || set == LargeBulkEntry.LargeFruits );

			this.Hue = 1169;
			this.AmountMax = Utility.RandomList( 10, 15, 20, 20 );
			this.Entries = LargeBulkEntry.ConvertEntries( this, set );
			this.RequireExceptional = !nonexceptional && 0.825 > Utility.RandomDouble();
			this.Material = BulkMaterialType.None;
		}

		public LargeCookingBOD( int amountMax, bool reqExceptional, BulkMaterialType mat, LargeBulkEntry[] entries )
		{
			this.Hue = 1169;
			this.AmountMax = amountMax;
			this.Entries = entries;
			this.RequireExceptional = reqExceptional;
			this.Material = mat;
		}

		public LargeCookingBOD( Serial serial ) : base( serial )
		{
		}

		public override int ComputeFame()
		{
			return CookingRewardCalculator.Instance.ComputeFame( this );
		}

		public override int ComputeGold()
		{
			return CookingRewardCalculator.Instance.ComputeGold( this );
		}

		public override List<Item> ComputeRewards( bool full )
		{
			return RewardHelper.Compute( CookingRewardCalculator.Instance, this, full );
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );
			writer.Write( (int) 0 );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );
			int version = reader.ReadInt();
		}
	}
}
