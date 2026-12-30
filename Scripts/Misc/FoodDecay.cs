using System;
using Server.Network;

namespace Server.Misc
{
    public class FoodDecayTimer : Timer
	{
		private const string ThirstOverheadMessage = "*coughs*";
		private const string HungerOverheadMessage = "I am hungry.";

		public static void Initialize()
		{
			new FoodDecayTimer().Start();
		}

		public FoodDecayTimer() : base( TimeSpan.FromMinutes( 5 ), TimeSpan.FromMinutes( 5 ) )
		{
			Priority = TimerPriority.OneMinute;
		}

		protected override void OnTick()
		{
			FoodDecay();			
		}

		public static void FoodDecay()
		{
			foreach ( NetState state in NetState.Instances )
			{
				Mobile m = state.Mobile;

				HungerDecay( m );
				ThirstDecay( m );

				if ( m == null || !m.Alive )
					continue;

				if ( m.Thirst <= 0 )
					m.PublicOverheadMessage( MessageType.Regular, 0x3B2, true, ThirstOverheadMessage );

				if ( m.Hunger <= 0 )
					m.PublicOverheadMessage( MessageType.Regular, 0x3B2, true, HungerOverheadMessage );
			}
		}

		// При нулевой жажде голод падает быстрее (в 2 раза).
		private const int ThirstHungerDecayMultiplier = 2;

		public static void HungerDecay( Mobile m )
		{
			if ( m == null || m.Hunger < 1 )
				return;

			int loss = ( m.Thirst <= 0 ? ThirstHungerDecayMultiplier : 1 );

			m.Hunger -= loss;
			if ( m.Hunger < 0 )
				m.Hunger = 0;
		}

		public static void ThirstDecay( Mobile m )
		{
			if( m == null || m.Thirst < 1 )
				return;

			int loss = 1;

			if( Server.Custom.Seasons.SeasonSystem.IsHot( m ) )
			{
				double multiplier = Server.Custom.Seasons.SeasonSystem.HeatThirstDecayMultiplier;
				loss = Math.Max( 1, (int)Math.Round( multiplier ) );
			}

			m.Thirst = Math.Max( 0, m.Thirst - loss );
		}
	}
}