using System;
using System.Collections.Generic;
using Server.Engines.Craft;
using Server.Items;

namespace Server.Engines.BulkOrders
{
	public class SmallCookingBOD : SmallBOD
	{
		public override BODType BODType{ get{ return BODType.Cooking; } }

		[Constructable]
		public SmallCookingBOD()
		{
			SmallBulkEntry[] entries;
			bool nonexceptional = false;

			if ( 0.20 > Utility.RandomDouble() )
			{
				nonexceptional = true;
				entries = SmallBulkEntry.CookingSmallsRegular;
			}
			else
			{
				entries = SmallBulkEntry.CookingSmalls;
			}

			if ( entries.Length > 0 )
			{
				SmallBulkEntry entry = entries[Utility.Random( entries.Length )];

				this.Hue = 1169;
				this.AmountMax = Utility.RandomList( 10, 15, 20 );
				this.Type = entry.Type;
				this.Number = entry.Number;
				this.Graphic = entry.Graphic;
				this.Material = BulkMaterialType.None;
				this.RequireExceptional = !nonexceptional && Utility.RandomBool();
				this.GraphicHue = entry.Hue;
			}
		}

		public SmallCookingBOD( int amountCur, int amountMax, Type type, int number, int graphic, bool reqExceptional, BulkMaterialType mat, int hue )
		{
			this.Hue = 1169;
			this.AmountMax = amountMax;
			this.AmountCur = amountCur;
			this.Type = type;
			this.Number = number;
			this.Graphic = graphic;
			this.RequireExceptional = reqExceptional;
			this.Material = mat;
			this.GraphicHue = hue;
		}

		private SmallCookingBOD( SmallBulkEntry entry, int amountMax, bool reqExceptional )
		{
			this.Hue = 1169;
			this.AmountMax = amountMax;
			this.Type = entry.Type;
			this.Number = entry.Number;
			this.Graphic = entry.Graphic;
			this.GraphicHue = entry.Hue;
			this.RequireExceptional = reqExceptional;
		}

		public static SmallCookingBOD CreateRandomFor( Mobile m )
		{
			double theirSkill = m.Skills[SkillName.Cooking].Base;
			SmallBulkEntry[] entries;
			bool nonexceptional = false;

			if ( 0.20 > Utility.RandomDouble() )
			{
				nonexceptional = true;
				entries = SmallBulkEntry.CookingSmallsRegular;
			}
			else
			{
				entries = SmallBulkEntry.CookingSmalls;
			}

			if ( entries.Length > 0 )
			{
				int amountMax = GetAmountMaxForSkill( theirSkill );
				double excChance = 0.0;

				if ( theirSkill >= 70.1 )
					excChance = ( theirSkill + 80.0 ) / 200.0;

				bool reqExceptional = !nonexceptional && excChance > Utility.RandomDouble();

				List<SmallBulkEntry> validEntries = FilterValidEntries( m, DefCooking.CraftSystem, entries, reqExceptional );

				if ( validEntries.Count > 0 )
					return new SmallCookingBOD( validEntries[Utility.Random( validEntries.Count )], amountMax, reqExceptional );
			}

			return null;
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
			List<Item> list = new List<Item>();
			RewardGroup rewardGroup = CookingRewardCalculator.Instance.LookupRewards( CookingRewardCalculator.Instance.ComputePoints( this ) );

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

		public SmallCookingBOD( Serial serial ) : base( serial )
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
