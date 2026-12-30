using System;
using System.Collections;
using Server.Custom.Alcohol;
using Server.Mobiles;
using Server.Network;
using Server.Targeting;

namespace Server.Items
{
	public enum BeverageType
	{
		Ale,
		Cider,
		Liquor,
		Milk,
		Wine,
		Water,
		SaltWater
	}

	public interface IHasQuantity
	{
		int Quantity { get; set; }
	}

	public interface IWaterSource : IHasQuantity
	{
	}

	// TODO: Flipable attributes

	[TypeAlias( "Server.Items.BottleAle", "Server.Items.BottleLiquor", "Server.Items.BottleWine" )]
	public class BeverageBottle : BaseBeverage
	{
		public override int BaseLabelNumber { get { return 1042959; } } // a bottle of Ale
		public override int MaxQuantity { get { return 5; } }
		public override bool Fillable { get { return false; } }

		public override int ComputeItemID()
		{
			if( !IsEmpty )
			{
				switch( Content )
				{
					case BeverageType.Ale: return 0x99F;
					case BeverageType.Cider: return 0x99F;
					case BeverageType.Liquor: return 0x99B;
					case BeverageType.Milk: return 0x99B;
					case BeverageType.Wine: return 0x9C7;
					case BeverageType.Water: return 0x99B;
					case BeverageType.SaltWater: return 0x99B;
				}
			}

			return 0;
		}

		[Constructable]
		public BeverageBottle( BeverageType type )
			: base( type )
		{
			Weight = 1.0;
		}

		public BeverageBottle( Serial serial )
			: base( serial )
		{
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int)1 ); // version
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();

