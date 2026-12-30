using System;
using Server.Network;

namespace Server.Misc
{
    public class FoodDecayTimer : Timer
	{
		private static readonly string[] HungerMessages = new string[]
		{
			"Я хочу есть...",
			"Я умираю от голода...",
			"Мне срочно нужна еда..."
		};

		private static readonly string[] ThirstMessages = new string[]
		{
			"Я хочу пить...",
			"Меня мучает жажда...",
			"Мне срочно нужна вода..."
		};

		private static readonly string[] BothMessages = new string[]
		{
			"Я хочу есть и пить...",
			"Мне срочно нужны еда и вода..."
		};

		public static void Initialize()
		{
			new FoodDecayTimer().Start();
			new HungerThirstReminderTimer( NextReminderDelay() ).Start();
		}

		private static TimeSpan NextReminderDelay()
		{
			return TimeSpan.FromSeconds( Utility.Random( 120, 61 ) );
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
			}
		}

		public static void SendHungerThirstReminders()
		{
			foreach ( NetState state in NetState.Instances )
			{
				Mobile m = state.Mobile;

				if ( m == null || m.Deleted || !m.Alive )
					continue;

				bool hungry = m.Hunger <= 0;
				bool thirsty = m.Thirst <= 0;

				if ( hungry && thirsty )
					m.Say( BothMessages[Utility.Random( BothMessages.Length )] );
				else if ( hungry )
					m.Say( HungerMessages[Utility.Random( HungerMessages.Length )] );
				else if ( thirsty )
					m.Say( ThirstMessages[Utility.Random( ThirstMessages.Length )] );
			}
		}

		private class HungerThirstReminderTimer : Timer
		{
			public HungerThirstReminderTimer( TimeSpan delay ) : base( delay )
			{
				Priority = TimerPriority.OneMinute;
			}

			protected override void OnTick()
			{
				SendHungerThirstReminders();
				new HungerThirstReminderTimer( NextReminderDelay() ).Start();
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