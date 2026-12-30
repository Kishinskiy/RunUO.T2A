using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Server;
using Server.Commands;
using Server.ContextMenus;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.Sleep
{
	internal static class SleepConfig
	{
		private static Dictionary<string, string> m_Values;

		private static void EnsureLoaded()
		{
			if( m_Values != null )
				return;

			m_Values = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );

			try
			{
				string path = Path.Combine( Core.BaseDirectory, "Config/Sleep.cfg" );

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

		public static double Get( string key, double defaultValue )
		{
			EnsureLoaded();

			string value;

			if( TryGetValue( key, out value ) )
			{
				double parsed;

				if( double.TryParse( value, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed ) )
					return parsed;
			}

			return defaultValue;
		}
	}

	public static class SleepSystem
	{
		private const int BedSearchRange = 3;
		private static readonly Dictionary<Serial, SleepState> m_States = new Dictionary<Serial, SleepState>();
		private static RegenRateHandler m_PreviousStamRegen;
		private static Timer m_Timer;
		private static bool m_Started;

		private class SleepState
		{
			public Point3D BedLocation;
			public Map BedMap;
			public int LastHits;
			public DateTime NextSnore;
		}

		public static bool Enabled
		{
			get { return SleepConfig.Get( "Sleep.Enabled", true ); }
		}

		public static double StaminaRegenMultiplier
		{
			get
			{
				double value = SleepConfig.Get( "Sleep.StaminaRegenMultiplier", 2.0 );

				if( value < 1.0 || Double.IsNaN( value ) || Double.IsInfinity( value ) )
					value = 1.0;

				return value;
			}
		}

		public static void Initialize()
		{
			CommandSystem.Register( "Sleep", AccessLevel.Player, new CommandEventHandler( Sleep_OnCommand ) );

			EventSink.Movement += OnMovement;
			EventSink.Speech += OnSpeech;
			EventSink.Logout += OnLogout;
			EventSink.ServerStarted += OnServerStarted;
		}

		// Подключаемся после RegenRates (10), SoloBalance (100) и SeasonSystem (200).
		[CallPriority( 250 )]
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
		}

		private static TimeSpan OnStamRegenRate( Mobile m )
		{
			TimeSpan original = m_PreviousStamRegen != null ? m_PreviousStamRegen( m ) : Mobile.DefaultStamRate;

			if( m == null || !m.Player || !IsSleeping( m ) )
				return original;

			double multiplier = StaminaRegenMultiplier;

			if( multiplier <= 0.0 )
				return original;

			long ticks = (long)Math.Round( original.Ticks / multiplier );
			return ticks > 0 ? TimeSpan.FromTicks( ticks ) : original;
		}

		private static void OnServerStarted()
		{
			if( !Enabled || m_Started )
				return;

			m_Started = true;
			m_Timer = new SleepValidationTimer();
			m_Timer.Start();
		}

		public static bool IsSleeping( Mobile m )
		{
			return m != null && m_States.ContainsKey( m.Serial );
		}

		public static bool TrySleepNearBed( Mobile from, bool notify )
		{
			if( !Enabled || from == null || !from.Player || from.Deleted || !from.Alive )
				return false;

			if( IsSleeping( from ) )
				return true;

			Point3D bedLocation;
			Map bedMap;

			if( !FindNearbyBed( from, out bedLocation, out bedMap ) )
			{
				if( notify )
					from.SendMessage( 0x22, "Рядом нет кровати или лежанки." );

				return false;
			}

			return TrySleep( from, bedLocation, bedMap );
		}

		public static bool TrySleep( Mobile from, Point3D bedLocation, Map bedMap )
		{
			if( !Enabled || from == null || !from.Player || from.Deleted || !from.Alive || bedMap == null || bedMap == Map.Internal )
				return false;

			if( IsSleeping( from ) )
			{
				from.SendMessage( 0x35, "Вы уже лежите на кровати." );
				return true;
			}

			if( from.Mounted )
			{
				from.SendMessage( 0x22, "Сначала слезьте с лошади." );
				return false;
			}

			if( from.Combatant != null )
			{
				from.SendMessage( 0x22, "Нельзя спать в бою." );
				return false;
			}

			if( from.Map != bedMap || !from.InRange( bedLocation, BedSearchRange + 1 ) )
			{
				from.SendMessage( 0x22, "Кровать слишком далеко." );
				return false;
			}

			SleepState state = new SleepState();
			state.BedLocation = bedLocation;
			state.BedMap = bedMap;
			state.LastHits = from.Hits;
			state.NextSnore = DateTime.UtcNow.AddSeconds( 30.0 );
			m_States[from.Serial] = state;

			from.Emote( "*ложится на кровать и закрывает глаза*" );
			from.SendMessage( 0x35, "Вы легли и заснули. Выносливость восстанавливается быстрее. Движение, бой или команда [Sleep разбудят вас." );
			return true;
		}

		public static void TryUseBed( Mobile from, object targeted )
		{
			if( !Enabled || from == null || !from.Player || from.Deleted || !from.Alive )
				return;

			if( IsSleeping( from ) )
			{
				WakeUp( from, true );
				return;
			}

			Item item = targeted as Item;

			if( item == null || item.Deleted || item.RootParent != null )
				return;

			bool isBed = item is Bedroll || IsBedItemID( item.ItemID );

			if( item is AddonComponent )
			{
				AddonComponent component = (AddonComponent)item;
				isBed = component.Addon != null && IsBedAddon( component.Addon );
			}

			if( !isBed )
				return;

			if( !from.InRange( item.GetWorldLocation(), BedSearchRange + 1 ) )
			{
				from.SendMessage( 0x22, "Кровать слишком далеко." );
				return;
			}

			Bedroll bedroll = item as Bedroll;

			if( bedroll != null && bedroll.ItemID == 0xA57 )
				UnrollBedroll( from, bedroll );

			TrySleep( from, item.GetWorldLocation(), item.Map );
		}

		public static void WakeUp( Mobile m, bool notify )
		{
			if( m == null )
				return;

			if( !m_States.Remove( m.Serial ) )
				return;

			if( notify && !m.Deleted && m.Alive )
			{
				m.SendMessage( 0x35, "Вы просыпаетесь и встаёте с кровати." );
				m.Emote( "*просыпается*" );
			}
		}

		private static bool IsSleepPhrase( string lower )
		{
			return lower.Contains( "спать" ) || lower.Contains( "уснуть" ) || lower.Contains( "лечь" )
				|| lower.Contains( "ложусь" ) || lower.Contains( "sleep" ) || lower.Contains( "lie down" );
		}

		private static bool IsWakePhrase( string lower )
		{
			return lower.Contains( "встать" ) || lower.Contains( "встаю" ) || lower.Contains( "проснуться" )
				|| lower.Contains( "просыпаюсь" ) || lower.Contains( "хватит спать" )
				|| lower.Contains( "wake" ) || lower.Contains( "get up" ) || lower.Contains( "stand up" );
		}

		private static bool IsBedAddon( BaseAddon addon )
		{
			return addon is SmallBedEastAddon
				|| addon is SmallBedSouthAddon
				|| addon is LargeBedEastAddon
				|| addon is LargeBedSouthAddon;
		}

		private static bool IsBedItemID( int itemID )
		{
			if( itemID <= 0 )
				return false;

			ItemData data = TileData.ItemTable[itemID & TileData.MaxItemValue];

			if( String.IsNullOrEmpty( data.Name ) )
				return false;

			return data.Name.IndexOf( "bed", StringComparison.OrdinalIgnoreCase ) >= 0;
		}

		private static void UnrollBedroll( Mobile from, Bedroll bedroll )
		{
			Direction dir = PlayerMobile.GetDirection4( from.Location, bedroll.Location );

			if( dir == Direction.North || dir == Direction.South )
				bedroll.ItemID = 0xA55;
			else
				bedroll.ItemID = 0xA56;
		}

		private static bool FindNearbyBed( Mobile from, out Point3D bedLocation, out Map bedMap )
		{
			bedLocation = Point3D.Zero;
			bedMap = null;

			if( from == null || from.Map == null || from.Map == Map.Internal )
				return false;

			Map map = from.Map;
			double bestDistance = Double.MaxValue;
			Bedroll bestBedroll = null;

			IPooledEnumerable eable = map.GetItemsInRange( from.Location, BedSearchRange );

			foreach( Item item in eable )
			{
				if( item == null || item.Deleted || item.RootParent != null )
					continue;

				if( !( item is Bedroll ) && !IsBedItemID( item.ItemID ) )
					continue;

				Point3D loc = item.GetWorldLocation();
				double distance = from.GetDistanceToSqrt( loc );

				if( distance < bestDistance )
				{
					bestDistance = distance;
					bedLocation = loc;
					bedMap = item.Map;
					bestBedroll = item as Bedroll;
				}
			}

			eable.Free();

			for( int x = from.X - BedSearchRange; x <= from.X + BedSearchRange; ++x )
			{
				for( int y = from.Y - BedSearchRange; y <= from.Y + BedSearchRange; ++y )
				{
					StaticTile[] tiles = map.Tiles.GetStaticTiles( x, y, true );

					for( int i = 0; i < tiles.Length; ++i )
					{
						StaticTile tile = tiles[i];

						if( Math.Abs( tile.Z - from.Z ) > 16 )
							continue;

						if( !IsBedItemID( tile.ID & TileData.MaxItemValue ) )
							continue;

						Point3D loc = new Point3D( x, y, tile.Z );
						double distance = from.GetDistanceToSqrt( loc );

						if( distance < bestDistance )
						{
							bestDistance = distance;
							bedLocation = loc;
							bedMap = map;
							bestBedroll = null;
						}
					}
				}
			}

			if( bestDistance == Double.MaxValue )
				return false;

			if( bestBedroll != null && !bestBedroll.Deleted && bestBedroll.ItemID == 0xA57 )
			{
				UnrollBedroll( from, bestBedroll );
				bedLocation = bestBedroll.GetWorldLocation();
				bedMap = bestBedroll.Map;
			}

			return true;
		}

		private static void OnMovement( MovementEventArgs e )
		{
			if( e == null || e.Mobile == null )
				return;

			if( IsSleeping( e.Mobile ) )
				WakeUp( e.Mobile, false );
		}

		private static void OnSpeech( SpeechEventArgs e )
		{
			if( e.Handled || e.Mobile == null || !e.Mobile.Player || !e.Mobile.Alive )
				return;

			string lower = ( e.Speech == null ? String.Empty : e.Speech.Trim().ToLowerInvariant() );

			if( lower.Length == 0 )
				return;

			if( IsSleeping( e.Mobile ) && IsWakePhrase( lower ) )
			{
				WakeUp( e.Mobile, true );
				e.Handled = true;
				return;
			}

			if( !IsSleeping( e.Mobile ) && IsSleepPhrase( lower ) && !IsWakePhrase( lower ) )
			{
				TrySleepNearBed( e.Mobile, true );
				e.Handled = true;
			}
		}

		private static void OnLogout( LogoutEventArgs e )
		{
			if( e != null && e.Mobile != null )
				WakeUp( e.Mobile, false );
		}

		private static void Sleep_OnCommand( CommandEventArgs e )
		{
			if( e.Mobile == null )
				return;

			if( IsSleeping( e.Mobile ) )
			{
				WakeUp( e.Mobile, true );
				return;
			}

			TrySleepNearBed( e.Mobile, true );
		}

		private static void ValidateSleepers()
		{
			if( !Enabled )
			{
				m_States.Clear();
				return;
			}

			DateTime now = DateTime.UtcNow;
			List<Serial> keys = new List<Serial>( m_States.Keys );

			for( int i = 0; i < keys.Count; ++i )
			{
				SleepState state;

				if( !m_States.TryGetValue( keys[i], out state ) )
					continue;

				Mobile m = World.FindMobile( keys[i] );

				if( m == null || m.Deleted || !m.Alive || m.Map == null || m.Map != state.BedMap || !m.InRange( state.BedLocation, BedSearchRange + 1 ) )
				{
					m_States.Remove( keys[i] );

					if( m != null && !m.Deleted && m.Alive )
						m.SendMessage( 0x35, "Вы просыпаетесь и встаёте с кровати." );

					continue;
				}

				if( m.Combatant != null || m.Hits < state.LastHits )
				{
					WakeUp( m, true );
					continue;
				}

				state.LastHits = m.Hits;

				if( now >= state.NextSnore )
				{
					state.NextSnore = now.AddSeconds( 30.0 );
					m.Emote( "*тихо сопит во сне*" );
				}
			}
		}

		private class SleepValidationTimer : Timer
		{
			public SleepValidationTimer() : base( TimeSpan.FromSeconds( 2.0 ), TimeSpan.FromSeconds( 2.0 ) )
			{
				Priority = TimerPriority.OneSecond;
			}

			protected override void OnTick()
			{
				ValidateSleepers();
			}
		}
	}
}
