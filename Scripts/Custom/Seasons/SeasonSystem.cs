using System;
using System.Collections.Generic;
using System.IO;
using Server;
using Server.Commands;
using Server.Items;
using Server.Misc;
using Server.Multis;
using Server.Regions;
using Server.Network;

namespace Server.Custom.Seasons
{
	public static class SeasonSystem
	{
		public const int Spring = 0;
		public const int Summer = 1;
		public const int Autumn = 2;
		public const int Winter = 3;

		private const int StateVersion = 1;

		private static readonly string SavePath = Path.Combine( Core.BaseDirectory, "Saves/Custom/Seasons.bin" );
		private static readonly Dictionary<Serial, PlayerClimateState> m_States = new Dictionary<Serial, PlayerClimateState>();

		private static bool m_Loaded;
		private static bool m_TimersStarted;
		private static int m_Season;
		private static long m_NextChangeUtcTicks;
		private static Timer m_ChangeTimer;
		private static Timer m_EffectTimer;
		private static RegenRateHandler m_PreviousHitsRegen;
		private static RegenRateHandler m_PreviousStamRegen;

		private static readonly string[] ColdPhrases = new string[]
		{
			"Мне холодно...",
			"Брр, как холодно!",
			"Я совсем замёрз..."
		};

		private static readonly string[] HotPhrases = new string[]
		{
			"Мне жарко...",
			"Уф, какая жара...",
			"Как же жарко!"
		};

		private class PlayerClimateState
		{
			public bool Cold;
			public bool Blizzard;
			public bool FireBlocked;
			public bool Hot;
			public double ColdLevel;
			public DateTime LastColdUpdate;
			public DateTime NextColdWarning;
			public DateTime NextHeatWarning;

			public void Reset()
			{
				Cold = false;
				Blizzard = false;
				FireBlocked = false;
				Hot = false;
				ColdLevel = 0.0;
				LastColdUpdate = DateTime.UtcNow;
				NextColdWarning = DateTime.MinValue;
				NextHeatWarning = DateTime.MinValue;
			}
		}

		public static bool Enabled
		{
			get { return SeasonConfig.Get( "Seasons.Enabled", true ); }
		}

		public static TimeSpan SeasonDuration
		{
			get
			{
				double hours = SeasonConfig.Get( "Seasons.SeasonDurationHours", 168.0 );

				if( hours <= 0.0 || Double.IsNaN( hours ) || Double.IsInfinity( hours ) )
					hours = 168.0;

				return TimeSpan.FromHours( hours );
			}
		}

		private static int EffectTickSeconds
		{
			get
			{
				int seconds = SeasonConfig.Get( "Seasons.EffectTickSeconds", 10 );

				if( seconds < 1 )
					seconds = 1;
				else if( seconds > 300 )
					seconds = 300;

				return seconds;
			}
		}

		public static double HeatThirstDecayMultiplier
		{
			get
			{
				double value = SeasonConfig.Get( "Seasons.HeatThirstDecayMultiplier", 2.0 );

				if( value < 1.0 || Double.IsNaN( value ) || Double.IsInfinity( value ) )
					value = 1.0;

				return value;
			}
		}

		private static double WarmthReductionPerPoint
		{
			get
			{
				double value = SeasonConfig.Get( "Seasons.WarmthReductionPerPoint", 0.25 );

				if( value < 0.0 || value > 1.0 || Double.IsNaN( value ) || Double.IsInfinity( value ) )
					value = 0.25;

				return value;
			}
		}

		private static double ColdRegenPenalty
		{
			get
			{
				double value = SeasonConfig.Get( "Seasons.ColdRegenPenalty", 1.0 );

				if( value < 0.0 || Double.IsNaN( value ) || Double.IsInfinity( value ) )
					value = 1.0;

				return value;
			}
		}

		private static double HeatStaminaRegenPenalty
		{
			get
			{
				double value = SeasonConfig.Get( "Seasons.HeatStaminaRegenPenalty", 1.0 );

				if( value < 0.0 || Double.IsNaN( value ) || Double.IsInfinity( value ) )
					value = 1.0;

				return value;
			}
		}

		private static double ColdAccumulationPerMinute
		{
			get
			{
				double value = SeasonConfig.Get( "Seasons.ColdAccumulationPerMinute", 0.5 );

				if( value <= 0.0 || Double.IsNaN( value ) || Double.IsInfinity( value ) )
					value = 0.5;

				return value;
			}
		}

		private static double ColdRecoveryPerMinute
		{
			get
			{
				double value = SeasonConfig.Get( "Seasons.ColdRecoveryPerMinute", 1.0 );

				if( value <= 0.0 || Double.IsNaN( value ) || Double.IsInfinity( value ) )
					value = 1.0;

				return value;
			}
		}

