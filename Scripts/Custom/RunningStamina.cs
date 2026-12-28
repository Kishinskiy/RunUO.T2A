using System;
using System.Runtime.CompilerServices;
using Server;

namespace Server.Custom
{
	public class RunningStamina
	{
		// Сколько шагов бега пешком до потери 1 единицы стамины.
		// При обычной скорости бега (~0.2 сек/шаг) 15 шагов — это примерно 3 секунды.
		private const int StepsPerStaminaLoss = 15;

		private class RunningState
		{
			public int Steps;
		}

		private static readonly ConditionalWeakTable<Mobile, RunningState> m_States = new ConditionalWeakTable<Mobile, RunningState>();

		public static void Initialize()
		{
			EventSink.Movement += new MovementEventHandler( EventSink_Movement );
		}

		private static void EventSink_Movement( MovementEventArgs e )
		{
			Mobile from = e.Mobile;

			if ( from == null || e.Blocked )
				return;

			if ( !from.Player || !from.Alive )
				return;

			if ( from.AccessLevel >= AccessLevel.GameMaster )
				return;

			// На верховых животных стамину расходует сам маунт (BaseMount.OnRunningStep).
			if ( from.Mounted )
				return;

			if ( (e.Direction & Direction.Running) == 0 )
				return;

			RunningState state;
			if ( !m_States.TryGetValue( from, out state ) )
			{
				state = new RunningState();
				m_States.Add( from, state );
			}

			if ( ++state.Steps < StepsPerStaminaLoss )
				return;

			state.Steps = 0;

			if ( from.Stam > 0 )
				from.Stam--;
		}
	}
}
