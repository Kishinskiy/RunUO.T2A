using System;
using System.Collections.Generic;
using Server.Engines.Craft;

namespace Server.Engines.BulkOrders
{
	public class SmallAlchemyBOD : SmallBOD
	{
		public override BODType BODType{ get{ return BODType.Alchemy; } }

		[Constructable]
		public SmallAlchemyBOD()
		{
			SmallBulkEntry[] entries = SmallBulkEntry.AlchemySmalls;

			if ( entries.Length > 0 )
			{
				SmallBulkEntry entry = entries[Utility.Random( entries.Length )];

				this.Hue = 2505;
				this.AmountMax = Utility.RandomList( 10, 15, 20 );
				this.Type = entry.Type;
				this.Number = entry.Number;
				this.Graphic = entry.Graphic;
				this.GraphicHue = entry.Hue;
				this.Material = BulkMaterialType.None;
			}
		}

		public SmallAlchemyBOD( int amountCur, int amountMax, Type type, int number, int graphic, bool reqExceptional, BulkMaterialType mat, int hue )
		{
			this.Hue = 2505;
			this.AmountMax = amountMax;
			this.AmountCur = amountCur;
			this.Type = type;
			this.Number = number;
			this.Graphic = graphic;
			this.RequireExceptional = reqExceptional;
			this.Material = mat;
			this.GraphicHue = hue;
		}

		private SmallAlchemyBOD( SmallBulkEntry entry, int amountMax )
		{
			this.Hue = 2505;
			this.AmountMax = amountMax;
			this.Type = entry.Type;
			this.Number = entry.Number;
			this.Graphic = entry.Graphic;
			this.GraphicHue = entry.Hue;
		}

		public static SmallAlchemyBOD CreateRandomFor( Mobile m )
		{
			SmallBulkEntry[] entries = SmallBulkEntry.AlchemySmalls;

			if ( entries.Length > 0 )
			{
				double theirSkill = m.Skills[SkillName.Alchemy].Base;
				int amountMax = GetAmountMaxForSkill( theirSkill );

				CraftSystem system = DefAlchemy.CraftSystem;
				List<SmallBulkEntry> validEntries = FilterValidEntries( m, system, entries, false );

				if ( validEntries.Count > 0 )
					return new SmallAlchemyBOD( validEntries[Utility.Random( validEntries.Count )], amountMax );
			}

			return null;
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
			return ComputeRewardList( AlchemyRewardCalculator.Instance, full );
		}

		private List<Item> ComputeRewardList( RewardCalculator calc, bool full )
		{
			List<Item> list = new List<Item>();
			RewardGroup rewardGroup = calc.LookupRewards( calc.ComputePoints( this ) );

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

		public SmallAlchemyBOD( Serial serial ) : base( serial )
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
