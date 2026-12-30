using System;
using Server.Events;
using Server.Items;

namespace Server.Misc
{
    public class WinterGiftGiver2004 : GiftGiver
	{
		public static void Initialize()
		{
			GiftGiving.Register( new WinterGiftGiver2004() );
		}

		public override DateTime Start
		{
			get
			{
				DateTime start, end;
				HolidayEventScheduler.GetSeasonBoundsOrNext( HolidayEventType.Christmas, DateTime.Now, out start, out end );
				return start;
			}
		}

		public override DateTime Finish
		{
			get
			{
				DateTime start, end;
				HolidayEventScheduler.GetSeasonBoundsOrNext( HolidayEventType.Christmas, DateTime.Now, out start, out end );
				return end;
			}
		}

		public override bool IsActive( DateTime now )
		{
			return HolidayEventScheduler.IsActive( HolidayEventType.Christmas, now );
		}

		public override DateTime GetWindowStart( DateTime now )
		{
			DateTime start, end;
			HolidayEventScheduler.GetSeasonBoundsOrNext( HolidayEventType.Christmas, now, out start, out end );
			return start;
		}

		public override void GiveGift( Mobile mob )
		{
			GiftBox box = new GiftBox();

			box.DropItem( new MistletoeDeed() );
			box.DropItem( new PileOfGlacialSnow() );
			box.DropItem( new LightOfTheWinterSolstice() );

			int random = Utility.Random( 100 );

			if ( random < 60 )
				box.DropItem( new DecorativeTopiary() );
			else if ( random < 84 )
				box.DropItem( new FestiveCactus() );
			else
				box.DropItem( new SnowyTree() );

			switch ( GiveGift( mob, box ) )
			{
				case GiftResult.Backpack:
					mob.SendMessage( 0x482, "Happy Holidays from the team!  Gift items have been placed in your backpack." );
					break;
				case GiftResult.BankBox:
					mob.SendMessage( 0x482, "Happy Holidays from the team!  Gift items have been placed in your bank box." );
					break;
			}
		}
	}
}