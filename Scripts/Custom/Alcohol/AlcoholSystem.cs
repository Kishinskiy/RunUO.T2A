using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Server;
using Server.Commands;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.Alcohol
{
	internal static class AlcoholConfig
	{
		private static Dictionary<string, string> m_Values;

		private static void EnsureLoaded()
		{
			if( m_Values != null )
				return;

			m_Values = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );

			try
			{
				string path = Path.Combine( Core.BaseDirectory, "Config/Alcohol.cfg" );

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

				if( bool.TryParse( value, out parsed ) )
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

	public static class AlcoholSystem
	{
		private static RegenRateHandler m_PreviousStamRegen;
		private static RegenRateHandler m_PreviousManaRegen;

		public static bool Enabled
		{
			get { return AlcoholConfig.Get( "Alcohol.Enabled", true ); }
		}

		public static int MaxBAC
		{
			get
			{
				int value = AlcoholConfig.Get( "Alcohol.MaxBAC", 60 );

				if( value < 1 )
					value = 60;

				return value;
			}
		}

		public static int TickSeconds
		{
			get
			{
				int value = AlcoholConfig.Get( "Alcohol.TickSeconds", 5 );

				if( value < 1 )
					value = 5;

				return value;
			}
		}

		public static int SoberChancePercent
		{
			get
			{
				int value = AlcoholConfig.Get( "Alcohol.SoberChancePercent", 10 );

				if( value < 0 )
					value = 0;
				else if( value > 100 )
					value = 100;

				return value;
			}
		}

		public static int ManaDrainPerTick
		{
			get
			{
				int value = AlcoholConfig.Get( "Alcohol.ManaDrainPerTick", 0 );

				return value < 0 ? 0 : value;
			}
		}

		public static int StaminaDrainPerTick
		{
			get
			{
				int value = AlcoholConfig.Get( "Alcohol.StaminaDrainPerTick", 0 );

				return value < 0 ? 0 : value;
			}
		}

		public static double MaxManaRegenPenalty
		{
			get
			{
				double value = AlcoholConfig.Get( "Alcohol.MaxManaRegenPenalty", 1.0 );

				if( value < 0.0 || Double.IsNaN( value ) || Double.IsInfinity( value ) )
					value = 0.0;

				return value;
			}
		}

		public static double MaxStaminaRegenPenalty
		{
			get
			{
				double value = AlcoholConfig.Get( "Alcohol.MaxStaminaRegenPenalty", 1.0 );

				if( value < 0.0 || Double.IsNaN( value ) || Double.IsInfinity( value ) )
					value = 0.0;

				return value;
			}
		}

		public static void Initialize()
		{
			CommandSystem.Register( "Alcohol", AccessLevel.Player, new CommandEventHandler( Alcohol_OnCommand ) );
			CommandSystem.Register( "SetAlcohol", AccessLevel.GameMaster, new CommandEventHandler( SetAlcohol_OnCommand ) );
		}

		// Подключаемся после RegenRates (10), SoloBalance (100) и SeasonSystem (200),
		// но до SleepSystem (250), чтобы сон всё ещё ускорял восстановление относительно штрафа от алкоголя.
		[CallPriority( 225 )]
		public static void Configure()
		{
			if( !Enabled )
				return;

			if( Mobile.StamRegenRateHandler != (RegenRateHandler)OnStamRegenRate )
			{
				if( Mobile.StamRegenRateHandler != null )
					m_PreviousStamRegen = Mobile.StamRegenRateHandler;

				Mobile.StamRegenRateHandler = OnStamRegenRate;
			}

			if( Mobile.ManaRegenRateHandler != (RegenRateHandler)OnManaRegenRate )
			{
				if( Mobile.ManaRegenRateHandler != null )
					m_PreviousManaRegen = Mobile.ManaRegenRateHandler;

				Mobile.ManaRegenRateHandler = OnManaRegenRate;
			}
		}

		private static double GetManaRegenPenalty( Mobile m )
		{
			if( !Enabled || m == null || !m.Player || m.BAC <= 0 )
				return 0.0;

			double max = MaxManaRegenPenalty;

			if( max <= 0.0 )
				return 0.0;

			double ratio = (double)m.BAC / MaxBAC;

			if( ratio > 1.0 )
				ratio = 1.0;

			return max * ratio;
		}

		private static double GetStaminaRegenPenalty( Mobile m )
		{
			if( !Enabled || m == null || !m.Player || m.BAC <= 0 )
				return 0.0;

			double max = MaxStaminaRegenPenalty;

			if( max <= 0.0 )
				return 0.0;

			double ratio = (double)m.BAC / MaxBAC;

			if( ratio > 1.0 )
				ratio = 1.0;

			return max * ratio;
		}

		private static TimeSpan ScaleRegenRate( TimeSpan original, double penalty )
		{
			if( penalty <= 0.0 || original <= TimeSpan.Zero )
				return original;

			long ticks = (long)Math.Round( original.Ticks * ( 1.0 + penalty ) );
			return ticks > 0 ? TimeSpan.FromTicks( ticks ) : original;
		}

		private static TimeSpan OnStamRegenRate( Mobile m )
		{
			TimeSpan original = m_PreviousStamRegen != null ? m_PreviousStamRegen( m ) : Mobile.DefaultStamRate;
			return ScaleRegenRate( original, GetStaminaRegenPenalty( m ) );
		}

		private static TimeSpan OnManaRegenRate( Mobile m )
		{
			TimeSpan original = m_PreviousManaRegen != null ? m_PreviousManaRegen( m ) : Mobile.DefaultManaRate;
			return ScaleRegenRate( original, GetManaRegenPenalty( m ) );
		}

		public static int GetBACAmount( BeverageType content )
		{
			if( !Enabled )
				return 0;

			switch( content )
			{
				case BeverageType.Ale: return 1;
				case BeverageType.Wine: return 2;
				case BeverageType.Cider: return 3;
				case BeverageType.Liquor: return 4;
			}

			return 0;
		}

		public static void ApplyTick( Mobile m )
		{
			if( !Enabled || m == null || m.Deleted || !m.Alive )
				return;

			int manaDrain = ManaDrainPerTick;

			if( manaDrain > 0 && m.Mana > 0 )
				m.Mana = Math.Max( 0, m.Mana - manaDrain );

			int staminaDrain = StaminaDrainPerTick;

			if( staminaDrain > 0 && m.Stam > 0 )
				m.Stam = Math.Max( 0, m.Stam - staminaDrain );
		}

		private static void Alcohol_OnCommand( CommandEventArgs e )
		{
			Mobile m = e.Mobile;

			if( m == null )
				return;

			int bac = Math.Min( m.BAC, MaxBAC );
			double manaPenalty = GetManaRegenPenalty( m ) * 100.0;
			double staminaPenalty = GetStaminaRegenPenalty( m ) * 100.0;

			m.SendMessage( 0x35, "Опьянение: {0}/{1}. Регенерация замедлена: мана +{2:F0}%, выносливость +{3:F0}%.",
				bac, MaxBAC, manaPenalty, staminaPenalty );
		}

		private static void SetAlcohol_OnCommand( CommandEventArgs e )
		{
			Mobile m = e.Mobile;

			if( m == null )
				return;

			if( e.Arguments.Length < 1 )
			{
				m.SendMessage( "Использование: [SetAlcohol <0-{0}>", MaxBAC );
				return;
			}

			int value;

			if( !Int32.TryParse( e.Arguments[0], out value ) )
			{
				m.SendMessage( 0x22, "Укажите число от 0 до {0}.", MaxBAC );
				return;
			}

			value = Math.Max( 0, Math.Min( MaxBAC, value ) );
			m.BAC = value;
			BaseBeverage.CheckHeaveTimer( m );
			m.SendMessage( 0x35, "Установлено опьянение: {0}/{1}.", value, MaxBAC );
		}
	}
}
