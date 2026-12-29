using System;
using System.Collections.Generic;
using Server.Engines.Craft;
using Server.Items;
using Server.Mobiles;

namespace Server.Engines.BulkOrders
{
	[TypeAlias( "Scripts.Engines.BulkOrders.SmallBOD" )]
	public abstract class SmallBOD : Item
	{
		private int m_AmountCur, m_AmountMax;
		private Type m_Type;
		private int m_Number;
		private int m_Graphic;
		private int m_GraphicHue;
		private bool m_RequireExceptional;
		private BulkMaterialType m_Material;

		public abstract BODType BODType { get; }

		[CommandProperty( AccessLevel.GameMaster )]
		public int AmountCur{ get{ return m_AmountCur; } set{ m_AmountCur = value; InvalidateProperties(); } }

		[CommandProperty( AccessLevel.GameMaster )]
		public int AmountMax{ get{ return m_AmountMax; } set{ m_AmountMax = value; InvalidateProperties(); } }

		[CommandProperty( AccessLevel.GameMaster )]
		public Type Type{ get{ return m_Type; } set{ m_Type = value; } }

		[CommandProperty( AccessLevel.GameMaster )]
		public int Number{ get{ return m_Number; } set{ m_Number = value; InvalidateProperties(); } }

		[CommandProperty( AccessLevel.GameMaster )]
		public int Graphic{ get{ return m_Graphic; } set{ m_Graphic = value; } }

		[CommandProperty( AccessLevel.GameMaster )]
		public int GraphicHue{ get{ return m_GraphicHue; } set{ m_GraphicHue = value; } }

		[CommandProperty( AccessLevel.GameMaster )]
		public bool RequireExceptional{ get{ return m_RequireExceptional; } set{ m_RequireExceptional = value; InvalidateProperties(); } }

		[CommandProperty( AccessLevel.GameMaster )]
		public BulkMaterialType Material{ get{ return m_Material; } set{ m_Material = value; InvalidateProperties(); } }

		[CommandProperty( AccessLevel.GameMaster )]
		public bool Complete{ get{ return ( m_AmountCur == m_AmountMax ); } }

		public override int LabelNumber{ get{ return 1045151; } } // a bulk order deed

		[Constructable]
		public SmallBOD( int hue, int amountMax, Type type, int number, int graphic, bool requireExeptional, BulkMaterialType material ) : base( 0x14EF )
		{
			Weight = 1.0;
			Hue = hue; // Blacksmith: 0x44E; Tailoring: 0x483
			LootType = LootType.Blessed;

			m_AmountMax = amountMax;
			m_Type = type;
			m_Number = number;
			m_Graphic = graphic;
			m_RequireExceptional = requireExeptional;
			m_Material = material;
		}

		public SmallBOD() : base( 0x14EF )
		{
			Weight = 1.0;
			LootType = LootType.Blessed;
		}

		public static BulkMaterialType GetRandomMaterial( BulkMaterialType start, double[] chances )
		{
			double random = Utility.RandomDouble();

			for ( int i = 0; i < chances.Length; ++i )
			{
				if ( random < chances[i] )
					return ( i == 0 ? BulkMaterialType.None : start + (i - 1) );

				random -= chances[i];
			}

			return BulkMaterialType.None;
		}

		public static BulkMaterialType GetMaterial( CraftResource resource )
		{
			switch ( resource )
			{
				case CraftResource.DullCopper: return BulkMaterialType.DullCopper;
				case CraftResource.ShadowIron: return BulkMaterialType.ShadowIron;
				case CraftResource.Copper: return BulkMaterialType.Copper;
				case CraftResource.Bronze: return BulkMaterialType.Bronze;
				case CraftResource.Gold: return BulkMaterialType.Gold;
				case CraftResource.Agapite: return BulkMaterialType.Agapite;
				case CraftResource.Verite: return BulkMaterialType.Verite;
				case CraftResource.Valorite: return BulkMaterialType.Valorite;
				case CraftResource.SpinedLeather: return BulkMaterialType.Spined;
				case CraftResource.HornedLeather: return BulkMaterialType.Horned;
				case CraftResource.BarbedLeather: return BulkMaterialType.Barbed;
				case CraftResource.OakWood: return BulkMaterialType.OakWood;
				case CraftResource.AshWood: return BulkMaterialType.AshWood;
				case CraftResource.YewWood: return BulkMaterialType.YewWood;
				case CraftResource.Heartwood: return BulkMaterialType.Heartwood;
				case CraftResource.Bloodwood: return BulkMaterialType.Bloodwood;
				case CraftResource.Frostwood: return BulkMaterialType.Frostwood;
			}

			return BulkMaterialType.None;
		}