			switch( version )
			{
				case 0:
					{
						if( CheckType( "BottleAle" ) )
						{
							Quantity = MaxQuantity;
							Content = BeverageType.Ale;
						}
						else if( CheckType( "BottleLiquor" ) )
						{
							Quantity = MaxQuantity;
							Content = BeverageType.Liquor;
						}
						else if( CheckType( "BottleWine" ) )
						{
							Quantity = MaxQuantity;
							Content = BeverageType.Wine;
						}
						else
						{
							throw new Exception( World.LoadingType );
						}

						break;
					}
			}
		}
	}

	public class Jug : BaseBeverage
	{
		public override int BaseLabelNumber { get { return 1042965; } } // a jug of Ale
		public override int MaxQuantity { get { return 10; } }
		public override bool Fillable { get { return false; } }

		public override int ComputeItemID()
		{
			if( !IsEmpty )
				return 0x9C8;

			return 0;
		}

		[Constructable]
		public Jug( BeverageType type )
			: base( type )
		{
			Weight = 1.0;
		}

		public Jug( Serial serial )
			: base( serial )
		{
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int)1 ); // version
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();
		}
	}

	public class CeramicMug : BaseBeverage
	{
		public override int BaseLabelNumber { get { return 1042982; } } // a ceramic mug of Ale
		public override int MaxQuantity { get { return 1; } }

		public override int ComputeItemID()
		{
			if( ItemID >= 0x995 && ItemID <= 0x999 )
				return ItemID;
			else if( ItemID == 0x9CA )
				return ItemID;

			return 0x995;
		}

		[Constructable]
		public CeramicMug()
		{
			Weight = 1.0;
		}

		[Constructable]
		public CeramicMug( BeverageType type )
			: base( type )
		{
			Weight = 1.0;
		}

		public CeramicMug( Serial serial )
			: base( serial )
		{
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int)1 ); // version
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();
		}
	}

	public class PewterMug : BaseBeverage
	{
		public override int BaseLabelNumber { get { return 1042994; } } // a pewter mug with Ale
		public override int MaxQuantity { get { return 1; } }

		public override int ComputeItemID()
		{
			if( ItemID >= 0xFFF && ItemID <= 0x1002 )
				return ItemID;

			return 0xFFF;
		}

		[Constructable]
		public PewterMug()
		{
			Weight = 1.0;
		}

		[Constructable]
		public PewterMug( BeverageType type )
			: base( type )
		{
			Weight = 1.0;
		}

		public PewterMug( Serial serial )
			: base( serial )
		{
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int)1 ); // version
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();
		}
	}

	public class Goblet : BaseBeverage
	{
		public override int BaseLabelNumber { get { return 1043000; } } // a goblet of Ale
		public override int MaxQuantity { get { return 1; } }

		public override int ComputeItemID()
		{
			if( ItemID == 0x99A || ItemID == 0x9B3 || ItemID == 0x9BF || ItemID == 0x9CB )
				return ItemID;

			return 0x99A;
		}

		[Constructable]
		public Goblet()
		{
			Weight = 1.0;
		}

		[Constructable]
		public Goblet( BeverageType type )
			: base( type )
		{
			Weight = 1.0;
		}

		public Goblet( Serial serial )
			: base( serial )
		{
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int)1 ); // version
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();
		}
	}

	[TypeAlias( "Server.Items.MugAle", "Server.Items.GlassCider", "Server.Items.GlassLiquor",
		 "Server.Items.GlassMilk", "Server.Items.GlassWine", "Server.Items.GlassWater" )]
	public class GlassMug : BaseBeverage
	{
		public override int EmptyLabelNumber { get { return 1022456; } } // mug
		public override int BaseLabelNumber { get { return 1042976; } } // a mug of Ale
		public override int MaxQuantity { get { return 5; } }

		public override int ComputeItemID()
		{
			if( IsEmpty )
				return ( ItemID >= 0x1F81 && ItemID <= 0x1F84 ? ItemID : 0x1F81 );

			switch( Content )
			{
				case BeverageType.Ale: return ( ItemID == 0x9EF ? 0x9EF : 0x9EE );
				case BeverageType.Cider: return ( ItemID >= 0x1F7D && ItemID <= 0x1F80 ? ItemID : 0x1F7D );
				case BeverageType.Liquor: return ( ItemID >= 0x1F85 && ItemID <= 0x1F88 ? ItemID : 0x1F85 );
				case BeverageType.Milk: return ( ItemID >= 0x1F89 && ItemID <= 0x1F8C ? ItemID : 0x1F89 );
				case BeverageType.Wine: return ( ItemID >= 0x1F8D && ItemID <= 0x1F90 ? ItemID : 0x1F8D );
				case BeverageType.Water:
				case BeverageType.SaltWater:
					return ( ItemID >= 0x1F91 && ItemID <= 0x1F94 ? ItemID : 0x1F91 );
			}

			return 0;
		}

		[Constructable]
		public GlassMug()
		{
			Weight = 1.0;
		}

		[Constructable]
		public GlassMug( BeverageType type )
			: base( type )
		{
			Weight = 1.0;
		}

		public GlassMug( Serial serial )
			: base( serial )
		{
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int)1 ); // version
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();

			switch( version )
			{
				case 0:
					{
						if( CheckType( "MugAle" ) )
						{
							Quantity = MaxQuantity;
							Content = BeverageType.Ale;
						}
						else if( CheckType( "GlassCider" ) )
						{
							Quantity = MaxQuantity;
							Content = BeverageType.Cider;
						}
						else if( CheckType( "GlassLiquor" ) )
						{
							Quantity = MaxQuantity;
							Content = BeverageType.Liquor;
						}
						else if( CheckType( "GlassMilk" ) )
						{
							Quantity = MaxQuantity;
							Content = BeverageType.Milk;
						}
						else if( CheckType( "GlassWine" ) )
						{
							Quantity = MaxQuantity;
							Content = BeverageType.Wine;
						}
						else if( CheckType( "GlassWater" ) )
						{
							Quantity = MaxQuantity;
							Content = BeverageType.Water;
						}
						else
						{
							throw new Exception( World.LoadingType );
						}

						break;
					}
			}
		}
	}

	[TypeAlias( "Server.Items.PitcherAle", "Server.Items.PitcherCider", "Server.Items.PitcherLiquor",
		"Server.Items.PitcherMilk", "Server.Items.PitcherWine", "Server.Items.PitcherWater",
		"Server.Items.GlassPitcher" )]
	public class Pitcher : BaseBeverage
	{
		public override int BaseLabelNumber { get { return 1048128; } } // a Pitcher of Ale
		public override int MaxQuantity { get { return 5; } }

		public override int ComputeItemID()
		{
			if( IsEmpty )
			{
				if( ItemID == 0x9A7 || ItemID == 0xFF7 )
					return ItemID;

				return 0xFF6;
			}

			switch( Content )
			{
				case BeverageType.Ale:
					{
						if( ItemID == 0x1F96 )
							return ItemID;

						return 0x1F95;
					}
				case BeverageType.Cider:
					{
						if( ItemID == 0x1F98 )
							return ItemID;

						return 0x1F97;
					}
				case BeverageType.Liquor:
					{
						if( ItemID == 0x1F9A )
							return ItemID;

						return 0x1F99;
					}
				case BeverageType.Milk:
					{
						if( ItemID == 0x9AD )
							return ItemID;

						return 0x9F0;
					}
				case BeverageType.Wine:
					{
						if( ItemID == 0x1F9C )
							return ItemID;

						return 0x1F9B;
					}
				case BeverageType.Water:
				case BeverageType.SaltWater:
					{
						if( ItemID == 0xFF8 || ItemID == 0xFF9 || ItemID == 0x1F9E )
							return ItemID;

						return 0x1F9D;
					}
			}

			return 0;
		}

		[Constructable]
		public Pitcher()
		{
			Weight = 2.0;
		}

		[Constructable]
		public Pitcher( BeverageType type )
			: base( type )
		{
			Weight = 2.0;
		}

		public Pitcher( Serial serial )
			: base( serial )
		{
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int)1 ); // version
		}

		public override void Deserialize( GenericReader reader )
		{
			if( CheckType( "PitcherWater" ) || CheckType( "GlassPitcher" ) )
				base.InternalDeserialize( reader, false );
			else
				base.InternalDeserialize( reader, true );

			int version = reader.ReadInt();

			switch( version )
			{
				case 0:
					{
						if( CheckType( "PitcherAle" ) )
						{
							Quantity = MaxQuantity;
							Content = BeverageType.Ale;
						}
						else if( CheckType( "PitcherCider" ) )
						{
							Quantity = MaxQuantity;
							Content = BeverageType.Cider;
						}
						else if( CheckType( "PitcherLiquor" ) )
						{
							Quantity = MaxQuantity;
							Content = BeverageType.Liquor;
						}
						else if( CheckType( "PitcherMilk" ) )
						{
							Quantity = MaxQuantity;
							Content = BeverageType.Milk;
						}
						else if( CheckType( "PitcherWine" ) )
						{
							Quantity = MaxQuantity;
							Content = BeverageType.Wine;
						}
						else if( CheckType( "PitcherWater" ) )
						{
							Quantity = MaxQuantity;
							Content = BeverageType.Water;
						}
						else if( CheckType( "GlassPitcher" ) )
						{
							Quantity = 0;
							Content = BeverageType.Water;
						}
						else
						{
							throw new Exception( World.LoadingType );
						}

						break;
					}
			}
		}
	}

	public abstract class BaseBeverage : Item, IHasQuantity
	{
		private BeverageType m_Content;
		private int m_Quantity;
		private Mobile m_Poisoner;
		private Poison m_Poison;

		public override int LabelNumber
		{
			get
			{
				int num = BaseLabelNumber;

				if( IsEmpty || num == 0 || m_Content == BeverageType.SaltWater )
					return EmptyLabelNumber;

				return BaseLabelNumber + (int)m_Content;
			}
		}

		public virtual bool ShowQuantity { get { return ( MaxQuantity > 1 ); } }
		public virtual bool Fillable { get { return true; } }
		public virtual bool Pourable { get { return true; } }

		public virtual int EmptyLabelNumber { get { return base.LabelNumber; } }
		public virtual int BaseLabelNumber { get { return 0; } }

		public abstract int MaxQuantity { get; }

		public abstract int ComputeItemID();

		[CommandProperty( AccessLevel.GameMaster )]
		public bool IsEmpty
		{
			get { return ( m_Quantity <= 0 ); }
		}

		[CommandProperty( AccessLevel.GameMaster )]
		public bool ContainsAlchohol
		{
			get { return ( !IsEmpty && m_Content != BeverageType.Milk && m_Content != BeverageType.Water && m_Content != BeverageType.SaltWater ); }
		}

		[CommandProperty( AccessLevel.GameMaster )]
		public bool IsFull
		{
			get { return ( m_Quantity >= MaxQuantity ); }
		}

		[CommandProperty( AccessLevel.GameMaster )]
		public Poison Poison
		{
			get { return m_Poison; }
			set { m_Poison = value; }
		}

		[CommandProperty( AccessLevel.GameMaster )]
		public Mobile Poisoner
		{
			get { return m_Poisoner; }
			set { m_Poisoner = value; }
		}

		[CommandProperty( AccessLevel.GameMaster )]
		public BeverageType Content
		{
			get { return m_Content; }
			set
			{
				m_Content = value;

				InvalidateProperties();

				int itemID = ComputeItemID();

				if( itemID > 0 )
					ItemID = itemID;
				else
					Delete();
			}
		}

		[CommandProperty( AccessLevel.GameMaster )]
		public int Quantity
		{
			get { return m_Quantity; }
			set
			{
				if( value < 0 )
					value = 0;
				else if( value > MaxQuantity )
					value = MaxQuantity;

				m_Quantity = value;

				InvalidateProperties();

				int itemID = ComputeItemID();

				if( itemID > 0 )
					ItemID = itemID;
				else
					Delete();
			}
		}

		public virtual int GetQuantityDescription()
		{
			int perc = ( m_Quantity * 100 ) / MaxQuantity;

			if( perc <= 0 )
				return 1042975; // It's empty.
			else if( perc <= 33 )
				return 1042974; // It's nearly empty.
			else if( perc <= 66 )
				return 1042973; // It's half full.
			else
				return 1042972; // It's full.
		}

		public override void GetProperties( ObjectPropertyList list )
		{
			base.GetProperties( list );

			if( ShowQuantity )
				list.Add( GetQuantityDescription() );
		}

		public override void OnSingleClick( Mobile from )
		{
			base.OnSingleClick( from );

			if( ShowQuantity )
				LabelTo( from, GetQuantityDescription() );
		}

		public virtual bool ValidateUse( Mobile from, bool message )
		{
			if( Deleted )
				return false;

			if( !Movable && !Fillable )
			{
				Multis.BaseHouse house = Multis.BaseHouse.FindHouseAt( this );

				if( house == null || !house.IsLockedDown( this ) )
				{
					if( message )
						from.SendLocalizedMessage( 502946, "", 0x59 ); // That belongs to someone else.

					return false;
				}
			}

			if( from.Map != Map || !from.InRange( GetWorldLocation(), 2 ) || !from.InLOS( this ) )
			{
				if( message )
					from.LocalOverheadMessage( MessageType.Regular, 0x3B2, 1019045 ); // I can't reach that.

				return false;
			}

			return true;
		}

		private const int WaterFillRange = 2;

		public override string DefaultName
		{
			get
			{
				if( !IsEmpty && m_Content == BeverageType.SaltWater )
					return ( this is Pitcher ) ? "кувшин с солёной водой" : "сосуд с солёной водой";

				return base.DefaultName;
			}
		}

		private static bool IsStaticFreshWaterSource( int itemID )
		{
			itemID &= TileData.MaxItemValue;

			if( itemID == 0x154D || ( itemID >= 0xB41 && itemID <= 0xB44 ) )
				return true;

			return ( TileData.ItemTable[itemID].Flags & TileFlag.Wet ) != 0;
		}

		private static bool IsNaturalWater( object targ )
		{
			if( targ is LandTarget )
			{
				LandTarget land = (LandTarget)targ;
				return ( TileData.LandTable[land.TileID & TileData.MaxLandValue].Flags & TileFlag.Wet ) != 0;
			}

			// Статичные «мокрые» тайлы (фонтаны, колодцы, купели и т.п.) считаются пресной водой.
			return false;
		}

		private void FillSaltWater( Mobile from )
		{
			Content = BeverageType.SaltWater;
			Poison = null;
			Poisoner = null;
			Quantity = MaxQuantity;

			from.PlaySound( 0x4E );
			from.SendMessage( 0x35, "Вы наполняете {0} солёной водой. Пить её нельзя — вскипятите её в меню Cooking по рецепту «Кипячёная вода» у огня.", ( this is Pitcher ) ? "кувшин" : "сосуд" );
		}

		private void FillFreshWater( Mobile from )
		{
			Content = BeverageType.Water;
			Poison = null;
			Poisoner = null;
			Quantity = MaxQuantity;

			from.PlaySound( 0x4E );
			from.SendMessage( 0x35, "Вы наполняете {0} пресной водой.", ( this is Pitcher ) ? "кувшин" : "сосуд" );
		}

		private static bool IsWaterSourceTarget( object targ )
		{
			if( targ is BaseWaterContainer )
				return ( (BaseWaterContainer)targ ).Quantity > 0;

			if( targ is BaseBeverage )
			{
				BaseBeverage bev = (BaseBeverage)targ;
				return !bev.IsEmpty && bev.Content == BeverageType.Water;
			}

			if( targ is Item )
			{
				Item item = (Item)targ;
				IWaterSource src = item as IWaterSource;

				if( src == null && item is AddonComponent )
					src = ( (AddonComponent)item ).Addon as IWaterSource;

				return src != null && src.Quantity > 0;
			}

			if( targ is StaticTarget )
				return IsStaticFreshWaterSource( ( (StaticTarget)targ ).ItemID );

			return false;
		}

		private void UseWater_OnTarget( Mobile from, object targ )
		{
			if( !Fillable || !ValidateUse( from, false ) )
				return;

			if( IsWaterSourceTarget( targ ) )
			{
				Fill_OnTarget( from, targ );
				return;
			}

			Pour_OnTarget( from, targ );
		}

		public virtual void Fill_OnTarget( Mobile from, object targ )
		{
			if( !Fillable || !ValidateUse( from, false ) )
				return;

			if( targ is BaseBeverage )
			{
				BaseBeverage bev = (BaseBeverage)targ;

				if( bev.IsEmpty )
				{
					from.SendMessage( 0x22, "В этом сосуде нет жидкости." );
					return;
				}

				if( !IsEmpty && !( Content == BeverageType.Water && !IsFull && bev.Content == BeverageType.Water ) )
				{
					from.SendMessage( 0x22, "Сосуд уже не пуст." );
					return;
				}

				if( !bev.ValidateUse( from, true ) )
					return;

				int take = Math.Min( MaxQuantity - Quantity, bev.Quantity );

				if( take <= 0 )
				{
					from.SendMessage( 0x22, "Сосуд уже полон." );
					return;
				}

				if( IsEmpty )
				{
					Content = bev.Content;
					Poison = bev.Poison;
					Poisoner = bev.Poisoner;
				}

				bev.Quantity -= take;
				Quantity += take;
				from.PlaySound( 0x4E );
			}
			else if( targ is BaseWaterContainer )
			{
				BaseWaterContainer bwc = (BaseWaterContainer)targ;

				if( bwc.IsEmpty )
				{
					from.SendMessage( 0x22, "В этом сосуде нет воды." );
					return;
				}

				if( !IsEmpty && !( Content == BeverageType.Water && !IsFull ) )
				{
					from.SendMessage( 0x22, "Сосуд уже не пуст." );
					return;
				}

				int iNeed = Math.Min( ( MaxQuantity - Quantity ), bwc.Quantity );

				if( iNeed > 0 )
				{
					bwc.Quantity -= iNeed;
					Quantity += iNeed;
					Content = BeverageType.Water;
					Poison = null;
					Poisoner = null;

					from.PlaySound( 0x4E );
					from.SendLocalizedMessage( 1010089 ); // You fill the container with water.
				}
			}
			else if( targ is Item )
			{
				Item item = (Item)targ;
				IWaterSource src;

				src = ( item as IWaterSource );

				if( src == null && item is AddonComponent )
					src = ( ( (AddonComponent)item ).Addon as IWaterSource );

				if( src == null )
				{
					from.SendMessage( 0x22, "Это не источник воды." );
					return;
				}

				if( src.Quantity <= 0 )
				{
					from.SendMessage( 0x22, "Источник воды пуст." );
					return;
				}

				if( from.Map != item.Map || !from.InRange( item.GetWorldLocation(), WaterFillRange ) || !from.InLOS( item ) )
				{
					from.LocalOverheadMessage( MessageType.Regular, 0x3B2, 1019045 ); // I can't reach that.
					return;
				}

				if( !IsEmpty && !( Content == BeverageType.Water && !IsFull ) )
				{
					from.SendMessage( 0x22, "Сосуд уже не пуст." );
					return;
				}

				int need = Math.Min( ( MaxQuantity - Quantity ), src.Quantity );

				if( need <= 0 )
					return;

				Content = BeverageType.Water;
				Poison = null;
				Poisoner = null;
				Quantity += need;
				src.Quantity -= need;

				from.PlaySound( 0x4E );
				from.SendLocalizedMessage( 1010089 ); // You fill the container with water.
			}
			else if( targ is StaticTarget )
			{
				StaticTarget st = (StaticTarget)targ;

				if( !from.InRange( st.Location, WaterFillRange ) || !from.InLOS( st ) )
				{
					from.LocalOverheadMessage( MessageType.Regular, 0x3B2, 1019045 ); // I can't reach that.
					return;
				}

				if( IsStaticFreshWaterSource( st.ItemID ) )
				{
					if( !IsEmpty && !( Content == BeverageType.Water && !IsFull ) )
					{
						from.SendMessage( 0x22, "Сосуд уже не пуст." );
						return;
					}

					FillFreshWater( from );
				}
				else if( IsNaturalWater( st ) )
				{
					if( !IsEmpty && !( Content == BeverageType.SaltWater && !IsFull ) )
					{
						from.SendMessage( 0x22, "Сосуд уже не пуст." );
						return;
					}

					FillSaltWater( from );
				}
				else
				{
					from.SendMessage( 0x22, "Здесь нет воды." );
				}
			}
			else if( targ is LandTarget )
			{
				LandTarget land = (LandTarget)targ;

				if( !from.InRange( land.Location, WaterFillRange ) || !from.InLOS( land ) )
				{
					from.LocalOverheadMessage( MessageType.Regular, 0x3B2, 1019045 ); // I can't reach that.
					return;
				}

				if( IsNaturalWater( land ) )
				{
					if( !IsEmpty && !( Content == BeverageType.SaltWater && !IsFull ) )
					{
						from.SendMessage( 0x22, "Сосуд уже не пуст." );
						return;
					}

					FillSaltWater( from );
				}
				else
				{
					from.SendMessage( 0x22, "Здесь нет воды." );
				}
			}
			else if( targ is Cow )
			{
				if( !IsEmpty )
				{
					from.SendMessage( 0x22, "Сосуд уже не пуст." );
					return;
				}

				Cow cow = (Cow)targ;

				if( cow.TryMilk( from ) )
				{
					Content = BeverageType.Milk;
					Quantity = MaxQuantity;
					from.SendLocalizedMessage( 1080197 ); // You fill the container with milk.
				}
			}
			else
			{
				from.SendMessage( 0x22, "Это не источник воды." );
			}
		}

		private static int[] m_SwampTiles = new int[]
			{
				0x9C4, 0x9EB,
				0x3D65, 0x3D65,
				0x3DC0, 0x3DD9,
				0x3DDB, 0x3DDC,
				0x3DDE, 0x3EF0,
				0x3FF6, 0x3FF6,
				0x3FFC, 0x3FFE,
			};

		#region Effects of achohol
		private static Hashtable m_Table = new Hashtable();

		public static void Initialize()
		{
			EventSink.Login += new LoginEventHandler( EventSink_Login );
		}

		private static void EventSink_Login( LoginEventArgs e )
		{
			CheckHeaveTimer( e.Mobile );
		}

		public static void CheckHeaveTimer( Mobile from )
		{
			if( from == null )
				return;

			if( !AlcoholSystem.Enabled || from.BAC <= 0 || from.Map == Map.Internal || from.Deleted )
			{
				Timer t = (Timer)m_Table[ from ];

				if( t != null )
				{
					t.Stop();
					m_Table.Remove( from );

					if( AlcoholSystem.Enabled && !from.Deleted && from.Map != Map.Internal )
						from.SendMessage( 0x35, "Вы протрезвели." );
				}

				return;
			}

			Timer timer = (Timer)m_Table[ from ];

			if( timer == null )
			{
				if( from.BAC > AlcoholSystem.MaxBAC )
					from.BAC = AlcoholSystem.MaxBAC;

				timer = new HeaveTimer( from );
				timer.Start();

				m_Table[ from ] = timer;
			}
		}

		private class HeaveTimer : Timer
		{
			private Mobile m_Drunk;

			public HeaveTimer( Mobile drunk )
				: base( TimeSpan.FromSeconds( AlcoholSystem.TickSeconds ), TimeSpan.FromSeconds( AlcoholSystem.TickSeconds ) )
			{
				m_Drunk = drunk;

				Priority = TimerPriority.OneSecond;
			}

			protected override void OnTick()
			{
				if( !AlcoholSystem.Enabled || m_Drunk.Deleted || m_Drunk.Map == Map.Internal )
				{
					Stop();
					m_Table.Remove( m_Drunk );
				}
				else if( m_Drunk.Alive )
				{
					if( m_Drunk.BAC > AlcoholSystem.MaxBAC )
						m_Drunk.BAC = AlcoholSystem.MaxBAC;

					int soberChance = AlcoholSystem.SoberChancePercent;

					// chance to get sober
					if( soberChance > 0 && Utility.Random( 100 ) < soberChance )
						--m_Drunk.BAC;

					// необязательная прямая потеря статов (по умолчанию 0: только замедление регена)
					AlcoholSystem.ApplyTick( m_Drunk );

					if( Utility.Random( 1, 4 ) == 1 )
					{
						if( !m_Drunk.Mounted )
						{
							// turn in a random direction
							m_Drunk.Direction = (Direction)Utility.Random( 8 );

							// heave
							m_Drunk.Animate( 32, 5, 1, true, false, 0 );
						}

						// *hic*
						m_Drunk.PublicOverheadMessage( Network.MessageType.Regular, 0x3B2, 500849 );
					}

					if( m_Drunk.BAC <= 0 )
					{
						Stop();
						m_Table.Remove( m_Drunk );

						m_Drunk.SendMessage( 0x35, "Вы протрезвели." );
					}
				}
			}
		}

		#endregion

		public static bool FillThirst( Mobile from, int fillFactor )
		{
			if( from == null || from.Deleted )
				return false;

			if( from.Thirst >= 20 )
			{
				from.SendMessage( 0x22, "Вы уже не хотите пить." );
				return false;
			}

			int iThirst = from.Thirst + fillFactor;

			if( iThirst >= 20 )
			{
				from.Thirst = 20;
				from.SendMessage( 0x35, "Вы пьёте воду и полностью утоляете жажду." );
			}
			else
			{
				from.Thirst = iThirst;

				if( iThirst < 5 )
					from.SendMessage( 0x35, "Вы делаете глоток, но жажда почти не утолена." );
				else if( iThirst < 10 )
					from.SendMessage( 0x35, "Вы пьёте воду, и жажда начинает отступать." );
				else if( iThirst < 15 )
					from.SendMessage( 0x35, "После воды вы чувствуете, что жажда заметно уменьшилась." );
				else
					from.SendMessage( 0x35, "Вы почти утолили жажду." );
			}

			return true;
		}

		public virtual void Pour_OnTarget( Mobile from, object targ )
		{
			if( IsEmpty || !Pourable || !ValidateUse( from, false ) )
				return;

			if( IsWaterSourceTarget( targ ) )
			{
				if( Content == BeverageType.Water && !IsFull )
				{
					Fill_OnTarget( from, targ );
					return;
				}

				if( Content == BeverageType.Water && IsFull )
				{
					from.SendMessage( 0x22, "Сосуд уже полон." );
					return;
				}

				if( Content != BeverageType.Water )
				{
					from.SendMessage( 0x22, "Сосуд не пуст. Сначала выпейте или вылейте содержимое, затем наполните его водой." );
					return;
				}
			}

			if( targ is BaseBeverage )
			{
				BaseBeverage bev = (BaseBeverage)targ;

				if( !bev.ValidateUse( from, true ) )
					return;

				if( bev.IsFull && bev.Content == this.Content )
				{
					from.SendLocalizedMessage( 500848 ); // Couldn't pour it there.  It was already full.
				}
				else if( !bev.IsEmpty )
				{
					from.SendLocalizedMessage( 500846 ); // Can't pour it there.
				}
				else
				{
					bev.Content = this.Content;
					bev.Poison = this.Poison;
					bev.Poisoner = this.Poisoner;

					if( this.Quantity > bev.MaxQuantity )
					{
						bev.Quantity = bev.MaxQuantity;
						this.Quantity -= bev.MaxQuantity;
					}
					else
					{
						bev.Quantity += this.Quantity;
						this.Quantity = 0;
					}

					from.PlaySound( 0x4E );
				}
			}
			else if( from == targ )
			{
				if( Content == BeverageType.SaltWater )
				{
					from.SendMessage( 0x22, "Солёную воду нельзя пить: она только усилит жажду. Вскипятите её в меню Cooking по рецепту «Кипячёная вода» у огня." );
					return;
				}

				if( Content == BeverageType.Water )
				{
					if( !FillThirst( from, 1 ) )
						return;
				}
				else if( from.Thirst < 20 )
				{
					from.Thirst += 1;
				}

				if( ContainsAlchohol )
				{
					int bac = AlcoholSystem.GetBACAmount( this.Content );

					if( bac > 0 )
					{
						from.BAC += bac;

						if( from.BAC > AlcoholSystem.MaxBAC )
							from.BAC = AlcoholSystem.MaxBAC;

						CheckHeaveTimer( from );
					}
				}

				from.PlaySound( Utility.RandomList( 0x30, 0x2D6 ) );

				if( m_Poison != null )
					from.ApplyPoison( m_Poisoner, m_Poison );

				--Quantity;
			}
			else if( targ is BaseWaterContainer )
			{
				BaseWaterContainer bwc = targ as BaseWaterContainer;
				
				if( Content != BeverageType.Water )
				{
					from.SendLocalizedMessage( 500842 ); // Can't pour that in there.
				}
				else if( bwc.Items.Count != 0 )
				{
					from.SendLocalizedMessage( 500841 ); // That has something in it.
				}
				else
				{				
					int itNeeds = Math.Min( ( bwc.MaxQuantity - bwc.Quantity ), Quantity );

					if( itNeeds > 0 )
					{
						bwc.Quantity += itNeeds;
						Quantity -= itNeeds;

						from.PlaySound( 0x4E );
					}
				}
			}
			else
			{
				from.SendLocalizedMessage( 500846 ); // Can't pour it there.
			}
		}

		public override void OnDoubleClick( Mobile from )
		{
			if( IsEmpty )
			{
				if( !Fillable || !ValidateUse( from, true ) )
					return;

				from.BeginTarget( -1, true, TargetFlags.None, new TargetCallback( Fill_OnTarget ) );
				SendLocalizedMessageTo( from, 500837 ); // Fill from what?
			}
			else if( Pourable && ValidateUse( from, true ) )
			{
				if( Content == BeverageType.SaltWater )
				{
					from.SendMessage( 0x22, "Солёную воду нельзя пить. Вскипятите её в меню Cooking по рецепту «Кипячёная вода» у огня." );
				}
				else if( Content == BeverageType.Water && !IsFull && Fillable )
				{
					from.BeginTarget( -1, true, TargetFlags.None, new TargetCallback( UseWater_OnTarget ) );
					from.SendMessage( 0x35, "Выберите источник воды, чтобы долить сосуд, или цель, чтобы выпить/перелить воду." );
				}
				else
				{
					from.BeginTarget( -1, true, TargetFlags.None, new TargetCallback( Pour_OnTarget ) );
					from.SendLocalizedMessage( 1010086 ); // What do you want to use this on?
				}
			}
		}

		public static bool ConsumeTotal( Container pack, BeverageType content, int quantity )
		{
			return ConsumeTotal( pack, typeof( BaseBeverage ), content, quantity );
		}

		public static bool ConsumeTotal( Container pack, Type itemType, BeverageType content, int quantity )
		{
			Item[] items = pack.FindItemsByType( itemType );

			// First pass, compute total
			int total = 0;

			for( int i = 0; i < items.Length; ++i )
			{
				BaseBeverage bev = items[ i ] as BaseBeverage;

				if( bev != null && bev.Content == content && !bev.IsEmpty )
					total += bev.Quantity;
			}

			if( total >= quantity )
			{
				// We've enough, so consume it

				int need = quantity;

				for( int i = 0; i < items.Length; ++i )
				{
					BaseBeverage bev = items[ i ] as BaseBeverage;

					if( bev == null || bev.Content != content || bev.IsEmpty )
						continue;

					int theirQuantity = bev.Quantity;

					if( theirQuantity < need )
					{
						bev.Quantity = 0;
						need -= theirQuantity;
					}
					else
					{
						bev.Quantity -= need;
						return true;
					}
				}
			}

			return false;
		}

		public BaseBeverage()
		{
			ItemID = ComputeItemID();
		}

		public BaseBeverage( BeverageType type )
		{
			m_Content = type;
			m_Quantity = MaxQuantity;
			ItemID = ComputeItemID();
		}

		public BaseBeverage( Serial serial )
			: base( serial )
		{
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int)1 ); // version

			writer.Write( (Mobile)m_Poisoner );

			Poison.Serialize( m_Poison, writer );
			writer.Write( (int)m_Content );
			writer.Write( (int)m_Quantity );
		}

		protected bool CheckType( string name )
		{
			return ( World.LoadingType == String.Format( "Server.Items.{0}", name ) );
		}

		public override void Deserialize( GenericReader reader )
		{
			InternalDeserialize( reader, true );
		}

		protected void InternalDeserialize( GenericReader reader, bool read )
		{
			base.Deserialize( reader );

			if( !read )
				return;

			int version = reader.ReadInt();

			switch( version )
			{
				case 1:
					{
						m_Poisoner = reader.ReadMobile();
						goto case 0;
					}
				case 0:
					{
						m_Poison = Poison.Deserialize( reader );
						m_Content = (BeverageType)reader.ReadInt();
						m_Quantity = reader.ReadInt();
						break;
					}
			}
		}
	}
}