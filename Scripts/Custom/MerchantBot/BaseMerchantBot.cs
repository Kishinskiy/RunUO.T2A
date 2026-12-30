using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Server;
using Server.Items;
using Server.Mobiles;

namespace Server.Mobiles
{
	public abstract class BaseMerchantBot : PlayerVendor
	{
		protected static readonly TimeSpan UpdateInterval = TimeSpan.FromHours( 4.0 );
		protected static readonly int MaxItemsOnSale = 15;
		protected static readonly FieldInfo SellItemsField =
			typeof( PlayerVendor ).GetField( "m_SellItems", BindingFlags.Instance | BindingFlags.NonPublic );

		private Timer m_MarketTimer;
		private bool m_MarketTimerStarted;

		public abstract string ProfessionName { get; }
		public virtual int Tier { get { return 1; } }
		public virtual int RequiredGuildRank { get { return 11; } }
		public virtual NpcGuild RequiredNpcGuild { get { return NpcGuild.None; } }

		public BaseMerchantBot() : base( null, null )
		{
			Female = false;
			Body = 0x190;
			Name = NameList.RandomName( "male" );
			Title = String.Format( "[Tier {0}] {1} Merchant", Tier, ProfessionName );
			CantWalk = false;
			HoldGold = 500000 * Tier;
			Direction = (Direction)Utility.Random( 8 );

			DressUp();
		}

		public override void InitOutfit()
		{
			Container pack = new VendorBackpack();
			pack.Movable = false;
			AddItem( pack );

			Utility.AssignRandomHair( this );
		}

		public static int GetPlayerRank( PlayerMobile pm )
		{
			if ( pm == null )
				return 11;

			// В T2A нет GuildRankSystem: ранг растёт вместе с суммой навыков (11 — новичок, 1 — мастер).
			int totalSkill = pm.SkillsTotal / 10;
			int rank = 11 - ( ( totalSkill - 200 ) / 50 );

			if ( rank < 1 )
				rank = 1;
			if ( rank > 11 )
				rank = 11;

			return rank;
		}

		public bool CheckAccess( Mobile from, bool silent )
		{
			PlayerMobile pm = from as PlayerMobile;

			if ( pm == null )
				return false;

			if ( pm.AccessLevel >= AccessLevel.GameMaster )
				return true;

			if ( RequiredNpcGuild != NpcGuild.None && pm.NpcGuild != RequiredNpcGuild )
			{
				if ( !silent )
					SayTo( pm, String.Format( "Я торгую только с официальными членами гильдии {0}!", RequiredNpcGuild ) );

				return false;
			}

			if ( GetPlayerRank( pm ) > RequiredGuildRank )
			{
				if ( !silent )
					SayTo( pm, String.Format( "Твой статус слишком низок. Для торговли со мной нужен минимум {0}-й ранг гильдии!", RequiredGuildRank ) );

				return false;
			}

			return true;
		}

		public override bool CanBuyFrom( Mobile from )
		{
			return CheckAccess( from, false );
		}

		public override void OnDoubleClick( Mobile from )
		{
			if ( !CheckAccess( from, false ) )
				return;

			base.OnDoubleClick( from );
		}

		public override void DisplayPaperdollTo( Mobile m )
		{
			if ( !CheckAccess( m, false ) )
				return;

			base.DisplayPaperdollTo( m );
		}

		public override void OnSpeech( SpeechEventArgs e )
		{
			Mobile from = e.Mobile;

			if ( !e.Handled && from != null && from.Alive && from.GetDistanceToSqrt( this ) <= 3
				&& ( e.HasKeyword( 0x3C ) || e.HasKeyword( 0x171 ) || e.HasKeyword( 0x3D ) || e.HasKeyword( 0x172 ) ) )
			{
				if ( !CheckAccess( from, false ) )
					return;
			}

			base.OnSpeech( e );
		}

		protected abstract void DressUp();
		public abstract bool IsItemForProfession( Item item );
		protected abstract void GenerateCraftedStock( Hashtable sellItems );

		private Hashtable GetSellItems()
		{
			if ( SellItemsField == null )
				return null;

			return SellItemsField.GetValue( this ) as Hashtable;
		}

