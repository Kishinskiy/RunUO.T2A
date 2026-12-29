using System;
using System.Collections.Generic;

namespace Server.Engines.BulkOrders
{
	public class LargeAlchemyBOD : LargeBOD
	{
		public override BODType BODType{ get{ return BODType.Alchemy; } }

		[Constructable]
		public LargeAlchemyBOD()
		{
			SmallBulkEntry[] set = PickEntries( LargeBulkEntry.LargeExplosive, LargeBulkEntry.LargeGreater, LargeBulkEntry.LargeLesser, LargeBulkEntry.LargeRegular, LargeBulkEntry.LargeToxic );

			this.Hue = 2505;
			this.AmountMax = Utility.RandomList( 10, 15, 20, 20 );
			this.Entries = LargeBulkEntry.ConvertEntries( this, set );
			this.RequireExceptional = false;
			this.Material = BulkMaterialType.None;
		}

		public LargeAlchemyBOD( int amountMax, bool reqExceptional, BulkMaterialType mat, LargeBulkEntry[] entries )
		{
			this.Hue = 2505;
			this.AmountMax = amountMax;
			this.Entries = entries;
			this.RequireExceptional = reqExceptional;
			this.Material = mat;
		}

		public LargeAlchemyBOD( Serial serial ) : base( serial )
		{
		}

		public override int ComputeFame()
		{
			return AlchemyRewardCalculator.Instance.ComputeFame( this );
		}

		public override int ComputeGold()
		{
			return AlchemyRewardCalculator.Instance.ComputeGold( this );
		}

		public override List<Item> ComputeRewards( bool full )
		{
			return RewardHelper.Compute( AlchemyRewardCalculator.Instance, this, full );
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