		private static double ColdStormGainMultiplier
		{
			get
			{
				double value = SeasonConfig.Get( "Seasons.ColdStormGainMultiplier", 2.0 );

				if( value <= 0.0 || Double.IsNaN( value ) || Double.IsInfinity( value ) )
					value = 2.0;

				return value;
			}
		}

		private static double NightColdBonus
		{
			get
			{
				double value = SeasonConfig.Get( "Seasons.NightColdBonus", 0.25 );

				if( value < 0.0 || Double.IsNaN( value ) || Double.IsInfinity( value ) )
					value = 0.25;

				return value;
			}
		}

		private static double ColdNoticeThreshold
		{
			get
			{
				double value = SeasonConfig.Get( "Seasons.ColdNoticeThreshold", 0.2 );

				if( value < 0.0 || Double.IsNaN( value ) || Double.IsInfinity( value ) )
					value = 0.2;

				return value;
			}
		}

		private static double RainColdExposure
		{
			get
			{
				double value = SeasonConfig.Get( "Seasons.RainColdExposure", 0.5 );

				if( value < 0.0 || Double.IsNaN( value ) || Double.IsInfinity( value ) )
					value = 0.5;

				return value;
			}
		}

		private static double DownpourColdExposure
		{
			get
			{
				double value = SeasonConfig.Get( "Seasons.DownpourColdExposure", 0.75 );

				if( value < 0.0 || Double.IsNaN( value ) || Double.IsInfinity( value ) )
					value = 0.75;

				return value;
			}
		}

		private static int WarningIntervalSeconds
		{
			get
			{
				int seconds = SeasonConfig.Get( "Seasons.WarningIntervalSeconds", 90 );

				if( seconds < 10 )
					seconds = 10;

				return seconds;
			}
		}

		public static int CurrentSeason
		{
			get
			{
				EnsureStateLoaded();
				return m_Season;
			}
		}

		public static void Initialize()
		{
			CommandSystem.Register( "Season", AccessLevel.Player, new CommandEventHandler( Season_OnCommand ) );
			CommandSystem.Register( "SetSeason", AccessLevel.GameMaster, new CommandEventHandler( SetSeason_OnCommand ) );
			CommandSystem.Register( "NextSeason", AccessLevel.GameMaster, new CommandEventHandler( NextSeason_OnCommand ) );

			EventSink.ServerStarted += OnServerStarted;
			EventSink.WorldSave += OnWorldSave;
			EventSink.Shutdown += OnShutdown;
		}

		// Подключаемся после RegenRates (10) и SoloBalance (100), чтобы обернуть их обработчики.
		[CallPriority( 200 )]
		public static void Configure()
		{
			if( !Enabled )
				return;

			if( Mobile.HitsRegenRateHandler != (RegenRateHandler)OnHitsRegenRate )
			{
				if( Mobile.HitsRegenRateHandler != null )
					m_PreviousHitsRegen = Mobile.HitsRegenRateHandler;

				Mobile.HitsRegenRateHandler = OnHitsRegenRate;
			}

			if( Mobile.StamRegenRateHandler != (RegenRateHandler)OnStamRegenRate )
			{
				if( Mobile.StamRegenRateHandler != null )
					m_PreviousStamRegen = Mobile.StamRegenRateHandler;

				Mobile.StamRegenRateHandler = OnStamRegenRate;
			}
		}

		private static TimeSpan OnHitsRegenRate( Mobile m )
		{
			TimeSpan original = m_PreviousHitsRegen != null ? m_PreviousHitsRegen( m ) : Mobile.DefaultHitsRate;

			if( m == null || !m.Player )
				return original;

			double cold = GetColdExposure( m );

			if( cold <= 0.0 )
				return original;

			return ScaleRegenRate( original, cold * ColdRegenPenalty );
		}

		private static TimeSpan OnStamRegenRate( Mobile m )
		{
			TimeSpan original = m_PreviousStamRegen != null ? m_PreviousStamRegen( m ) : Mobile.DefaultStamRate;

			if( m == null || !m.Player )
				return original;

			double penalty = 0.0;
			double cold = GetColdExposure( m );

			if( cold > 0.0 )
				penalty += cold * ColdRegenPenalty;

			if( IsHot( m ) )
				penalty += HeatStaminaRegenPenalty;

			if( penalty <= 0.0 )
				return original;

			return ScaleRegenRate( original, penalty );
		}

		private static TimeSpan ScaleRegenRate( TimeSpan original, double penalty )
		{
			if( penalty <= 0.0 || original <= TimeSpan.Zero )
				return original;

			long ticks = (long)Math.Round( original.Ticks * ( 1.0 + penalty ) );
			return ticks > 0 ? TimeSpan.FromTicks( ticks ) : original;
		}

