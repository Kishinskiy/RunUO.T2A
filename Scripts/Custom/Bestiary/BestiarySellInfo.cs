using System;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.Bestiary
{
	public class BestiarySellInfo : GenericSellInfo
	{
		public BestiarySellInfo()
		{
			Add( typeof( BestiaryBook ), 100 );
			Add( typeof( BestiaryResearchScroll ), 5 );
		}

		public override int GetSellPriceFor( Item item )
		{
			BestiaryBook book = item as BestiaryBook;

			if( book != null )
			{
				double basePrice = Math.Max( 0.0, BestiaryConfig.Get( "Bestiary.BookSellBasePrice", 25 ) );
				double perBonus = Math.Max( 0.0, BestiaryConfig.Get( "Bestiary.BookSellPricePerBonus", 10.0 ) );
				double bonus = Math.Max( 0.0, book.KnowledgeBonus );
				int price = (int)Math.Floor( basePrice + ( bonus * perBonus ) );

				return Math.Max( 1, price );
			}

			BestiaryResearchScroll scroll = item as BestiaryResearchScroll;

			if( scroll != null )
			{
				double value = BestiaryConfig.Get( "Bestiary.ResearchScrollSellPrice", 5.0 );
				return Math.Max( 1, (int)Math.Floor( value ) );
			}

			return base.GetSellPriceFor( item );
		}

		public override bool IsSellable( Item item )
		{
			if( item == null || item.Deleted || item.Nontransferable )
				return false;

			if( item is BestiaryBook || item is BestiaryResearchScroll )
				return item.Movable;

			return base.IsSellable( item );
		}

		public override bool IsResellable( Item item )
		{
			if( item is BestiaryBook || item is BestiaryResearchScroll )
				return false;

			return base.IsResellable( item );
		}
	}
}