		public void ProcessMarketCycle()
		{
			if ( Backpack == null || Deleted || Map == null || Map == Map.Internal )
				return;

			Hashtable sellItems = GetSellItems();

			if ( sellItems == null )
				return;

			List<Item> toRemove = new List<Item>();

			foreach ( DictionaryEntry de in sellItems )
			{
				Item item = de.Key as Item;

				if ( item != null && !item.Deleted && Utility.RandomDouble() < 0.30 )
					toRemove.Add( item );
			}

			foreach ( Item item in toRemove )
			{
				if ( item != null && !item.Deleted )
					item.Delete();
			}

			if ( Utility.RandomDouble() < 0.45 && sellItems.Count < MaxItemsOnSale )
				TrySpeculatePlayerVendors( sellItems );

			if ( sellItems.Count < MaxItemsOnSale )
			{
				int itemsToGenerate = Utility.RandomMinMax( 1, 3 );

				for ( int i = 0; i < itemsToGenerate && sellItems.Count < MaxItemsOnSale; ++i )
					GenerateCraftedStock( sellItems );
			}

			InvalidateProperties();
		}

		public override bool OnDragDrop( Mobile from, Item item )
		{
			if ( !CheckAccess( from, false ) )
				return false;

			if ( from == null || item == null || Deleted || Backpack == null || from.Backpack == null )
				return false;

			if ( !IsItemForProfession( item ) )
			{
				SayTo( from, String.Format( "Я {0}, мне не интересен этот товар. Обратитесь к другому мастеру!", ProfessionName ) );
				return false;
			}

			Hashtable sellItems = GetSellItems();

			if ( sellItems != null && sellItems.Count >= MaxItemsOnSale )
			{
				SayTo( from, "Моя лавка переполнена, приходи позже!" );
				return false;
			}

			int payoutGold = EvaluateItemWorth( item );

			if ( !Backpack.TryDropItem( from, item, false ) )
				return false;

			Gold payout = payoutGold > 0 ? new Gold( payoutGold ) : null;

			if ( payout != null && !from.AddToBackpack( payout ) )
			{
				payout.Delete();
				from.Backpack.DropItem( item );
				SayTo( from, "Освободите место в рюкзаке для оплаты." );
				return false;
			}

			SayTo( from, String.Format( "Отличная работа! Я забираю это за {0} золотых.", payoutGold ) );
			PlaySound( 0x2E6 );

			AddItemToSale( sellItems, item, payoutGold * 3, String.Format( "[Куплено у мастера {0}]", from.Name ) );
			return true;
		}

		private void TrySpeculatePlayerVendors( Hashtable botSellItems )
		{
			if ( SellItemsField == null )
				return;

			List<PlayerVendor> vendors = new List<PlayerVendor>();

			foreach ( Mobile m in World.Mobiles.Values )
			{
				PlayerVendor pv = m as PlayerVendor;

				if ( pv != null && pv.Backpack != null && !pv.Deleted && pv.Map == Map && pv != this )
					vendors.Add( pv );
			}

			if ( vendors.Count == 0 )
				return;

			PlayerVendor targetVendor = vendors[Utility.Random( vendors.Count )];
			Hashtable playerSellItems = SellItemsField.GetValue( targetVendor ) as Hashtable;

			if ( playerSellItems == null || playerSellItems.Count == 0 )
				return;

			List<Item> validItems = new List<Item>();

			foreach ( DictionaryEntry de in playerSellItems )
			{
				Item it = de.Key as Item;

				if ( it != null && !it.Deleted && IsItemForProfession( it ) )
					validItems.Add( it );
			}

			if ( validItems.Count == 0 )
				return;

			Item itemToBuy = validItems[Utility.Random( validItems.Count )];
			VendorItem playerVi = playerSellItems[itemToBuy] as VendorItem;

			if ( playerVi == null || playerVi.Price <= 0 )
				return;

			int targetPrice = playerVi.Price;

			if ( targetPrice <= EvaluateItemWorth( itemToBuy ) * 2.5 && HoldGold >= targetPrice )
			{
				HoldGold -= targetPrice;

				if ( targetVendor is BaseMerchantBot )
				{
					targetVendor.HoldGold += targetPrice;
				}
				else if ( targetVendor.Owner != null )
				{
					Container bank = targetVendor.Owner.BankBox;

					if ( bank != null )
						bank.DropItem( new Gold( targetPrice ) );

					targetVendor.Owner.SendMessage( 0x58, String.Format( "[Рынок]: {0} {1} выкупил ваш товар '{2}' за {3} gp!", Title, Name, itemToBuy.Name, targetPrice ) );
				}

				playerVi.Invalidate();
				playerSellItems.Remove( itemToBuy );
				Backpack.DropItem( itemToBuy );
				AddItemToSale( botSellItems, itemToBuy, (int)( targetPrice * 1.5 ), "[Перекуплено на рынке]" );
				targetVendor.InvalidateProperties();
			}
		}

