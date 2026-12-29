using System;
using System.Collections.Generic;
using Server.Engines.Craft;
using Server.Items;

namespace Server.Engines.BulkOrders
{
	public class SmallInscriptionBOD : SmallBOD
	{
		public override BODType BODType{ get{ return BODType.Inscription; } }

		[Constructable]
		public SmallInscriptionBOD()
		{
			SmallBulkEntry[] entries = SmallBulkEntry.InscriptionSmalls;

			if ( entries.Length > 0 )
			{
				SmallBulkEntry entry = entries[Utility.Random( entries.Length )];

				this.Hue = 2598;
				this.AmountMax = Utility.RandomList( 10, 15, 20 );
				this.Type = entry.Type;
				this.Number = entry.Number;
				this.Graphic = entry.Graphic;
				this.GraphicHue = entry.Hue;
				this.Material = BulkMaterialType.None;
			}
		}

		public SmallInscriptionBOD( int amountCur, int amountMax, Type type, int number, int graphic, bool reqExceptional, BulkMaterialType mat, int hue )
		{
			this.Hue = 2598;
			this.AmountMax = amountMax;
			this.AmountCur = amountCur;
			this.Type = type;
			this.Number = number;
			this.Graphic = graphic;
			this.RequireExceptional = reqExceptional;
			this.Material = mat;
			this.GraphicHue = hue;
		}

		private SmallInscriptionBOD( SmallBulkEntry entry, int amountMax )
		{
			this.Hue = 2598;
			this.AmountMax = amountMax;
			this.Type = entry.Type;
			this.Number = entry.Number;
			this.Graphic = entry.Graphic;
			this.GraphicHue = entry.Hue;
		}

		public static SmallInscriptionBOD CreateRandomFor( Mobile m )
		{
			SmallBulkEntry[] entries = SmallBulkEntry.InscriptionSmalls;

			if ( entries.Length > 0 )
			{
				double theirSkill = m.Skills[SkillName.Inscribe].Base;
				int amountMax = GetAmountMaxForSkill( theirSkill );

				List<SmallBulkEntry> validEntries = FilterValidEntries( m, DefInscription.CraftSystem, entries, false );

				if ( validEntries.Count > 0 )
					return new SmallInscriptionBOD( validEntries[Utility.Random( validEntries.Count )], amountMax );
			}

			return null;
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
			List<Item> list = new List<Item>();
			RewardGroup rewardGroup = InscriptionRewardCalculator.Instance.LookupRewards( InscriptionRewardCalculator.Instance.ComputePoints( this ) );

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

		public SmallInscriptionBOD( Serial serial ) : base( serial )
		{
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