		private static void OnServerStarted()
		{
			EnsureStateLoaded();

			if( Enabled )
			{
				ApplySeason( false );
				StartTimers();
			}
		}

		private static void OnWorldSave( WorldSaveEventArgs e )
		{
			if( Enabled )
				SaveState();
		}

		private static void OnShutdown( ShutdownEventArgs e )
		{
			if( Enabled )
				SaveState();
		}

		private static void StartTimers()
		{
			if( m_TimersStarted )
				return;

			m_TimersStarted = true;
			m_ChangeTimer = new SeasonChangeTimer();
			m_ChangeTimer.Start();
			m_EffectTimer = new SeasonEffectTimer( EffectTickSeconds );
			m_EffectTimer.Start();
		}

		private static void EnsureStateLoaded()
		{
			if( m_Loaded )
				return;

			m_Loaded = true;
			bool loaded = false;

			if( File.Exists( SavePath ) && new FileInfo( SavePath ).Length > 0 )
			{
				try
				{
					using( FileStream stream = new FileStream( SavePath, FileMode.Open, FileAccess.Read, FileShare.Read ) )
					using( BinaryReader binReader = new BinaryReader( stream ) )
					{
						GenericReader reader = new BinaryFileReader( binReader );
						int version = reader.ReadInt();

						if( version == StateVersion )
						{
							int season = reader.ReadInt();
							long nextTicks = reader.ReadLong();

							if( season >= Spring && season <= Winter && nextTicks > 0 )
							{
								m_Season = season;
								m_NextChangeUtcTicks = nextTicks;
								loaded = true;
							}
						}
					}
				}
				catch
				{
				}
			}

			if( !loaded )
			{
				m_Season = ResolveInitialSeason( SeasonConfig.Get( "Seasons.InitialSeason", "Auto" ) );
				m_NextChangeUtcTicks = DateTime.UtcNow.Ticks + SeasonDuration.Ticks;
			}
			else
			{
				CatchUpSeasons();
			}
		}

		private static void CatchUpSeasons()
		{
			long now = DateTime.UtcNow.Ticks;
			long duration = Math.Max( 1L, SeasonDuration.Ticks );

			if( m_NextChangeUtcTicks <= 0 )
			{
				m_NextChangeUtcTicks = now + duration;
				return;
			}

			int steps = 0;

			while( m_NextChangeUtcTicks <= now && steps < 1000 )
			{
				m_Season = ( m_Season + 1 ) & 3;
				m_NextChangeUtcTicks += duration;
				steps++;
			}
		}

		private static int ResolveInitialSeason( string value )
		{
			int parsed;

			if( TryParseSeason( value, out parsed ) )
				return parsed;

			int month = DateTime.UtcNow.Month;

			if( month >= 3 && month <= 5 )
				return Spring;
			if( month >= 6 && month <= 8 )
				return Summer;
			if( month >= 9 && month <= 11 )
				return Autumn;

			return Winter;
		}

		private static bool TryParseSeason( string value, out int season )
		{
			season = Spring;

			if( String.IsNullOrEmpty( value ) )
				return false;

			string text = value.Trim().ToLowerInvariant();

			switch( text )
			{
				case "0":
				case "spring":
				case "весна":
					season = Spring;
					return true;
				case "1":
				case "summer":
				case "лето":
					season = Summer;
					return true;
				case "2":
				case "autumn":
				case "fall":
				case "осень":
					season = Autumn;
					return true;
				case "3":
				case "winter":
				case "зима":
					season = Winter;
					return true;
				default:
					return false;
			}
		}

		public static string GetSeasonName( int season )
		{
			switch( season )
			{
				case Spring: return "весна";
				case Summer: return "лето";
				case Autumn: return "осень";
				case Winter: return "зима";
				default: return "неизвестно";
			}
		}

		private static string GetPhaseName( double progress )
		{
			if( progress < 1.0 / 3.0 )
				return "начало";
			if( progress < 2.0 / 3.0 )
				return "середина";
			return "конец";
		}

		private static double GetSeasonProgress()
		{
			EnsureStateLoaded();

			long now = DateTime.UtcNow.Ticks;
			long duration = Math.Max( 1L, SeasonDuration.Ticks );
			long remaining = m_NextChangeUtcTicks - now;
			double progress = 1.0 - ( (double)remaining / (double)duration );

			if( progress < 0.0 )
				progress = 0.0;
			else if( progress > 1.0 )
				progress = 1.0;

			return progress;
		}

