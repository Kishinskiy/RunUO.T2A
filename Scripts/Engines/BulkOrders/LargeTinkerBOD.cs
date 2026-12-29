using System;
using System.Collections.Generic;
using Server.Items;

namespace Server.Engines.BulkOrders
{
	public class LargeTinkerBOD : LargeBOD
	{
		public override BODType BODType{ get{ return BODType.Tinkering; } }

		private GemType m_GemType;

		[CommandProperty( AccessLevel.GameMaster )]
		public GemType GemType
		{
			get{ return m_GemType; }
			set
			{
				if ( Entries != null && Entries.Length > 0 && Entries[0].Details != null && Entries[0].Details.Type != null && Entries[0].Details.Type.IsSubclassOf( typeof( BaseJewel ) ) )
				{
					m_GemType = value;
					AssignGemNumbers();
					InvalidateProperties();
				}
			}
		}

		public static double[] m_TinkerMaterialChances = new double[]
		{
			0.501953125, // None
			0.250000000, // Dull Copper
			0.125000000, // Shadow Iron
			0.062500000, // Copper
			0.031250000, // Bronze
			0.015625000, // Gold
			0.007812500, // Agapite
			0.003906250, // Verite
			0.001953125  // Valorite
		};

		[Constructable]
		public LargeTinkerBOD()
		{
			SmallBulkEntry[] set = PickEntries(
				LargeBulkEntry.LargeDining,
				LargeBulkEntry.LargeJewelry,
				LargeBulkEntry.LargeKeyGlobe,
				LargeBulkEntry.LargeTools );

			bool jewelry = ( set == LargeBulkEntry.LargeJewelry );
			bool useMaterials = ( set != LargeBulkEntry.LargeJewelry && set != LargeBulkEntry.LargeTools );

			for ( int i = 0; useMaterials && i < set.Length; ++i )
			{
				if ( SmallTinkerBOD.CannotAssignMaterial( set[i].Type ) )
					useMaterials = false;
			}

			BulkMaterialType material = useMaterials ? GetRandomMaterial( BulkMaterialType.DullCopper, m_TinkerMaterialChances ) : BulkMaterialType.None;
			bool reqExceptional = 0.825 > Utility.RandomDouble();

			this.Hue = 1109;
			this.AmountMax = Utility.RandomList( 10, 15, 20, 20 );
			this.Entries = LargeBulkEntry.ConvertEntries( this, set );
			this.RequireExceptional = reqExceptional;
			this.Material = material;

			if ( jewelry )
				AssignGemType();
		}

		public LargeTinkerBOD( int amountMax, bool reqExceptional, BulkMaterialType mat, LargeBulkEntry[] entries, GemType gemType )
		{
			this.Hue = 1109;
			this.AmountMax = amountMax;
			this.Entries = entries;
			this.RequireExceptional = reqExceptional;
			this.Material = mat;
			m_GemType = gemType;
		}

		public LargeTinkerBOD( Serial serial ) : base( serial )
		{
		}

		public override bool CheckType( SmallBOD small, Type type )
		{
			if ( m_GemType != GemType.None && ( !( small is SmallTinkerBOD ) || ( (SmallTinkerBOD)small ).GemType != m_GemType ) )
				return false;

			return base.CheckType( small, type );
		}

		public void AssignGemType()
		{
			m_GemType = (GemType)Utility.RandomMinMax( 1, 9 );
			AssignGemNumbers();
		}

		public void AssignGemNumbers()
		{
			if ( Entries == null )
				return;

			for ( int i = 0; i < Entries.Length; ++i )
			{
				Type jewelType = Entries[i].Details.Type;
				int offset = (int)m_GemType - 1;
				int loc;

				if ( jewelType == typeof( GoldRing ) || jewelType == typeof( SilverRing ) )
					loc = 1044176;
				else if ( jewelType == typeof( GoldBracelet ) || jewelType == typeof( SilverBracelet ) )
					loc = 1044221;
				else
					loc = 1044203;

				Entries[i].Details.Number = loc + offset;
			}
		}

		public override int ComputeFame()
		{
			return TinkeringRewardCalculator.Instance.ComputeFame( this );
		}

		public override int ComputeGold()
		{
			return TinkeringRewardCalculator.Instance.ComputeGold( this );
		}

		public override List<Item> ComputeRewards( bool full )
		{
			return RewardHelper.Compute( TinkeringRewardCalculator.Instance, this, full );
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );
			writer.Write( (int) 0 );
			writer.Write( (int) m_GemType );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );
			int version = reader.ReadInt();
			m_GemType = (GemType)reader.ReadInt();
		}
	}
}
