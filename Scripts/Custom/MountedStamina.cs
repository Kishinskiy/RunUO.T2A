using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using Server;
using Server.Commands;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom
{
	internal static class MountedStaminaConfig
	{
		private static Dictionary<string, string> m_Values;

		private static void EnsureLoaded()
		{
			if( m_Values != null )
				return;

			m_Values = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );

			try
			{
				string path = Path.Combine( Core.BaseDirectory, "Config/MountedStamina.cfg" );

				if( !File.Exists( path ) )
					return;

				using( StreamReader reader = new StreamReader( path ) )
				{
					string line;

					while( ( line = reader.ReadLine() ) != null )
					{
						line = line.Trim();

						if( line.Length == 0 || line.StartsWith( "#" ) )
							continue;

						int eq = line.IndexOf( '=' );

						if( eq <= 0 )
							continue;

						string key = line.Substring( 0, eq ).Trim();
						string value = line.Substring( eq + 1 ).Trim();

						int comment = value.IndexOf( '#' );

						if( comment >= 0 )
							value = value.Substring( 0, comment ).Trim();

						m_Values[key] = value;
					}
				}
			}
			catch
			{
			}
		}

		private static bool TryGetValue( string key, out string value )
		{
			if( m_Values.TryGetValue( key, out value ) )
				return true;

			int dot = key.LastIndexOf( '.' );

			if( dot >= 0 && dot + 1 < key.Length )
			{
				string shortKey = key.Substring( dot + 1 );

				if( m_Values.TryGetValue( shortKey, out value ) )
					return true;
			}

			value = null;
			return false;
		}

		public static bool Get( string key, bool defaultValue )
		{
			EnsureLoaded();

			string value;

			if( TryGetValue( key, out value ) )
			{
				bool parsed;

				if( Boolean.TryParse( value, out parsed ) )
					return parsed;
			}

			return defaultValue;
		}

		public static int Get( string key, int defaultValue )
		{
			EnsureLoaded();

			string value;

			if( TryGetValue( key, out value ) )
			{
				int parsed;

				if( Int32.TryParse( value, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed ) )
					return parsed;
			}

			return defaultValue;
		}

		public static double Get( string key, double defaultValue )
		{
			EnsureLoaded();

			string value;

			if( TryGetValue( key, out value ) )
			{
				double parsed;

				if( Double.TryParse( value, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed ) )
					return parsed;
			}

			return defaultValue;
		}
	}

	public static class MountedStamina
	{
		private class StaminaState
		{
			public int MountSerial;
			public int Bonus;
			public int RemainingBonus;
			public bool StaminaGranted;
		}

		private static readonly ConditionalWeakTable<PlayerMobile, StaminaState> m_States = new ConditionalWeakTable<PlayerMobile, StaminaState>();
		private static bool m_InternalChange;

		private static void SetInternalStam( PlayerMobile rider, int value )
		{
			bool old = m_InternalChange;
			m_InternalChange = true;

			try
			{
				rider.Stam = value;
			}
			finally
			{
				m_InternalChange = old;
			}
		}

		private static int EstimateRemainingBonus( PlayerMobile rider, int bonus )
		{
			int value = rider.Stam - rider.Dex;

			if( value < 0 )
				value = 0;
			else if( value > bonus )
				value = bonus;

			return value;
		}

		public static bool Enabled
		{
			get { return MountedStaminaConfig.Get( "MountedStamina.Enabled", true ); }
		}

		public static double MountStaminaShare
		{
			get
			{
				double value = MountedStaminaConfig.Get( "MountedStamina.MountStaminaShare", 1.0 );

				if( Double.IsNaN( value ) || Double.IsInfinity( value ) || value < 0.0 )
					return 1.0;

				if( value > 5.0 )
					value = 5.0;

				return value;
			}
		}

		public static int EtherealStamina
		{
			get { return Math.Max( 0, MountedStaminaConfig.Get( "MountedStamina.EtherealStamina", 70 ) ); }
		}

		public static int DefaultMountStamina
		{
			get { return Math.Max( 0, MountedStaminaConfig.Get( "MountedStamina.DefaultMountStamina", 0 ) ); }
		}

		public static double FreeWeight
		{
			get { return Math.Max( 0.0, MountedStaminaConfig.Get( "MountedStamina.FreeWeight", 50.0 ) ); }
		}

		public static double HeavyWeight
		{
			get { return Math.Max( 0.0, MountedStaminaConfig.Get( "MountedStamina.HeavyWeight", 150.0 ) ); }
		}

		public static double MinWeightFactor
		{
			get
			{
				double value = MountedStaminaConfig.Get( "MountedStamina.MinWeightFactor", 0.25 );

				if( Double.IsNaN( value ) || Double.IsInfinity( value ) || value < 0.0 )
					return 0.0;

				if( value > 1.0 )
					value = 1.0;

				return value;
			}
		}

		public static bool AddCarryWeight
		{
			get { return MountedStaminaConfig.Get( "MountedStamina.AddCarryWeight", true ); }
		}

		public static double CarryWeightBase
		{
			get { return Math.Max( 0.0, MountedStaminaConfig.Get( "MountedStamina.CarryWeightBase", 40.0 ) ); }
		}

		public static double CarryWeightPerStrength
		{
			get { return Math.Max( 0.0, MountedStaminaConfig.Get( "MountedStamina.CarryWeightPerStrength", 3.5 ) ); }
		}

		public static int EtherealCarryWeight
		{
			get { return Math.Max( 0, MountedStaminaConfig.Get( "MountedStamina.EtherealCarryWeight", 150 ) ); }
		}

		public static int DefaultCarryWeight
		{
			get { return Math.Max( 0, MountedStaminaConfig.Get( "MountedStamina.DefaultCarryWeight", 0 ) ); }
		}

		public static void Initialize()
		{
			CommandSystem.Register( "MountStamina", AccessLevel.Player, new CommandEventHandler( MountStamina_OnCommand ) );
			EventSink.Login += new LoginEventHandler( OnLogin );
		}

		private static void OnLogin( LoginEventArgs e )
		{
			PlayerMobile pm = e.Mobile as PlayerMobile;

			if( pm == null )
				return;

			if( !Enabled )
			{
				ClearBonus( pm );
				return;
			}

			if( pm.Mounted )
				EnsureState( pm, false );
			else
				ClearBonus( pm );
		}

		public static int GetMountStamina( IMount mount )
		{
			BaseCreature creature = mount as BaseCreature;

			if( creature != null && !creature.Deleted )
				return Math.Max( 0, creature.StamMax );

			if( mount is EtherealMount )
				return EtherealStamina;

			return DefaultMountStamina;
		}

		public static int GetMountCarryWeight( IMount mount )
		{
			if( mount == null )
				return 0;

			if( mount is EtherealMount )
				return Math.Min( 65000, EtherealCarryWeight );

			Mobile mob = mount as Mobile;

			if( mob != null && !mob.Deleted )
			{
				int native = mob.MaxWeight;

				if( native > 0 && native < 100000 )
					return Math.Min( 65000, native );

				double value = CarryWeightBase + ( CarryWeightPerStrength * mob.Str );
				int result = (int)Math.Floor( value );

				if( result < 0 )
					result = 0;
				else if( result > 65000 )
					result = 65000;

				return result;
			}

			return Math.Min( 65000, DefaultCarryWeight );
		}

		public static int GetCarryWeightBonus( PlayerMobile rider )
		{
			if( rider == null || rider.Deleted || !Enabled || !AddCarryWeight )
				return 0;

			IMount mount = rider.Mount;

			if( mount == null )
				return 0;

			return GetMountCarryWeight( mount );
		}

		public static double GetWeightFactor( PlayerMobile rider )
		{
			if( rider == null )
				return 1.0;

			double free = FreeWeight;
			double heavy = HeavyWeight;

			if( heavy <= free )
				heavy = free + 100.0;

			double minFactor = MinWeightFactor;
			double weight = Mobile.BodyWeight + rider.TotalWeight;

			if( weight <= free )
				return 1.0;

			if( weight >= heavy )
				return minFactor;

			double ratio = ( weight - free ) / ( heavy - free );
			return 1.0 - ( ( 1.0 - minFactor ) * ratio );
		}

		private static int GetMountSerial( IMount mount )
		{
			Mobile mob = mount as Mobile;

			if( mob != null )
				return mob.Serial.Value;

			Item item = mount as Item;

			if( item != null )
				return item.Serial.Value;

			return 0;
		}

		private static int CalculateBonus( PlayerMobile rider, IMount mount )
		{
			if( rider == null || mount == null )
				return 0;

			int mountStamina = GetMountStamina( mount );

			if( mountStamina <= 0 )
				return 0;

			double value = mountStamina * MountStaminaShare * GetWeightFactor( rider );
			int bonus = (int)Math.Floor( value );

			if( bonus < 0 )
				bonus = 0;
			else if( bonus > 65000 )
				bonus = 65000;

			return bonus;
		}

		public static int GetBonus( PlayerMobile rider )
		{
			if( rider == null || rider.Deleted || !Enabled )
				return 0;

			StaminaState state;

			if( m_States.TryGetValue( rider, out state ) )
				return state.Bonus;

			if( !rider.Mounted )
				return 0;

			try
			{
				IMount mount = rider.Mount;

				if( mount == null )
					return 0;

				state = new StaminaState();
				state.MountSerial = GetMountSerial( mount );
				state.Bonus = CalculateBonus( rider, mount );
				state.RemainingBonus = EstimateRemainingBonus( rider, state.Bonus );
				state.StaminaGranted = false;
				m_States.Add( rider, state );
				return state.Bonus;
			}
			catch
			{
				return 0;
			}
		}

		private static StaminaState EnsureState( PlayerMobile rider, bool grantStamina )
		{
			if( rider == null || rider.Deleted || !Enabled )
				return null;

			IMount mount = rider.Mount;

			if( mount == null )
			{
				ClearBonus( rider );
				return null;
			}

			int mountSerial = GetMountSerial( mount );
			StaminaState state;

			if( m_States.TryGetValue( rider, out state ) )
			{
				if( state.MountSerial != mountSerial )
				{
					ClearBonus( rider );
					state = null;
				}
			}

			if( state == null )
			{
				state = new StaminaState();
				state.MountSerial = mountSerial;
				state.Bonus = CalculateBonus( rider, mount );
				state.RemainingBonus = EstimateRemainingBonus( rider, state.Bonus );
				state.StaminaGranted = false;
				m_States.Add( rider, state );
			}
			else
			{
				state.Bonus = CalculateBonus( rider, mount );
			}

			if( grantStamina )
			{
				int oldStam = rider.Stam;
				int target = oldStam + state.Bonus;
				int max = rider.Dex + state.Bonus;

				state.StaminaGranted = true;
				state.RemainingBonus = state.Bonus;

				if( state.Bonus > 0 && target > oldStam )
				{
					if( target > max )
						target = max;

					SetInternalStam( rider, target );
				}
				else
				{
					rider.Delta( MobileDelta.Stam | MobileDelta.Weight );
				}
			}
			else if( rider.Stam > rider.StamMax )
			{
				SetInternalStam( rider, rider.StamMax );
			}
			else
			{
				rider.Delta( MobileDelta.Stam | MobileDelta.Weight );
			}

			return state;
		}

		public static void OnMounted( Mobile rider, IMount mount )
		{
			PlayerMobile pm = rider as PlayerMobile;

			if( pm == null || mount == null || !Enabled )
				return;

			int mountSerial = GetMountSerial( mount );
			StaminaState state;

			if( m_States.TryGetValue( pm, out state ) )
			{
				if( state.MountSerial == mountSerial && state.StaminaGranted )
					return;

				if( state.MountSerial != mountSerial )
					ClearBonus( pm );
			}

			state = EnsureState( pm, true );

			if( state != null && state.Bonus > 0 )
				pm.Delta( MobileDelta.Stam | MobileDelta.Weight );
		}

		public static void OnDismounted( Mobile rider )
		{
			PlayerMobile pm = rider as PlayerMobile;

			if( pm == null )
				return;

			ClearBonus( pm );
		}

		public static void OnMountItemRemoved( Mobile rider )
		{
			PlayerMobile pm = rider as PlayerMobile;

			if( pm == null )
				return;

			StaminaState state;

			if( m_States.TryGetValue( pm, out state ) && state.Bonus > 0 )
				ClearBonus( pm );
		}

		private static void ClearBonus( PlayerMobile rider )
		{
			if( rider == null )
				return;

			StaminaState state;
			int remaining = 0;

			if( m_States.TryGetValue( rider, out state ) )
			{
				m_States.Remove( rider );
				remaining = state.RemainingBonus;
				state.Bonus = 0;
				state.RemainingBonus = 0;
			}

			int target = rider.Stam - remaining;
			int baseMax = rider.Dex;

			if( target < 0 )
				target = 0;
			if( target > baseMax )
				target = baseMax;

			if( target != rider.Stam )
				SetInternalStam( rider, target );

			rider.Delta( MobileDelta.Stam | MobileDelta.Weight );
		}

		public static void OnStamChanged( PlayerMobile rider, int oldValue )
		{
			if( rider == null || m_InternalChange || !Enabled )
				return;

			StaminaState state;

			if( !m_States.TryGetValue( rider, out state ) )
				return;

			int current = rider.Stam;

			if( current < oldValue )
			{
				int loss = oldValue - current;

				if( state.RemainingBonus > 0 )
				{
					state.RemainingBonus -= loss;

					if( state.RemainingBonus < 0 )
						state.RemainingBonus = 0;
				}
			}
			else if( current > oldValue )
			{
				if( state.RemainingBonus > current )
					state.RemainingBonus = current;
			}
		}

		public static void Refresh( Mobile rider )
		{
			PlayerMobile pm = rider as PlayerMobile;

			if( pm == null )
				return;

			if( !Enabled )
			{
				ClearBonus( pm );
				return;
			}

			StaminaState state;

			if( !m_States.TryGetValue( pm, out state ) )
				return;

			IMount mount = pm.Mount;

			if( mount == null || GetMountSerial( mount ) != state.MountSerial )
			{
				ClearBonus( pm );
				return;
			}

			int oldBonus = state.Bonus;
			int newBonus = CalculateBonus( pm, mount );

			if( newBonus == oldBonus )
				return;

			int baseMax = pm.Dex;
			int oldMax = baseMax + oldBonus;
			bool wasFull = state.StaminaGranted && pm.Stam >= oldMax;

			state.Bonus = newBonus;

			int newMax = baseMax + newBonus;

			if( newBonus < oldBonus )
			{
				if( state.RemainingBonus > newBonus )
					state.RemainingBonus = newBonus;

				if( pm.Stam > newMax )
					SetInternalStam( pm, newMax );

				pm.Delta( MobileDelta.Stam | MobileDelta.Weight );
			}
			else if( wasFull )
			{
				state.RemainingBonus += newBonus - oldBonus;

				if( state.RemainingBonus > newBonus )
					state.RemainingBonus = newBonus;

				SetInternalStam( pm, newMax );
			}
			else
			{
				pm.Delta( MobileDelta.Stam | MobileDelta.Weight );
			}
		}

		private static void MountStamina_OnCommand( CommandEventArgs e )
		{
			PlayerMobile pm = e.Mobile as PlayerMobile;

			if( pm == null )
				return;

			if( !Enabled )
			{
				pm.SendMessage( 0x22, "Система выносливости маунта отключена." );
				return;
			}

			IMount mount = pm.Mount;

			int currentWeight = Mobile.BodyWeight + pm.TotalWeight;

			if( mount == null )
			{
				pm.SendMessage( 0x22, String.Format( "Вы не верхом. Выносливость: {0}/{1}, вес: {2}/{3}.", pm.Stam, pm.StamMax, currentWeight, pm.MaxWeight ) );
				return;
			}

			int mountStamina = GetMountStamina( mount );
			double factor = GetWeightFactor( pm );

			pm.SendMessage( 0x35, String.Format(
				"Маунт: выносливость {0}, вес всадника {1}, коэффициент {2:0.00}, бонус +{3}, переносимый вес +{4}. Выносливость: {5}/{6}, вес: {7}/{8}.",
				mountStamina, currentWeight, factor, GetBonus( pm ), GetMountCarryWeight( mount ), pm.Stam, pm.StamMax, currentWeight, pm.MaxWeight ) );
		}
	}
}