		private static bool IsMidSummer()
		{
			if( m_Season != Summer )
				return false;

			double progress = GetSeasonProgress();
			return progress >= ( 1.0 / 3.0 ) && progress < ( 2.0 / 3.0 );
		}

		private static string FormatDuration( TimeSpan time )
		{
			if( time < TimeSpan.Zero )
				time = TimeSpan.Zero;

			if( time.Days > 0 )
				return String.Format( "{0} д {1} ч {2} мин", time.Days, time.Hours, time.Minutes );
			if( time.Hours > 0 )
				return String.Format( "{0} ч {1} мин", time.Hours, time.Minutes );

			return String.Format( "{0} мин", Math.Max( 1, time.Minutes ) );
		}

		private static void ApplySeason( bool announce )
		{
			if( !Enabled )
				return;

			foreach( Map map in Map.AllMaps )
			{
				if( map == null || map == Map.Internal )
					continue;

				map.Season = m_Season;
			}

			foreach( NetState state in NetState.Instances )
			{
				if( state == null )
					continue;

				Mobile m = state.Mobile;

				if( m == null || m.Deleted )
					continue;

				state.Send( SeasonChange.Instantiate( m_Season, false ) );

				if( announce )
					m.SendMessage( 0x35, "Наступил новый сезон: {0}.", GetSeasonName( m_Season ) );
			}

			Server.Misc.Weather.ResetSeasonWeather();
		}

		private static void CheckSeasonChange()
		{
			if( !Enabled )
				return;

			long now = DateTime.UtcNow.Ticks;

			if( m_NextChangeUtcTicks > now )
				return;

			long duration = Math.Max( 1L, SeasonDuration.Ticks );
			int steps = 0;

			while( m_NextChangeUtcTicks <= now && steps < 1000 )
			{
				m_Season = ( m_Season + 1 ) & 3;
				m_NextChangeUtcTicks += duration;
				steps++;
			}

			if( steps > 0 )
			{
				ApplySeason( true );
				SaveState();
			}
		}

		public static void SetSeason( int season, double progress )
		{
			EnsureStateLoaded();

			if( season < Spring || season > Winter )
				return;

			if( progress < 0.0 )
				progress = 0.0;
			else if( progress > 0.99 )
				progress = 0.99;

			m_Season = season;
			TimeSpan duration = SeasonDuration;
			long remaining = (long)Math.Round( duration.Ticks * ( 1.0 - progress ) );
			m_NextChangeUtcTicks = DateTime.UtcNow.Ticks + Math.Max( 1L, remaining );

			ApplySeason( true );
			SaveState();
		}

		public static void AdvanceSeason()
		{
			EnsureStateLoaded();

			m_Season = ( m_Season + 1 ) & 3;
			m_NextChangeUtcTicks = DateTime.UtcNow.Ticks + SeasonDuration.Ticks;

			ApplySeason( true );
			SaveState();
		}

		private static void SaveState()
		{
			EnsureStateLoaded();

			BinaryFileWriter writer = null;

			try
			{
				string folder = Path.GetDirectoryName( SavePath );

				if( !String.IsNullOrEmpty( folder ) && !Directory.Exists( folder ) )
					Directory.CreateDirectory( folder );

				writer = new BinaryFileWriter( SavePath, true );
				writer.Write( (int)StateVersion );
				writer.Write( (int)m_Season );
				writer.Write( (long)m_NextChangeUtcTicks );
			}
			catch( Exception ex )
			{
				Console.WriteLine( "[Seasons] Ошибка сохранения: {0}", ex.Message );
			}
			finally
			{
				if( writer != null )
					writer.Close();
			}
		}

		// Вызывается из Weather для сезонной корректировки вероятности осадков.
		public static int AdjustPrecipitationChance( int season, int baseChance )
		{
			if( !Enabled )
				return baseChance;

			int percent = GetPrecipitationPercent( season );
			int chance = (int)Math.Round( baseChance * ( percent / 100.0 ) );

			if( chance < 0 )
				chance = 0;
			else if( chance > 100 )
				chance = 100;

			return chance;
		}

		private static int GetPrecipitationPercent( int season )
		{
			switch( season )
			{
				case Spring: return ClampPercent( SeasonConfig.Get( "Seasons.SpringPrecipitationPercent", 100 ) );
				case Summer: return ClampPercent( SeasonConfig.Get( "Seasons.SummerPrecipitationPercent", 35 ) );
				case Autumn: return ClampPercent( SeasonConfig.Get( "Seasons.AutumnPrecipitationPercent", 100 ) );
				case Winter: return ClampPercent( SeasonConfig.Get( "Seasons.WinterPrecipitationPercent", 80 ) );
				default: return 100;
			}
		}

