using System;
using Server.Events;
using Server.Items;

namespace Server.Events.Halloween
{
    class HolidaySettings
	{
		public static DateTime StartHalloween
		{
			get
			{
				DateTime start, end;
				HolidayEventScheduler.GetSeasonBoundsOrNext( HolidayEventType.Halloween, DateTime.Now, out start, out end );
				return start;
			}
		}

		public static DateTime FinishHalloween
		{
			get
			{
				DateTime start, end;
				HolidayEventScheduler.GetSeasonBoundsOrNext( HolidayEventType.Halloween, DateTime.Now, out start, out end );
				return end.AddTicks( -1 );
			}
		}

		public static Item RandomGMBeggerItem { get { return ( Item )Activator.CreateInstance( m_GMBeggarTreats[ Utility.Random( m_GMBeggarTreats.Length ) ] ); } }
		public static Item RandomTreat { get { return (Item)Activator.CreateInstance ( m_Treats[ Utility.Random( m_Treats.Length ) ]) ; } }

		private static Type[] m_GMBeggarTreats =
		{
				  typeof( CreepyCake ),
				  typeof( PumpkinPizza ),
				  typeof( GrimWarning ),
				  typeof( HarvestWine ),
				  typeof( MurkyMilk ),
				  typeof( MrPlainsCookies ),
				  typeof( SkullsOnPike ),
				  typeof( ChairInAGhostCostume ),
				  typeof( ExcellentIronMaiden ),
				  typeof( HalloweenGuillotine ),
				  typeof( ColoredSmallWebs )
		};

		private static Type[] m_Treats =
		{
				  typeof( Lollipops ),
				  typeof( WrappedCandy ),
				  typeof( JellyBeans ),
				  typeof( Taffy ),
				  typeof( NougatSwirl )
		};
	}
}
