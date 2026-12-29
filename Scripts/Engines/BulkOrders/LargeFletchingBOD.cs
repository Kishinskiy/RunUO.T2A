using System;
using System.Collections.Generic;

namespace Server.Engines.BulkOrders
{
	public class LargeFletchingBOD : LargeBOD
	{
		public override BODType BODType{ get{ return BODType.Fletching; } }

		public static double[] m_FletchingMaterialChances = new double[]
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
		public LargeFletchingBOD()
		{
			SmallBulkEntry[] set = PickEntries(
				LargeBulkEntry.LargeHumanBows1,
				LargeBulkEntry.LargeHumanBows2,
				LargeBulkEntry.LargeAmmunition,
				LargeBulkEntry.LargeElvenBows1,
				LargeBulkEntry.LargeElvenBows2 );

			bool useMaterials = ( set != LargeBulkEntry.LargeAmmunition && set.Length > 0 );
			BulkMaterialType material = useMaterials ? GetRandomMaterial( BulkMaterialType.OakWood, m_FletchingMaterialChances ) : BulkMaterialType.None;
			bool reqExceptional = useMaterials && 0.825 > Utility.RandomDouble();

			this.Hue = 1425;
			this.AmountMax = Utility.RandomList( 10, 15, 20, 20 );
			this.Entries = LargeBulkEntry.ConvertEntries( this, set );
			this.RequireExceptional = reqExceptional;
			this.Material = material;
		}

		public LargeFletchingBOD( int amountMax, bool reqExceptional, BulkMaterialType mat, LargeBulkEntry[] entries )
		{
			this.Hue = 1425;
			this.AmountMax = amountMax;
			this.Entries = entries;
			this.RequireExceptional = reqExceptional;
			this.Material = mat;
		}

		public LargeFletchingBOD( Serial serial ) : base( serial )
		{
		}

		public override int ComputeFame()
		{
			return FletchingRewardCalculator.Instance.ComputeFame( this );
		}

		public override int ComputeGold()
		{
			return FletchingRewardCalculator.Instance.ComputeGold( this );
		}

		public override List<Item> ComputeRewards( bool full )
		{
			return RewardHelper.Compute( FletchingRewardCalculator.Instance, this, full );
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