		public static BulkMaterialType GetItemMaterial( Item item )
		{
			if ( item == null )
				return BulkMaterialType.None;

			if ( item.CraftedResource != 0 )
				return GetMaterial( (CraftResource)item.CraftedResource );

			if ( item is BaseArmor )
				return GetMaterial( ((BaseArmor)item).Resource );
			else if ( item is BaseClothing )
				return GetMaterial( ((BaseClothing)item).Resource );
			else if ( item is BaseWeapon )
				return GetMaterial( ((BaseWeapon)item).Resource );
			else if ( item is BaseJewel )
				return GetMaterial( ((BaseJewel)item).Resource );

			return BulkMaterialType.None;
		}

		public static bool IsItemExceptional( Item item )
		{
			if ( item == null )
				return false;

			if ( item.CraftedQuality != 0 )
				return item.CraftedQuality == 2;

			if ( item is BaseWeapon )
				return ((BaseWeapon)item).Quality == WeaponQuality.Exceptional;
			else if ( item is BaseArmor )
				return ((BaseArmor)item).Quality == ArmorQuality.Exceptional;
			else if ( item is BaseClothing )
				return ((BaseClothing)item).Quality == ClothingQuality.Exceptional;
			else if ( item is BaseInstrument )
				return ((BaseInstrument)item).Quality == InstrumentQuality.Exceptional;
			else if ( item is BaseTool )
				return ((BaseTool)item).Quality == ToolQuality.Exceptional;
			else if ( item is BaseHarvestTool )
				return ((BaseHarvestTool)item).Quality == ToolQuality.Exceptional;

			return false;
		}

		public static double GetRequiredSkill( BulkMaterialType type )
		{
			switch ( type )
			{
				case BulkMaterialType.DullCopper: return 65.0;
				case BulkMaterialType.ShadowIron: return 70.0;
				case BulkMaterialType.Copper: return 75.0;
				case BulkMaterialType.Bronze: return 80.0;
				case BulkMaterialType.Gold: return 85.0;
				case BulkMaterialType.Agapite: return 90.0;
				case BulkMaterialType.Verite: return 95.0;
				case BulkMaterialType.Valorite: return 100.0;
				case BulkMaterialType.Spined: return 65.0;
				case BulkMaterialType.Horned: return 80.0;
				case BulkMaterialType.Barbed: return 99.0;
				case BulkMaterialType.OakWood: return 65.0;
				case BulkMaterialType.AshWood: return 80.0;
				case BulkMaterialType.YewWood: return 95.0;
				case BulkMaterialType.Heartwood:
				case BulkMaterialType.Bloodwood:
				case BulkMaterialType.Frostwood: return 100.0;
			}

			return 0.0;
		}

		public virtual bool CheckType( Type type )
		{
			return m_Type != null && type != null && ( type == m_Type || type.IsSubclassOf( m_Type ) );
		}

		public virtual bool CheckType( Item item )
		{
			return item != null && CheckType( item.GetType() );
		}

		public static bool CannotAssignMaterialForType( Type t )
		{
			return false;
		}

		public static List<SmallBulkEntry> FilterValidEntries( Mobile m, CraftSystem system, SmallBulkEntry[] entries, bool reqExceptional )
		{
			List<SmallBulkEntry> valid = new List<SmallBulkEntry>();

			if ( entries == null || system == null )
				return valid;

			for ( int i = 0; i < entries.Length; ++i )
			{
				CraftItem item = system.CraftItems.SearchFor( entries[i].Type );

				if ( item != null )
				{
					bool allRequiredSkills = true;
					double chance = item.GetSuccessChance( m, system, false, ref allRequiredSkills );

					if ( allRequiredSkills && chance >= 0.0 )
					{
						if ( reqExceptional )
							chance = item.GetExceptionalChance( system, chance, m );

						if ( chance > 0.0 )
							valid.Add( entries[i] );
					}
				}
			}

			return valid;
		}

		public static int GetAmountMaxForSkill( double skill )
		{
			if ( skill >= 70.1 )
				return Utility.RandomList( 10, 15, 20, 20 );
			else if ( skill >= 50.1 )
				return Utility.RandomList( 10, 15, 15, 20 );
			else
				return Utility.RandomList( 10, 10, 15, 20 );
		}

		public override void GetProperties( ObjectPropertyList list )
		{
			base.GetProperties( list );

			list.Add( 1060654 ); // small bulk order

			if ( m_RequireExceptional )
				list.Add( 1045141 ); // All items must be exceptional.

			if ( m_Material != BulkMaterialType.None )
				list.Add( SmallBODGump.GetMaterialNumberFor( m_Material ) ); // All items must be made with x material.

			list.Add( 1060656, m_AmountMax.ToString() ); // amount to make: ~1_val~
			list.Add( 1060658, "#{0}\t{1}", m_Number, m_AmountCur ); // ~1_val~: ~2_val~
		}

