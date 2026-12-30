using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Server;
using Server.Commands;
using Server.Items;
using Server.Mobiles;
using Server.Multis;
using Server.Network;
using Server.Regions;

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

		public static int Get( string key, int defaultValue )
		{
			EnsureLoaded();

			string value;

			if( TryGetValue( key, out value ) )
			{
				int parsed;

				if( int.TryParse( value, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed ) )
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
		private const int SaveVersion = 2;

		private static readonly string SavePath = Path.Combine( Core.BaseDirectory, "Saves/Custom/Sleep.bin" );
		private static readonly Dictionary<Serial, PlayerSleepRecord> m_Players = new Dictionary<Serial, PlayerSleepRecord>();
		private static RegenRateHandler m_PreviousStamRegen;
		private static Timer m_Timer;
		private static bool m_Started;
		private static bool m_Loaded;

		private class PlayerSleepRecord
		{
			public bool Sleeping;
			public Point3D BedLocation;
			public Map BedMap;
			public int LastHits;
			public DateTime NextSnore;

			public int Fatigue;
			public double FatigueProgress;
			public DateTime LastFatigueUpdate;
			public DateTime RestedUntil;
			public Point3D RentAnchor;
			public Map RentMap;
			public DateTime RentUntil;

			public DateTime NextLieRefresh;
			public int SleepSequence;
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

		public static double RestedStaminaRegenMultiplier
		{
			get
			{
				double value = SleepConfig.Get( "Sleep.RestedStaminaRegenMultiplier", 1.5 );

				if( value < 1.0 || Double.IsNaN( value ) || Double.IsInfinity( value ) )
					value = 1.5;

				return value;
			}
		}

		public static int FatigueMax
		{
			get
			{
				int value = SleepConfig.Get( "Sleep.FatigueMax", 20 );

				if( value < 1 )
					value = 20;

				return value;
			}
		}

		private static double FatigueMinutesPerPoint
		{
			get
			{
				double value = SleepConfig.Get( "Sleep.FatigueMinutesPerPoint", 5.0 );

				if( value <= 0.0 || Double.IsNaN( value ) || Double.IsInfinity( value ) )
					value = 5.0;

				return value;
			}
		}

		private static double FatigueRecoverySecondsPerPoint
		{
			get
			{
				double value = SleepConfig.Get( "Sleep.FatigueRecoverySecondsPerPoint", 30.0 );

				if( value <= 0.0 || Double.IsNaN( value ) || Double.IsInfinity( value ) )
					value = 30.0;

				return value;
			}
		}

		private static double RestedDurationMinutes
		{
			get
			{
				double value = SleepConfig.Get( "Sleep.RestedDurationMinutes", 10.0 );

				if( value < 0.0 || Double.IsNaN( value ) || Double.IsInfinity( value ) )
					value = 10.0;

				return value;
			}
		}

		private static int BedRentalPrice
		{
			get
			{
				int value = SleepConfig.Get( "Sleep.BedRentalPrice", 10 );

				if( value < 0 )
					value = 0;

				return value;
			}
		}

		private static double BedRentalMinutes
		{
			get
			{
				double value = SleepConfig.Get( "Sleep.BedRentalMinutes", 60.0 );

				if( value <= 0.0 || Double.IsNaN( value ) || Double.IsInfinity( value ) )
					value = 60.0;

				return value;
			}
		}

		private static int BedRentalRadius
		{
			get
			{
				int value = SleepConfig.Get( "Sleep.BedRentalRadius", 25 );

				if( value < 1 )
					value = 25;

				return value;
			}
		}

		private static bool LieAnimation
		{
			get { return SleepConfig.Get( "Sleep.LieAnimation", true ); }
		}

		private static int LieAnimationAction
		{
			get
			{
				int value = SleepConfig.Get( "Sleep.LieAnimationAction", 21 );

				if( value < 0 || value > 65535 )
					value = 21;

				return value;
			}
		}

		private static int LieAnimationFrames
		{
			get
			{
				int value = SleepConfig.Get( "Sleep.LieAnimationFrames", 6 );

				if( value < 1 || value > 255 )
					value = 6;

				return value;
			}
		}

		private static int LieAnimationFreezeDelayMs
		{
			get
			{
				int value = SleepConfig.Get( "Sleep.LieAnimationFreezeDelayMs", 900 );

				if( value < 0 )
					value = 0;
				else if( value > 10000 )
					value = 10000;

				return value;
			}
		}

		private static int LieAnimationRefreshSeconds
		{
			get
			{
				int value = SleepConfig.Get( "Sleep.LieAnimationRefreshSeconds", 2 );

				if( value < 1 )
					value = 2;

				return value;
			}
		}

		public static void Initialize()
		{
			CommandSystem.Register( "Sleep", AccessLevel.Player, new CommandEventHandler( Sleep_OnCommand ) );
			CommandSystem.Register( "RentBed", AccessLevel.Player, new CommandEventHandler( RentBed_OnCommand ) );
			CommandSystem.Register( "Fatigue", AccessLevel.Player, new CommandEventHandler( Fatigue_OnCommand ) );
			CommandSystem.Register( "SetFatigue", AccessLevel.GameMaster, new CommandEventHandler( SetFatigue_OnCommand ) );

			EventSink.Movement += OnMovement;
			EventSink.Speech += OnSpeech;
			EventSink.Logout += OnLogout;
			EventSink.ServerStarted += OnServerStarted;
			EventSink.WorldSave += OnWorldSave;
			EventSink.Shutdown += OnShutdown;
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

			if( m == null || !m.Player )
				return original;

			PlayerSleepRecord record;

			if( !m_Players.TryGetValue( m.Serial, out record ) )
				return original;

			if( record.Fatigue >= FatigueMax )
				return original;

			double multiplier = 1.0;

			if( record.Sleeping )
				multiplier = StaminaRegenMultiplier;
			else if( record.RestedUntil > DateTime.UtcNow )
				multiplier = RestedStaminaRegenMultiplier;

			if( multiplier <= 1.0 )
				return original;

			long ticks = (long)Math.Round( original.Ticks / multiplier );
			return ticks > 0 ? TimeSpan.FromTicks( ticks ) : original;
		}

		private static void OnServerStarted()
		{
			LoadState();

			if( !Enabled || m_Started )
				return;

			m_Started = true;
			m_Timer = new SleepValidationTimer();
			m_Timer.Start();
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

		private static PlayerSleepRecord GetOrCreateRecord( Mobile m )
		{
			PlayerSleepRecord record;

			if( !m_Players.TryGetValue( m.Serial, out record ) )
			{
				record = new PlayerSleepRecord();
				record.LastFatigueUpdate = DateTime.MinValue;
				record.RestedUntil = DateTime.MinValue;
				m_Players[m.Serial] = record;
			}

			return record;
		}

		public static bool IsSleeping( Mobile m )
		{
			if( m == null )
				return false;

			PlayerSleepRecord record;
			return m_Players.TryGetValue( m.Serial, out record ) && record.Sleeping;
		}

		public static bool IsRested( Mobile m )
		{
			if( m == null )
				return false;

			PlayerSleepRecord record;
			return m_Players.TryGetValue( m.Serial, out record )
				&& !record.Sleeping
				&& record.Fatigue < FatigueMax
				&& record.RestedUntil > DateTime.UtcNow;
		}

		public static int GetFatigue( Mobile m )
		{
			if( m == null )
				return 0;

			PlayerSleepRecord record;
			return m_Players.TryGetValue( m.Serial, out record ) ? record.Fatigue : 0;
		}

		public static void SetFatigue( Mobile m, int value )
		{
			if( m == null )
				return;

			value = Math.Max( 0, Math.Min( FatigueMax, value ) );
			PlayerSleepRecord record = GetOrCreateRecord( m );
			record.Fatigue = value;
			record.FatigueProgress = 0.0;

			if( value >= FatigueMax )
				record.RestedUntil = DateTime.MinValue;
		}

		private static void LoadState()
		{
			if( m_Loaded )
				return;

			m_Loaded = true;

			if( !File.Exists( SavePath ) || new FileInfo( SavePath ).Length == 0 )
				return;

			try
			{
				using( FileStream stream = new FileStream( SavePath, FileMode.Open, FileAccess.Read, FileShare.Read ) )
				using( BinaryReader binReader = new BinaryReader( stream ) )
				{
					GenericReader reader = new BinaryFileReader( binReader );
					int version = reader.ReadInt();

					if( version < 1 || version > SaveVersion )
						return;

					int count = reader.ReadInt();

					for( int i = 0; i < count; ++i )
					{
						Serial serial = (Serial)reader.ReadInt();
						int fatigue = reader.ReadInt();
						long restedTicks = reader.ReadLong();

						Point3D rentAnchor = Point3D.Zero;
						Map rentMap = null;
						long rentTicks = 0;

						if( version >= 2 )
						{
							int ax = reader.ReadInt();
							int ay = reader.ReadInt();
							int az = reader.ReadInt();
							int mapIndex = reader.ReadInt();
							rentTicks = reader.ReadLong();
							rentAnchor = new Point3D( ax, ay, az );

							if( mapIndex >= 0 && mapIndex < Map.Maps.Length )
								rentMap = Map.Maps[mapIndex];
						}

						PlayerSleepRecord record = new PlayerSleepRecord();
						record.Fatigue = Math.Max( 0, Math.Min( FatigueMax, fatigue ) );
						record.RestedUntil = restedTicks > 0 ? new DateTime( restedTicks, DateTimeKind.Utc ) : DateTime.MinValue;
						record.RentAnchor = rentAnchor;
						record.RentMap = rentMap;
						record.RentUntil = rentTicks > 0 ? new DateTime( rentTicks, DateTimeKind.Utc ) : DateTime.MinValue;
						record.LastFatigueUpdate = DateTime.MinValue;
						m_Players[serial] = record;
					}
				}
			}
			catch( Exception ex )
			{
				Console.WriteLine( "[Sleep] Ошибка загрузки: {0}", ex.Message );
			}
		}

		private static void SaveState()
		{
			BinaryFileWriter writer = null;

			try
			{
				string folder = Path.GetDirectoryName( SavePath );

				if( !String.IsNullOrEmpty( folder ) && !Directory.Exists( folder ) )
					Directory.CreateDirectory( folder );

				writer = new BinaryFileWriter( SavePath, true );
				writer.Write( (int)SaveVersion );
				writer.Write( (int)m_Players.Count );

				foreach( KeyValuePair<Serial, PlayerSleepRecord> kvp in m_Players )
				{
					PlayerSleepRecord rec = kvp.Value;

					writer.Write( (int)kvp.Key );
					writer.Write( (int)rec.Fatigue );
					writer.Write( (long)( rec.RestedUntil != DateTime.MinValue ? rec.RestedUntil.Ticks : 0L ) );
					writer.Write( (int)rec.RentAnchor.X );
					writer.Write( (int)rec.RentAnchor.Y );
					writer.Write( (int)rec.RentAnchor.Z );
					writer.Write( (int)( rec.RentMap != null ? rec.RentMap.MapIndex : -1 ) );
					writer.Write( (long)( rec.RentUntil != DateTime.MinValue ? rec.RentUntil.Ticks : 0L ) );
				}
			}
			catch( Exception ex )
			{
				Console.WriteLine( "[Sleep] Ошибка сохранения: {0}", ex.Message );
			}
			finally
			{
				if( writer != null )
					writer.Close();
			}
		}

		public static bool TrySleepNearBed( Mobile from, bool notify )
		{
			if( !Enabled || from == null || !from.Player || from.Deleted || !from.Alive )
				return false;

			if( IsSleeping( from ) )
				return true;

			Point3D bedLocation;
			Map bedMap;
			bool requiresRental;

			if( !FindNearbyBed( from, out bedLocation, out bedMap, out requiresRental ) )
			{
				if( notify )
					from.SendMessage( 0x22, "Рядом нет кровати или лежанки." );

				return false;
			}

			return TrySleep( from, bedLocation, bedMap, requiresRental );
		}

		public static bool TrySleep( Mobile from, Point3D bedLocation, Map bedMap )
		{
			return TrySleep( from, bedLocation, bedMap, RequiresRental( bedLocation, bedMap, null ) );
		}

		public static bool TrySleep( Mobile from, Point3D bedLocation, Map bedMap, bool requiresRental )
		{
			if( !Enabled || from == null || !from.Player || from.Deleted || !from.Alive || bedMap == null || bedMap == Map.Internal )
				return false;

			if( IsSleeping( from ) )
			{
				from.SendMessage( 0x35, "Вы уже лежите на кровати." );
				return true;
			}

			if( requiresRental && !IsBedRented( from, bedLocation, bedMap ) )
			{
				from.SendMessage( 0x22, "Эта кровать не арендована. Обратитесь к хозяину гостиницы или таверны и скажите «арендовать кровать» (или используйте [RentBed). Аренда стоит {0} золота.", BedRentalPrice );
				return false;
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

			PlayerSleepRecord record = GetOrCreateRecord( from );
			record.Sleeping = true;
			record.BedLocation = bedLocation;
			record.BedMap = bedMap;
			record.LastHits = from.Hits;
			record.NextSnore = DateTime.UtcNow.AddSeconds( 30.0 );
			record.FatigueProgress = 0.0;
			record.LastFatigueUpdate = DateTime.UtcNow;
			record.NextLieRefresh = DateTime.MinValue;

			PlayLieAnimation( from, record );

			from.Emote( "*ложится на кровать и закрывает глаза*" );

			if( record.Fatigue >= FatigueMax )
				from.SendMessage( 0x35, "Вы легли и заснули, но сейчас полностью вымотаны: пока усталость не спадёт, восстановление выносливости идёт как обычно." );
			else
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

			Point3D bedLoc = item.GetWorldLocation();
			Map bedMap = item.Map;
			TrySleep( from, bedLoc, bedMap, RequiresRental( bedLoc, bedMap, item ) );
		}

		public static void WakeUp( Mobile m, bool notify )
		{
			if( m == null )
				return;

			PlayerSleepRecord record;

			if( !m_Players.TryGetValue( m.Serial, out record ) || !record.Sleeping )
				return;

			record.Sleeping = false;
			record.FatigueProgress = 0.0;
			record.LastFatigueUpdate = DateTime.UtcNow;
			record.NextLieRefresh = DateTime.MinValue;
			record.SleepSequence++;

			bool gotRest = !m.Deleted && m.Alive && record.Fatigue < FatigueMax;

			if( gotRest && RestedDurationMinutes > 0.0 )
				record.RestedUntil = DateTime.UtcNow.AddMinutes( RestedDurationMinutes );
			else
				record.RestedUntil = DateTime.MinValue;

			if( m.Alive )
				PlayRiseAnimation( m );

			if( notify && !m.Deleted && m.Alive )
			{
				m.Emote( "*просыпается*" );

				if( gotRest && RestedDurationMinutes > 0.0 )
					m.SendMessage( 0x35, "Вы отдохнули! Восстановление выносливости ускорено на {0:F0} мин.", RestedDurationMinutes );
				else if( gotRest )
					m.SendMessage( 0x35, "Вы проснулись и встаёте с кровати." );
				else
					m.SendMessage( 0x22, "Вы просыпаетесь, но всё ещё измотаны — отдых не ускорит восстановление выносливости." );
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

		private static bool IsRentPhrase( string lower )
		{
			return lower.Contains( "арендовать" ) || lower.Contains( "снять комнату" )
				|| lower.Contains( "снять кровать" ) || lower.Contains( "снять номер" )
				|| lower.Contains( "rent bed" ) || lower.Contains( "rent room" ) || lower.Equals( "rent" );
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

		private static bool RequiresRental( Point3D location, Map map, object target )
		{
			if( target is Bedroll )
				return false;

			if( map == null || map == Map.Internal )
				return false;

			if( BaseHouse.FindHouseAt( location, map, 20 ) != null )
				return false;

			Region region = Region.Find( location, map );

			if( region == null )
				return false;

			if( region.IsPartOf( typeof( HouseRegion ) ) )
				return false;

			return region.IsPartOf( typeof( TownRegion ) )
				|| region.Name == "Inns"
				|| region.Name == "Taverns";
		}

		private static bool IsBedRented( Mobile from, Point3D bedLocation, Map bedMap )
		{
			if( from == null || bedMap == null )
				return false;

			PlayerSleepRecord record;

			if( !m_Players.TryGetValue( from.Serial, out record ) )
				return false;

			if( record.RentMap != bedMap || record.RentUntil <= DateTime.UtcNow )
			{
				if( record.RentUntil != DateTime.MinValue && record.RentUntil <= DateTime.UtcNow )
					record.RentUntil = DateTime.MinValue;

				return false;
			}

			int radius = BedRentalRadius;

			return Math.Abs( bedLocation.X - record.RentAnchor.X ) <= radius
				&& Math.Abs( bedLocation.Y - record.RentAnchor.Y ) <= radius
				&& Math.Abs( bedLocation.Z - record.RentAnchor.Z ) <= 32;
		}

		private static bool FindNearbyInnkeeper( Mobile from, out Mobile keeper )
		{
			keeper = null;

			if( from == null || from.Map == null || from.Map == Map.Internal )
				return false;

			double bestDistance = Double.MaxValue;
			IPooledEnumerable eable = from.Map.GetMobilesInRange( from.Location, 4 );

			foreach( Mobile m in eable )
			{
				if( m == null || m.Deleted || !( m is InnKeeper || m is TavernKeeper ) )
					continue;

				double distance = from.GetDistanceToSqrt( m.Location );

				if( distance < bestDistance )
				{
					bestDistance = distance;
					keeper = m;
				}
			}

			eable.Free();
			return keeper != null;
		}

		private static bool TryRentBed( Mobile from, Mobile keeper )
		{
			if( !Enabled || from == null || keeper == null )
				return false;

			int price = BedRentalPrice;
			Container pack = from.Backpack;
			Container bank = from.FindBankNoCreate();
			bool paid = price <= 0 || ( pack != null && pack.ConsumeTotal( typeof( Gold ), price ) ) || ( bank != null && bank.ConsumeTotal( typeof( Gold ), price ) );

			if( !paid )
			{
				from.SendMessage( 0x22, "Недостаточно золота: аренда кровати стоит {0} золотых.", price );
				keeper.SayTo( from, "У вас не хватает золота для аренды кровати." );
				return false;
			}

			PlayerSleepRecord record = GetOrCreateRecord( from );
			record.RentAnchor = keeper.Location;
			record.RentMap = keeper.Map;
			record.RentUntil = DateTime.UtcNow.AddMinutes( BedRentalMinutes );

			from.SendMessage( 0x35, "Вы арендовали кровать на {0:F0} мин за {1} золота. Можно спать на кровати в этой гостинице или таверне.", BedRentalMinutes, price );
			keeper.SayTo( from, "Кровать оплачена. Хорошего отдыха!" );
			return true;
		}

		private static bool TryRentBedFromInnkeeper( Mobile from, bool notify )
		{
			Mobile keeper;

			if( !FindNearbyInnkeeper( from, out keeper ) )
			{
				if( notify )
					from.SendMessage( 0x22, "Рядом нет хозяина гостиницы или таверны." );

				return false;
			}

			return TryRentBed( from, keeper );
		}

		private static bool FindNearbyBed( Mobile from, out Point3D bedLocation, out Map bedMap, out bool requiresRental )
		{
			bedLocation = Point3D.Zero;
			bedMap = null;
			requiresRental = false;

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

			requiresRental = RequiresRental( bedLocation, bedMap, bestBedroll );
			return true;
		}

		private static bool CanUseLieAnimation( Mobile m )
		{
			return LieAnimation
				&& m != null
				&& !m.Deleted
				&& !m.Mounted
				&& m.Map != null
				&& m.Map != Map.Internal
				&& m.Body.IsHuman;
		}

		private static void PlayLieAnimation( Mobile m, PlayerSleepRecord record )
		{
			if( !CanUseLieAnimation( m ) || record == null )
				return;

			int sequence = ++record.SleepSequence;
			int action = LieAnimationAction;
			int frames = LieAnimationFrames;

			// Сначала проигрываем падение на кровать (стандартная человеческая анимация 21/22).
			m.Animate( action, frames, 1, true, false, 0 );

			Timer.DelayCall( TimeSpan.FromMilliseconds( LieAnimationFreezeDelayMs ), delegate
			{
				if( m == null || m.Deleted || !IsSleeping( m ) )
					return;

				PlayerSleepRecord rec;

				if( !m_Players.TryGetValue( m.Serial, out rec ) || !rec.Sleeping || rec.SleepSequence != sequence )
					return;

				SendLieHold( m );

				rec.NextLieRefresh = DateTime.UtcNow.AddSeconds( LieAnimationRefreshSeconds );
			} );
		}

		private static void SendLieHold( Mobile m )
		{
			if( !CanUseLieAnimation( m ) )
				return;

			// Фиксируем последний кадр анимации лежачего положения.
			// delay=255 растягивает переход на ~20 секунд, а ValidateSleepers периодически обновляет позу.
			m.Animate( LieAnimationAction, LieAnimationFrames, 0, false, false, 255 );
		}

		private static void PlayRiseAnimation( Mobile m )
		{
			if( !CanUseLieAnimation( m ) )
				return;

			// Обратная анимация подъёма с кровати.
			m.Animate( LieAnimationAction, LieAnimationFrames, 1, false, false, 0 );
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

			if( IsRentPhrase( lower ) )
			{
				Mobile keeper;

				if( FindNearbyInnkeeper( e.Mobile, out keeper ) )
				{
					TryRentBed( e.Mobile, keeper );
					e.Handled = true;
				}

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

		private static void UpdateFatigue( Mobile m, PlayerSleepRecord record, DateTime now )
		{
			if( record.LastFatigueUpdate == DateTime.MinValue )
			{
				record.LastFatigueUpdate = now;
				return;
			}

			double dt = ( now - record.LastFatigueUpdate ).TotalSeconds;
			record.LastFatigueUpdate = now;

			if( dt <= 0.0 )
				return;

			if( dt > 300.0 )
				dt = 300.0;

			if( record.Sleeping )
			{
				if( record.Fatigue > 0 )
				{
					record.FatigueProgress += dt / FatigueRecoverySecondsPerPoint;

					int points = (int)Math.Floor( record.FatigueProgress );

					if( points > 0 )
					{
						record.FatigueProgress -= points;

						int old = record.Fatigue;
						record.Fatigue = Math.Max( 0, record.Fatigue - points );

						if( old >= FatigueMax && record.Fatigue < FatigueMax )
							m.SendMessage( 0x35, "Усталость начала отступать — вы больше не измотаны." );
					}
				}
				else
				{
					record.FatigueProgress = 0.0;
				}
			}
			else
			{
				if( record.Fatigue < FatigueMax )
				{
					record.FatigueProgress += dt / ( FatigueMinutesPerPoint * 60.0 );

					int points = (int)Math.Floor( record.FatigueProgress );

					if( points > 0 )
					{
						record.FatigueProgress -= points;

						int old = record.Fatigue;
						record.Fatigue = Math.Min( FatigueMax, record.Fatigue + points );

						if( old < FatigueMax && record.Fatigue >= FatigueMax )
						{
							record.RestedUntil = DateTime.MinValue;
							m.SendMessage( 0x22, "Вы полностью вымотаны. Баф отдыха больше не действует — восстановление выносливости обычное." );
						}
					}
				}
				else
				{
					record.FatigueProgress = 0.0;
				}
			}

			if( record.Fatigue >= FatigueMax )
				record.RestedUntil = DateTime.MinValue;

			if( record.RestedUntil != DateTime.MinValue && now >= record.RestedUntil )
			{
				record.RestedUntil = DateTime.MinValue;
				m.SendMessage( 0x35, "Действие бафа отдыха закончилось." );
			}
		}

		private static void ValidateSleepers( DateTime now )
		{
			foreach( NetState state in NetState.Instances )
			{
				if( state == null )
					continue;

				Mobile m = state.Mobile;

				if( m == null || m.Deleted || !m.Player )
					continue;

				PlayerSleepRecord record = GetOrCreateRecord( m );

				if( !m.Alive )
				{
					if( record.Sleeping )
					{
						record.Sleeping = false;
						record.FatigueProgress = 0.0;
						record.RestedUntil = DateTime.MinValue;
						record.NextLieRefresh = DateTime.MinValue;
						record.SleepSequence++;
					}

					continue;
				}

				if( record.Sleeping )
				{
					if( m.Map != record.BedMap || !m.InRange( record.BedLocation, BedSearchRange + 1 ) || m.Combatant != null || m.Hits < record.LastHits )
					{
						WakeUp( m, true );
					}
					else
					{
						record.LastHits = m.Hits;

						if( record.NextLieRefresh != DateTime.MinValue && now >= record.NextLieRefresh )
						{
							SendLieHold( m );
							record.NextLieRefresh = now.AddSeconds( LieAnimationRefreshSeconds );
						}

						if( now >= record.NextSnore )
						{
							record.NextSnore = now.AddSeconds( 30.0 );
							m.Emote( "*тихо сопит во сне*" );
						}
					}
				}

				UpdateFatigue( m, record, now );
			}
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

		private static void RentBed_OnCommand( CommandEventArgs e )
		{
			if( e.Mobile == null )
				return;

			TryRentBedFromInnkeeper( e.Mobile, true );
		}

		private static void Fatigue_OnCommand( CommandEventArgs e )
		{
			Mobile m = e.Mobile;

			if( m == null )
				return;

			PlayerSleepRecord record = GetOrCreateRecord( m );
			string restState = "нет";

			if( record.Sleeping )
				restState = "сон";
			else if( record.Fatigue < FatigueMax && record.RestedUntil > DateTime.UtcNow )
				restState = String.Format( "отдых ещё {0:F0} мин", ( record.RestedUntil - DateTime.UtcNow ).TotalMinutes );
			else if( record.Fatigue >= FatigueMax )
				restState = "измотан";

			m.SendMessage( 0x35, "Усталость: {0}/{1}. Состояние: {2}.", record.Fatigue, FatigueMax, restState );
		}

		private static void SetFatigue_OnCommand( CommandEventArgs e )
		{
			Mobile m = e.Mobile;

			if( m == null )
				return;

			if( e.Arguments.Length < 1 )
			{
				m.SendMessage( "Использование: [SetFatigue <0-{0}>", FatigueMax );
				return;
			}

			int value;

			if( !Int32.TryParse( e.Arguments[0], out value ) )
			{
				m.SendMessage( 0x22, "Укажите число от 0 до {0}.", FatigueMax );
				return;
			}

			SetFatigue( m, value );
			m.SendMessage( 0x35, "Установлена усталость: {0}/{1}.", GetFatigue( m ), FatigueMax );
		}

		private class SleepValidationTimer : Timer
		{
			public SleepValidationTimer() : base( TimeSpan.FromSeconds( 2.0 ), TimeSpan.FromSeconds( 2.0 ) )
			{
				Priority = TimerPriority.OneSecond;
			}

			protected override void OnTick()
			{
				if( !Enabled )
					return;

				ValidateSleepers( DateTime.UtcNow );
			}
		}
	}
}