		private static int ClampPercent( int value )
		{
			if( value < 0 )
				return 0;
			if( value > 100 )
				return 100;

			return value;
		}

		public static int GetPrecipitationDensity( bool severe )
		{
			int density = SeasonConfig.Get( severe ? "Seasons.SeverePrecipitationDensity" : "Seasons.NormalPrecipitationDensity", severe ? 65 : 25 );

			if( density < 1 )
				density = 1;
			else if( density > 70 )
				density = 70;

			return density;
		}

		public static bool RollSevereWeather( int season )
		{
			if( !Enabled )
				return false;

			int chance;

			switch( season )
			{
				case Spring: chance = SeasonConfig.Get( "Seasons.SpringDownpourChance", 15 ); break;
				case Summer: chance = SeasonConfig.Get( "Seasons.SummerDownpourChance", 3 ); break;
				case Autumn: chance = SeasonConfig.Get( "Seasons.AutumnDownpourChance", 45 ); break;
				case Winter: chance = SeasonConfig.Get( "Seasons.WinterBlizzardChance", 30 ); break;
				default: chance = 0; break;
			}

			chance = ClampPercent( chance );
			return chance > 0 && Utility.Random( 100 ) < chance;
		}

		public static int GetWeatherTemperature( int season, bool severe, int baseTemperature )
		{
			switch( season )
			{
				case Spring:
					return severe ? 12 : 16;
				case Summer:
					return severe ? 18 : 25;
				case Autumn:
					return severe ? 10 : 14;
				case Winter:
					{
						int normal = baseTemperature < 0 ? baseTemperature - 5 : -8;
						return severe ? normal * 2 : normal;
					}
				default:
					return baseTemperature;
			}
		}

		// Публичные проверки среды для игрока.
		public static bool IsNight( Mobile m )
		{
			if( m == null || m.Map == null || m.Map == Map.Internal )
				return false;

			int hours, minutes;

			Clock.GetTime( m.Map, m.X, out hours, out minutes );

			return hours >= 22 || hours < 6;
		}

		public static bool IsHot( Mobile m )
		{
			if( !Enabled || m == null || m.Deleted || !m.Alive || m.Map == null || m.Map == Map.Internal )
				return false;

			if( !m.Player || !IsMidSummer() || IsNight( m ) )
				return false;

			if( IsSheltered( m ) )
				return false;

			Server.Misc.Weather weather = Server.Misc.Weather.FindWeatherAt( m.Map, m.Location );

			return weather == null || !weather.IsPrecipitating;
		}

		public static bool IsBlizzardAt( Mobile m )
		{
			if( !Enabled || m == null || m.Deleted || m.Map == null || m.Map == Map.Internal )
				return false;

			Server.Misc.Weather weather = Server.Misc.Weather.FindWeatherAt( m.Map, m.Location );
			return weather != null && weather.IsBlizzard;
		}

		private static double GetEnvironmentColdTarget( Mobile m, out double gainPerMinute )
		{
			gainPerMinute = 0.0;

			if( !Enabled || m == null || m.Deleted || !m.Alive || m.Map == null || m.Map == Map.Internal )
				return 0.0;

			if( IsSheltered( m ) )
				return 0.0;

			Server.Misc.Weather weather = Server.Misc.Weather.FindWeatherAt( m.Map, m.Location );
			bool blizzard = weather != null && weather.IsBlizzard;
			bool rainy = weather != null && weather.IsRaining;
			double baseCold = 0.0;
			double rateMultiplier = 1.0;

			if( m_Season == Winter )
			{
				baseCold = blizzard ? 2.0 : 1.0;
				rateMultiplier = blizzard ? ColdStormGainMultiplier : 1.0;
			}
			else if( rainy && GetRainProtection( m ) <= 0 )
			{
				baseCold = weather.IsDownpour ? DownpourColdExposure : RainColdExposure;
				rateMultiplier = weather.IsDownpour ? ColdStormGainMultiplier : 1.0;
			}

			if( IsNight( m ) )
				baseCold += NightColdBonus;

			if( baseCold <= 0.0 )
				return 0.0;

			double warmth = GetWarmth( m );
			double target = baseCold - ( warmth * WarmthReductionPerPoint );

			if( target <= 0.0 )
				return 0.0;

			if( !blizzard && IsNearHeatSource( m, 4 ) )
				return 0.0;

			gainPerMinute = ColdAccumulationPerMinute * rateMultiplier;
			return target;
		}

		public static double GetColdTarget( Mobile m )
		{
			EnsureStateLoaded();

			double gainPerMinute;
			return GetEnvironmentColdTarget( m, out gainPerMinute );
		}