		protected void AddItemToSale( Hashtable sellItems, Item item, int price, string fallbackDesc )
		{
			if ( item == null || sellItems == null )
				return;

			if ( String.IsNullOrEmpty( item.Name ) )
				item.Name = !String.IsNullOrEmpty( item.ItemData.Name ) ? item.ItemData.Name : item.GetType().Name;

			if ( item.Parent != Backpack )
				Backpack.DropItem( item );

			VendorItem previous = sellItems[item] as VendorItem;

			if ( previous != null )
				previous.Invalidate();

			string desc = GetItemDescription( item );

			if ( String.IsNullOrEmpty( desc ) )
				desc = fallbackDesc;

			sellItems[item] = new VendorItem( item, price, desc, DateTime.Now );
			item.InvalidateProperties();
			InvalidateProperties();
		}

		protected virtual int EvaluateItemWorth( Item item )
		{
			if ( item == null )
				return 0;

			int worth = (int)( item.Weight * 50 ) + 250;
			BaseWeapon weapon = item as BaseWeapon;

			if ( weapon != null && weapon.Quality == WeaponQuality.Exceptional )
				worth += 1500;

			BaseArmor armor = item as BaseArmor;

			if ( armor != null && armor.Quality == ArmorQuality.Exceptional )
				worth += 1500;

			if ( item is BaseContainer )
				worth += 2000;

			return Math.Max( 300, Math.Min( 45000, worth ) );
		}

		private static string GetItemDescription( Item item )
		{
			BaseWeapon weapon = item as BaseWeapon;

			if ( weapon != null )
				return String.Format( "Урон: {0}-{1}, Скорость: {2}", weapon.MinDamage, weapon.MaxDamage, weapon.Speed );

			BaseArmor armor = item as BaseArmor;

			if ( armor != null )
				return String.Format( "Броня: {0}", armor.ArmorRating );

			if ( item is BaseContainer )
				return "Контейнер / Мебель";

			return null;
		}

		protected void ApplyTierMagicAttributes( Item item )
		{
			int minProps = Tier;
			int maxProps = Math.Min( 5, Tier + 1 );

			BaseWeapon weapon = item as BaseWeapon;

			if ( weapon != null )
			{
				weapon.Quality = WeaponQuality.Exceptional;
				BaseRunicTool.ApplyAttributesTo( weapon, Utility.RandomMinMax( minProps, maxProps ) );

				if ( Tier >= 2 )
				{
					int level = Math.Min( 5, Tier - 1 );
					weapon.DamageLevel = (WeaponDamageLevel)level;
					weapon.AccuracyLevel = (WeaponAccuracyLevel)level;
					weapon.DurabilityLevel = (WeaponDurabilityLevel)level;

					if ( weapon.Slayer == SlayerName.None )
						weapon.Slayer = BaseRunicTool.GetRandomSlayer();
				}

				return;
			}

			BaseArmor armor = item as BaseArmor;

			if ( armor != null )
			{
				armor.Quality = ArmorQuality.Exceptional;
				BaseRunicTool.ApplyAttributesTo( armor, Utility.RandomMinMax( minProps, maxProps ) );

				if ( Tier >= 2 )
				{
					int level = Math.Min( 5, Tier - 1 );
					armor.ProtectionLevel = (ArmorProtectionLevel)level;
					armor.Durability = (ArmorDurabilityLevel)level;
				}

				return;
			}

			BaseClothing clothing = item as BaseClothing;

			if ( clothing != null )
				clothing.Quality = ClothingQuality.Exceptional;
		}

		protected int GetTierPriceMultiplier()
		{
			switch ( Tier )
			{
				case 2: return 3;
				case 3: return 8;
				case 4: return 20;
				default: return 1;
			}
		}

		public BaseMerchantBot( Serial serial ) : base( serial )
		{
		}

		public override void OnAfterSpawn()
		{
			base.OnAfterSpawn();
			StartMarketTimer();
			ProcessMarketCycle();
		}

		private void StartMarketTimer()
		{
			if ( Deleted || m_MarketTimerStarted )
				return;

			m_MarketTimerStarted = true;
			m_MarketTimer = Timer.DelayCall( TimeSpan.FromSeconds( 5.0 ), UpdateInterval, new TimerCallback( ProcessMarketCycle ) );
		}

		public override void OnDelete()
		{
			if ( m_MarketTimer != null )
				m_MarketTimer.Stop();

			base.OnDelete();
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );
			writer.Write( (int)0 );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );
			reader.ReadInt();

			int minGold = 500000 * Tier;

			if ( HoldGold < minGold )
				HoldGold = minGold;

			Timer.DelayCall( TimeSpan.FromSeconds( 5.0 ), new TimerCallback( StartMarketTimer ) );
		}
	}
}
