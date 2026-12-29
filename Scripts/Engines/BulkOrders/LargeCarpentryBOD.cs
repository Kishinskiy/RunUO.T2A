using System;
using System.Collections.Generic;

namespace Server.Engines.BulkOrders
{
	public class LargeCarpentryBOD : LargeBOD
	{
		public override BODType BODType{ get{ return BODType.Carpentry; } }

		public static double[] m_CarpentryMaterialChances = new double[]
		{
			0.513718750, // None
			0.292968750, // Oak
			0.117187500, // Ash
			0.046875000, // Yew
			0.018750000, // Heartwood
			0.007500000, // Bloodwood
			0.003000000  // Frostwood
		};

		[Constructable]
		public LargeCarpentryBOD()
		{
			SmallBulkEntry[] set = PickEntries(
				LargeBulkEntry.LargeArmoire,
				LargeBulkEntry.LargeCabinets,
				LargeBulkEntry.LargeChests,
				LargeBulkEntry.LargeElvenWeapons,
				LargeBulkEntry.LargeInstruments,
				LargeBulkEntry.LargeWeapons,
				LargeBulkEntry.LargeWoodFurniture );

			BulkMaterialType material = GetRandomMaterial( BulkMaterialType.OakWood, m_CarpentryMaterialChances );
			bool reqExceptional = 0.825 > Utility.RandomDouble();

			this.Hue = 1512;
			this.AmountMax = Utility.RandomList( 10, 15, 20, 20 );
			this.Entries = LargeBulkEntry.ConvertEntries( this, set );
			this.RequireExceptional = reqExceptional;
			this.Material = material;
		}

		public LargeCarpentryBOD( int amountMax, bool reqExceptional, BulkMaterialType mat, LargeBulkEntry[] entries )
		{
			this.Hue = 1512;
			this.AmountMax = amountMax;
			this.Entries = entries;
			this.RequireExceptional = reqExceptional;
			this.Material = mat;
		}

		public LargeCarpentryBOD( Serial serial ) : base( serial )
		{
		}

		public override int ComputeFame()
		{
			return CarpentryRewardCalculator.Instance.ComputeFame( this );
		}

		public override int ComputeGold()
		{
			return CarpentryRewardCalculator.Instance.ComputeGold( this );
		}

		public override List<Item> ComputeRewards( bool full )
		{
			return RewardHelper.Compute( CarpentryRewardCalculator.Instance, this, full );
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