		public static double GetColdExposure( Mobile m )
		{
			EnsureStateLoaded();

			if( !Enabled || m == null || m.Deleted || !m.Alive )
				return 0.0;

			PlayerClimateState state;

			if( !m_States.TryGetValue( m.Serial, out state ) )
				return 0.0;

			return state.ColdLevel;
		}

		public static int GetRainProtection( Mobile m )
		{
			if( m == null || m.Items == null )
				return 0;

			int protection = 0;

			for( int i = 0; i < m.Items.Count; ++i )
			{
				Item item = m.Items[i];

				if( item == null || item.Deleted || item.Parent != m )
					continue;

				IRainClothing rain = item as IRainClothing;

				if( rain != null && rain.ProtectsFromRain )
					protection++;
			}

			return protection;
		}

		public static int GetWarmth( Mobile m )
		{
			if( m == null || m.Items == null )
				return 0;

			int warmth = 0;

			for( int i = 0; i < m.Items.Count; ++i )
			{
				Item item = m.Items[i];

				if( item == null || item.Deleted || item.Parent != m )
					continue;

				IWarmClothing warm = item as IWarmClothing;

				if( warm != null )
					warmth += warm.Warmth;
			}

			return warmth;
		}

		public static bool IsSheltered( Mobile m )
		{
			if( m == null || m.Map == null || m.Map == Map.Internal )
				return true;

			if( BaseHouse.FindHouseAt( m ) != null )
				return true;

			Region region = m.Region;

			if( region != null )
			{
				if( region.IsPartOf( typeof( HouseRegion ) )
					|| region.IsPartOf( typeof( DungeonRegion ) )
					|| region.Name == "Inns"
					|| region.Name == "Taverns" )
				{
					return true;
				}
			}

			StaticTile[] tiles = m.Map.Tiles.GetStaticTiles( m.X, m.Y, true );

			for( int i = 0; i < tiles.Length; ++i )
			{
				StaticTile tile = tiles[i];

				if( tile.Z > m.Z && tile.Z <= m.Z + 80 )
				{
					ItemData data = TileData.ItemTable[tile.ID & TileData.MaxItemValue];

					// Крыши бывают как TileFlag.Roof, так и обычными Surface-плитами
					// (slate roof, stone roof, cobblestone/floor ceiling).
					if( ( data.Flags & ( TileFlag.Roof | TileFlag.Surface ) ) != 0 )
						return true;
				}
			}

			return false;
		}

		private static bool IsNearHeatSource( Mobile m, int range )
		{
			if( m == null || m.Map == null || m.Map == Map.Internal )
				return false;

			IPooledEnumerable eable = m.Map.GetItemsInRange( m.Location, range );

			foreach( Item item in eable )
			{
				if( item == null || item.Deleted )
					continue;

				if( Math.Abs( item.Z - m.Z ) <= 16 && CookableFood.IsHeatSource( item ) )
				{
					eable.Free();
					return true;
				}
			}

			eable.Free();

			for( int x = m.X - range; x <= m.X + range; ++x )
			{
				for( int y = m.Y - range; y <= m.Y + range; ++y )
				{
					StaticTile[] tiles = m.Map.Tiles.GetStaticTiles( x, y, true );

					for( int i = 0; i < tiles.Length; ++i )
					{
						StaticTile tile = tiles[i];

						if( Math.Abs( tile.Z - m.Z ) <= 16 && CookableFood.IsHeatSourceID( tile.ID & TileData.MaxItemValue ) )
							return true;
					}
				}
			}

			return false;
		}

		private static void EffectTick()
		{
			if( !Enabled )
				return;

			DateTime now = DateTime.UtcNow;

			foreach( NetState state in NetState.Instances )
			{
				if( state == null )
					continue;

				Mobile m = state.Mobile;

				if( m == null || !m.Player )
					continue;

				ProcessPlayer( m, now );
			}
		}

		private static void SayCold( Mobile m )
		{
			m.Say( ColdPhrases[Utility.Random( ColdPhrases.Length )] );
		}

		private static void SayHot( Mobile m )
		{
			m.Say( HotPhrases[Utility.Random( HotPhrases.Length )] );
		}