		public override void OnDoubleClick( Mobile from )
		{
			if ( IsChildOf( from.Backpack ) || InSecureTrade || RootParent is PlayerVendor )
				from.SendGump( new SmallBODGump( from, this ) );
			else
				from.SendLocalizedMessage( 1045156 ); // You must have the deed in your backpack to use it.
		}

		public override void OnDoubleClickNotAccessible( Mobile from )
		{
			OnDoubleClick( from );
		}

		public override void OnDoubleClickSecureTrade( Mobile from )
		{
			OnDoubleClick( from );
		}

		public void BeginCombine( Mobile from )
		{
			if ( m_AmountCur < m_AmountMax )
				from.Target = new SmallBODTarget( this );
			else
				from.SendLocalizedMessage( 1045166 ); // The maximum amount of requested items have already been combined to this deed.
		}

		public abstract List<Item> ComputeRewards( bool full );
		public abstract int ComputeGold();
		public abstract int ComputeFame();

		public virtual void GetRewards( out Item reward, out int gold, out int fame )
		{
			reward = null;
			gold = ComputeGold();
			fame = ComputeFame();

			List<Item> rewards = ComputeRewards( false );

			if ( rewards.Count > 0 )
			{
				reward = rewards[Utility.Random( rewards.Count )];

				for ( int i = 0; i < rewards.Count; ++i )
				{
					if ( rewards[i] != reward )
						rewards[i].Delete();
				}
			}
		}

		public void EndCombine( Mobile from, object o )
		{
			if ( o is Item && ((Item)o).IsChildOf( from.Backpack ) )
			{
				Item item = (Item)o;

				if ( m_AmountCur >= m_AmountMax )
				{
					from.SendLocalizedMessage( 1045166 ); // The maximum amount of requested items have already been combined to this deed.
				}
				else if ( !CheckType( item ) )
				{
					from.SendLocalizedMessage( 1045169 ); // The item is not in the request.
				}
				else
				{
					BulkMaterialType material = GetItemMaterial( item );

					if ( m_Material != BulkMaterialType.None && material != m_Material )
					{
						if ( m_Material >= BulkMaterialType.DullCopper && m_Material <= BulkMaterialType.Valorite )
							from.SendLocalizedMessage( 1045168 ); // The item is not made from the requested ore.
						else if ( m_Material >= BulkMaterialType.Spined && m_Material <= BulkMaterialType.Barbed )
							from.SendLocalizedMessage( 1049352 ); // The item is not made from the requested leather type.
						else
							from.SendMessage( "The item is not made from the requested wood type." );
					}
					else if ( m_RequireExceptional && !IsItemExceptional( item ) )
					{
						from.SendLocalizedMessage( 1045167 ); // The item must be exceptional.
					}
					else if ( item.Amount > 1 && m_AmountCur + item.Amount > m_AmountMax )
					{
						from.SendMessage( "You have provided more than has been requested by this deed." );
					}
					else
					{
						if ( item.Amount > 1 )
						{
							m_AmountCur += item.Amount;
							item.Delete();
						}
						else
						{
							item.Delete();
							++m_AmountCur;
						}

						InvalidateProperties();

						from.SendLocalizedMessage( 1045170 ); // The item has been combined with the deed.

						from.SendGump( new SmallBODGump( from, this ) );

						if ( m_AmountCur < m_AmountMax )
							BeginCombine( from );
					}
				}
			}
			else
			{
				from.SendLocalizedMessage( 1045158 ); // You must have the item in your backpack to target it.
			}
		}

		public SmallBOD( Serial serial ) : base( serial )
		{
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 1 ); // version

			writer.Write( m_GraphicHue );

			writer.Write( m_AmountCur );
			writer.Write( m_AmountMax );
			writer.Write( m_Type == null ? null : m_Type.FullName );
			writer.Write( m_Number );
			writer.Write( m_Graphic );
			writer.Write( m_RequireExceptional );
			writer.Write( (int) m_Material );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();

			switch ( version )
			{
				case 1:
				{
					m_GraphicHue = reader.ReadInt();
					goto case 0;
				}
				case 0:
				{
					m_AmountCur = reader.ReadInt();
					m_AmountMax = reader.ReadInt();

					string type = reader.ReadString();

					if ( type != null )
						m_Type = ScriptCompiler.FindTypeByFullName( type );

					m_Number = reader.ReadInt();
					m_Graphic = reader.ReadInt();
					m_RequireExceptional = reader.ReadBool();
					m_Material = (BulkMaterialType)reader.ReadInt();

					break;
				}
			}

			if ( Weight == 0.0 )
				Weight = 1.0;

			if ( Parent == null && Map == Map.Internal && Location == Point3D.Zero )
				Delete();
		}
	}
}
