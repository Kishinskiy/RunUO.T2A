using System;
using System.Collections.Generic;
using Server.Engines.Craft;
using Server.Items;

namespace Server.Engines.BulkOrders
{
	public class SmallTinkerBOD : SmallBOD
	{
		public override BODType BODType{ get{ return BODType.Tinkering; } }

		private GemType m_GemType;

		[CommandProperty( AccessLevel.GameMaster )]
		public GemType GemType
		{
			get{ return m_GemType; }
			set
			{
				if ( this.Type != null && this.Type.IsSubclassOf( typeof( BaseJewel ) ) )
				{
					m_GemType = value;
					AssignGemNumber( this.Type );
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

		private static Type[] _NonMaterials =
		{
			typeof( BaseTool ), typeof( BaseJewel )
		};

		private static Type[][] _TinkerTypeTable =
		{
			new Type[] { typeof( Spoon ), typeof( SpoonRight ), typeof( SpoonLeft ) },
			new Type[] { typeof( Fork ), typeof( ForkRight ), typeof( ForkLeft ) },
			new Type[] { typeof( Knife ), typeof( KnifeRight ), typeof( KnifeLeft ) },
			new Type[] { typeof( Clock ), typeof( ClockRight ), typeof( ClockLeft ) },
			new Type[] { typeof( GoldRing ), typeof( SilverRing ) },
			new Type[] { typeof( GoldBracelet ), typeof( SilverBracelet ) },
			new Type[] { typeof( GoldEarrings ), typeof( SilverEarrings ) },
			new Type[] { typeof( SmithHammer ) }
		};

		[Constructable]
		public SmallTinkerBOD()
		{
			SmallBulkEntry[] entries;
			bool useMaterials;

			if ( useMaterials = 0.75 > Utility.RandomDouble() )
				entries = SmallBulkEntry.TinkeringSmalls;
			else
				entries = SmallBulkEntry.TinkeringSmallsRegular;

			if ( entries.Length > 0 )
			{
				SmallBulkEntry entry = entries[Utility.Random( entries.Length )];
				BulkMaterialType material = useMaterials ? GetRandomMaterial( BulkMaterialType.DullCopper, m_TinkerMaterialChances ) : BulkMaterialType.None;

				if ( material != BulkMaterialType.None && CannotAssignMaterial( entry.Type ) )
					material = BulkMaterialType.None;

				this.Hue = 1109;
				this.AmountMax = Utility.RandomList( 10, 15, 20 );
				this.Type = entry.Type;
				this.Number = entry.Number;
				this.Graphic = entry.Graphic;
				this.GraphicHue = entry.Hue;
				this.RequireExceptional = useMaterials ? Utility.RandomBool() : false;
				this.Material = material;

				if ( entry.Type.IsSubclassOf( typeof( BaseJewel ) ) )
					AssignGemType( entry.Type );
			}
		}

		public SmallTinkerBOD( int amountCur, int amountMax, Type type, int number, int graphic, bool reqExceptional, BulkMaterialType mat, int hue, GemType gemType )
		{
			this.Hue = 1109;
			this.AmountMax = amountMax;
			this.AmountCur = amountCur;
			this.Type = type;
			this.Number = number;
			this.Graphic = graphic;
			this.RequireExceptional = reqExceptional;
			this.Material = mat;
			this.GraphicHue = hue;
			m_GemType = gemType;
		}

		private SmallTinkerBOD( SmallBulkEntry entry, BulkMaterialType material, int amountMax, bool reqExceptional )
		{
			this.Hue = 1109;
			this.AmountMax = amountMax;
			this.Type = entry.Type;
			this.Number = entry.Number;
			this.Graphic = entry.Graphic;
			this.GraphicHue = entry.Hue;
			this.RequireExceptional = reqExceptional;
			this.Material = material;
		}

		public static SmallTinkerBOD CreateRandomFor( Mobile m )
		{
			SmallBulkEntry[] entries;
			bool useMaterials;

			if ( useMaterials = 0.75 > Utility.RandomDouble() )
				entries = SmallBulkEntry.TinkeringSmalls;
			else
				entries = SmallBulkEntry.TinkeringSmallsRegular;

			if ( entries.Length > 0 )
			{
				double theirSkill = m.Skills[SkillName.Tinkering].Base;
				int amountMax = GetAmountMaxForSkill( theirSkill );
				BulkMaterialType material = BulkMaterialType.None;

				if ( useMaterials && theirSkill >= 70.1 )
				{
					for ( int i = 0; i < 20; ++i )
					{
						BulkMaterialType check = GetRandomMaterial( BulkMaterialType.DullCopper, m_TinkerMaterialChances );

						if ( theirSkill >= GetRequiredSkill( check ) )
						{
							material = check;
							break;
						}
					}
				}

				double excChance = 0.0;

				if ( useMaterials && theirSkill >= 70.1 )
					excChance = ( theirSkill + 80.0 ) / 200.0;

				bool reqExceptional = excChance > Utility.RandomDouble();

				List<SmallBulkEntry> validEntries = FilterValidEntries( m, DefTinkering.CraftSystem, entries, reqExceptional );

				if ( validEntries.Count > 0 )
				{
					SmallBulkEntry entry = validEntries[Utility.Random( validEntries.Count )];

					if ( material != BulkMaterialType.None && CannotAssignMaterial( entry.Type ) )
						material = BulkMaterialType.None;

					SmallTinkerBOD bod = new SmallTinkerBOD( entry, material, amountMax, reqExceptional );

					if ( entry.Type.IsSubclassOf( typeof( BaseJewel ) ) )
						bod.AssignGemType( entry.Type );

					return bod;
				}
			}

			return null;
		}

		public static bool CannotAssignMaterial( Type t )
		{
			if ( t == null )
				return true;

			for ( int i = 0; i < _NonMaterials.Length; ++i )
			{
				if ( t == _NonMaterials[i] || t.IsSubclassOf( _NonMaterials[i] ) )
					return true;
			}

			CraftItem item = DefTinkering.CraftSystem.CraftItems.SearchFor( t );

			if ( item == null )
				return true;

			for ( int i = 0; i < item.Resources.Count; ++i )
			{
				if ( typeof( BaseIngot ).IsAssignableFrom( item.Resources.GetAt( i ).ItemType ) )
					return false;
			}

			return true;
		}

		public static bool CannotAssignMaterialForType( Type t )
		{
			return CannotAssignMaterial( t );
		}

		public override bool CheckType( Type type )
		{
			return base.CheckType( type ) || CheckTinkerType( type, this.Type );
		}

		public override bool CheckType( Item item )
		{
			if ( m_GemType != GemType.None && ( !( item is BaseJewel ) || ( (BaseJewel)item ).GemType != m_GemType ) )
				return false;

			return base.CheckType( item ) || CheckTinkerType( item.GetType(), this.Type );
		}

		public static bool CheckTinkerType( Type actual, Type lookingfor )
		{
			if ( actual == null || lookingfor == null )
				return false;

			for ( int i = 0; i < _TinkerTypeTable.Length; ++i )
			{
				Type[] types = _TinkerTypeTable[i];
				bool match = false;

				for ( int j = 0; j < types.Length; ++j )
				{
					if ( types[j] == lookingfor )
					{
						match = true;
						break;
					}
				}

				if ( match )
				{
					for ( int j = 0; j < types.Length; ++j )
					{
						if ( types[j] == actual )
							return true;
					}
				}
			}

			return false;
		}

		public void AssignGemType( Type jewelType )
		{
			m_GemType = (GemType)Utility.RandomMinMax( 1, 9 );
			AssignGemNumber( jewelType );
		}

		public void AssignGemNumber( Type jewelType )
		{
			int offset = (int)m_GemType - 1;
			int loc;

			if ( jewelType == typeof( GoldRing ) || jewelType == typeof( SilverRing ) )
				loc = 1044176;
			else if ( jewelType == typeof( GoldBracelet ) || jewelType == typeof( SilverBracelet ) )
				loc = 1044221;
			else
				loc = 1044203;

			this.Number = loc + offset;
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
			List<Item> list = new List<Item>();
			RewardGroup rewardGroup = TinkeringRewardCalculator.Instance.LookupRewards( TinkeringRewardCalculator.Instance.ComputePoints( this ) );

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

		public SmallTinkerBOD( Serial serial ) : base( serial )
		{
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