		private static void ProcessPlayer( Mobile m, DateTime now )
		{
			PlayerClimateState state;

			if( !m_States.TryGetValue( m.Serial, out state ) )
			{
				state = new PlayerClimateState();
				state.LastColdUpdate = now.AddSeconds( -EffectTickSeconds );
				m_States[m.Serial] = state;
			}

			if( m.Deleted || !m.Alive || m.Map == null || m.Map == Map.Internal )
			{
				state.Reset();
				state.LastColdUpdate = now;
				return;
			}

			double dt = ( now - state.LastColdUpdate ).TotalSeconds;
			state.LastColdUpdate = now;

			if( dt < 0.0 )
				dt = 0.0;
			else if( dt > 300.0 )
				dt = 300.0;

			double gainPerMinute;
			double targetCold = GetEnvironmentColdTarget( m, out gainPerMinute );

			if( targetCold > state.ColdLevel )
			{
				double gain = ( gainPerMinute / 60.0 ) * dt;
				state.ColdLevel = Math.Min( targetCold, state.ColdLevel + gain );
			}
			else if( targetCold < state.ColdLevel )
			{
				double recovery = ( ColdRecoveryPerMinute / 60.0 ) * dt;
				state.ColdLevel = Math.Max( targetCold, state.ColdLevel - recovery );
			}

			if( state.ColdLevel < 0.0 )
				state.ColdLevel = 0.0;

			bool sheltered = IsSheltered( m );
			bool blizzard = !sheltered && IsBlizzardAt( m );
			Server.Misc.Weather localWeather = sheltered ? null : Server.Misc.Weather.FindWeatherAt( m.Map, m.Location );
			bool raining = localWeather != null && localWeather.IsRaining;
			bool rainColdExposed = raining && m_Season != Winter && GetRainProtection( m ) <= 0;
			double cold = state.ColdLevel;
			bool coldNoticed = cold >= ColdNoticeThreshold;
			bool hot = IsHot( m );
			int warningSeconds = WarningIntervalSeconds;

			if( coldNoticed )
			{
				bool nearFire = blizzard && IsNearHeatSource( m, 4 );

				if( !state.Cold )
				{
					state.Cold = true;
					state.NextColdWarning = now.AddSeconds( warningSeconds );
					SayCold( m );

					if( blizzard )
						m.SendMessage( 0x22, "Началась метель: холод усиливается вдвое, а костёр больше не согревает!" );
					else if( rainColdExposed )
						m.SendMessage( 0x22, "Дождь пробирает до костей. Наденьте плащ от дождя или тёплую одежду, либо грейтесь у костра." );
					else if( IsNight( m ) )
						m.SendMessage( 0x22, "Ночью становится холоднее. Наденьте тёплую одежду или грейтесь у костра." );
					else
						m.SendMessage( 0x22, "Вы дрожите от холода. Наденьте тёплую одежду или грейтесь у костра." );
				}

				if( blizzard && nearFire && !state.FireBlocked )
				{
					state.FireBlocked = true;
					m.SendMessage( 0x22, "Метель заглушает жар костра — согреться у огня не получится." );
				}
				else if( !nearFire )
				{
					state.FireBlocked = false;
				}

				if( state.Blizzard && !blizzard )
				{
					state.Blizzard = false;
					m.SendMessage( 0x35, "Метель стихла, но зимний холод ещё чувствуется." );
				}
				else if( !state.Blizzard && blizzard )
				{
					state.Blizzard = true;
				}

				if( now >= state.NextColdWarning )
				{
					state.NextColdWarning = now.AddSeconds( warningSeconds );
					SayCold( m );

					if( blizzard )
						m.SendMessage( 0x22, "Метель вытягивает последние силы! Срочно найдите укрытие или тёплую одежду." );
					else if( rainColdExposed )
						m.SendMessage( 0x22, "Под дождём становится всё холоднее. Нужен плащ от дождя или укрытие." );
					else if( IsNight( m ) )
						m.SendMessage( 0x22, "Ночной холод пробирает всё сильнее. Найдите тепло." );
					else
						m.SendMessage( 0x22, "Холод пробирает всё сильнее. Найдите тепло." );
				}
			}
			else
			{
				if( state.Cold )
				{
					state.Cold = false;
					m.SendMessage( 0x35, "Холод отступает: вы согрелись." );
				}

				if( state.Blizzard )
				{
					state.Blizzard = false;
					m.SendMessage( 0x35, "Метель стихла." );
				}

				state.FireBlocked = false;
				state.NextColdWarning = DateTime.MinValue;
			}

			if( hot )
			{
				if( !state.Hot )
				{
					state.Hot = true;
					state.NextHeatWarning = now.AddSeconds( warningSeconds );
					SayHot( m );
					m.SendMessage( 0x22, "Стоит невыносимая жара. Без дождя жажда утоляется быстрее — держите при себе воду или ищите тень." );
				}
				else if( now >= state.NextHeatWarning )
				{
					state.NextHeatWarning = now.AddSeconds( warningSeconds );
					SayHot( m );
					m.SendMessage( 0x22, "Жара усиливает жажду." );
				}
			}
			else
			{
				if( state.Hot )
				{
					state.Hot = false;
					m.SendMessage( 0x35, "Жара спала." );
				}

				state.NextHeatWarning = DateTime.MinValue;
			}
		}

