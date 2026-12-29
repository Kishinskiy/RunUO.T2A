using System;
using System.Collections.Generic;

namespace Server.Engines.BulkOrders
{
	public class LargeInscriptionBOD : LargeBOD
	{
		public override BODType BODType{ get{ return BODType.Inscription; } }

		[Constructable]
		public LargeInscriptionBOD()
		{
			SmallBulkEntry[] set = PickEntries(
				LargeBulkEntry.LargeBooks,
				LargeBulkEntry.LargeCircle1,
				LargeBulkEntry.LargeCircle1and2,
				LargeBulkEntry.LargeCircle4,
				LargeBulkEntry.LargeCircle5,
				LargeBulkEntry.LargeCircle7,
				LargeBulkEntry.LargeCircle8,
				LargeBulkEntry.LargeNecromancy1,
				LargeBulkEntry.LargeNecromancy2,
				LargeBulkEntry.LargeNecromancy3 );

			this.Hue = 2598;
			this.AmountMax = Utility.RandomList( 10, 15, 20, 20 );
			this.Entries = LargeBulkEntry.ConvertEntries( this, set );
			this.RequireExceptional = false;
			this.Material = BulkMaterialType.None;
		}

		public LargeInscriptionBOD( int amountMax, bool reqExceptional, BulkMaterialType mat, LargeBulkEntry[] entries )
		{
			this.Hue = 2598;
			this.AmountMax = amountMax;
			this.Entries = entries;
			this.RequireExceptional = reqExceptional;
			this.Material = mat;
		}

		public LargeInscriptionBOD( Serial serial ) : base( serial )
		{
		}

		public override int ComputeFame()
		{
			return InscriptionRewardCalculator.Instance.ComputeFame( this );
		}

		public override int ComputeGold()
		{
			return InscriptionRewardCalculator.Instance.ComputeGold( this );
		}

		public override List<Item> ComputeRewards( bool full )
		{
			return RewardHelper.Compute( InscriptionRewardCalculator.Instance, this, full );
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