		private static string GetWeatherLabel( Mobile m )
		{
			if( IsSheltered( m ) )
				return "в укрытии";

			Server.Misc.Weather weather = Server.Misc.Weather.FindWeatherAt( m.Map, m.Location );

			if( weather == null || !weather.IsPrecipitating )
				return "ясно";

			switch( weather.Kind )
			{
				case WeatherKind.Rain: return "дождь";
				case WeatherKind.Downpour: return "ливень";
				case WeatherKind.Snow: return "снег";
				case WeatherKind.Blizzard: return "метель";
				default: return "ясно";
			}
		}

		private static void Season_OnCommand( CommandEventArgs e )
		{
			Mobile m = e.Mobile;

			if( m == null )
				return;

			EnsureStateLoaded();

			TimeSpan remaining = TimeSpan.FromTicks( Math.Max( 0L, m_NextChangeUtcTicks - DateTime.UtcNow.Ticks ));
			double progress = GetSeasonProgress();

			m.SendMessage( 0x35, "Сезон: {0} ({1}, {2:F0}%). До смены: {3}.",
				GetSeasonName( m_Season ), GetPhaseName( progress ), progress * 100.0, FormatDuration( remaining ));
			m.SendMessage( 0x35, "Погода: {0}. Тепло одежды: +{1}. Защита от дождя: {2}.", GetWeatherLabel( m ), GetWarmth( m ), GetRainProtection( m ) > 0 ? "да" : "нет" );

			if( IsNight( m ) )
				m.SendMessage( 0x35, "Сейчас ночь: холод +{0:F2} (тёплая одежда снижает и его).", NightColdBonus );

			double coldExposure = GetColdExposure( m );
			double coldTarget = GetColdTarget( m );

			if( coldExposure > 0.0 || coldTarget > 0.0 )
			{
				string coldHint;

				if( IsBlizzardAt( m ) )
					coldHint = "Сейчас метель — холод вдвое сильнее.";
				else if( IsNight( m ) )
					coldHint = "Сейчас ночь — холод немного усилился.";
				else if( m_Season == Winter )
					coldHint = "Метель может начаться в любой момент.";
				else
					coldHint = "Дождь усиливает холод.";

				m.SendMessage( 0x35, "Холод: {0:F2} (накапливается до {1:F2}). {2}", coldExposure, coldTarget, coldHint );
			}
			else if( IsHot( m ) )
				m.SendMessage( 0x22, "Сейчас жара: жажда утоляется в {0:F1} раза быстрее.", HeatThirstDecayMultiplier );
		}

		private static void SetSeason_OnCommand( CommandEventArgs e )
		{
			Mobile m = e.Mobile;

			if( m == null )
				return;

			if( e.Arguments.Length < 1 )
			{
				m.SendMessage( "Использование: [SetSeason spring|summer|autumn|winter [early|mid|late]" );
				return;
			}

			int season;

			if( !TryParseSeason( e.Arguments[0], out season ) )
			{
				m.SendMessage( 0x22, "Неизвестный сезон. Используйте spring/summer/autumn/winter." );
				return;
			}

			double progress = 0.0;

			if( e.Arguments.Length >= 2 )
			{
				string phase = e.Arguments[1].ToLowerInvariant();

				if( phase == "mid" || phase == "середина" )
					progress = 0.5;
				else if( phase == "late" || phase == "конец" )
					progress = 0.85;
			}

			SetSeason( season, progress );
			m.SendMessage( 0x35, "Установлен сезон: {0} ({1}).", GetSeasonName( season ), GetPhaseName( progress ) );
		}

		private static void NextSeason_OnCommand( CommandEventArgs e )
		{
			if( e.Mobile == null )
				return;

			AdvanceSeason();
			e.Mobile.SendMessage( 0x35, "Сезон сменён на {0}.", GetSeasonName( CurrentSeason ) );
		}

		private class SeasonChangeTimer : Timer
		{
			public SeasonChangeTimer() : base( TimeSpan.FromSeconds( 15.0 ), TimeSpan.FromSeconds( 15.0 ) )
			{
				Priority = TimerPriority.OneMinute;
			}

			protected override void OnTick()
			{
				CheckSeasonChange();
			}
		}

		private class SeasonEffectTimer : Timer
		{
			public SeasonEffectTimer( int seconds ) : base( TimeSpan.FromSeconds( 5.0 ), TimeSpan.FromSeconds( seconds ) )
			{
				Priority = TimerPriority.OneSecond;
			}

			protected override void OnTick()
			{
				EffectTick();
			}
		}
	}
}
