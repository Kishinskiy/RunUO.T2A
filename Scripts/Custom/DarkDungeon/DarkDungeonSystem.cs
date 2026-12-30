using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Server;
using Server.Commands;
using Server.Items;
using Server.Mobiles;
using Server.Regions;

namespace Server.Custom.DarkDungeon
{
	internal static class DarkDungeonConfig
	{
		private static Dictionary<string, string> m_Values;

		private static void EnsureLoaded()
		{
			if( m_Values != null )
				return;

			m_Values = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );

			try
			{
				string path = Path.Combine( Core.BaseDirectory, "Config/DarkDungeon.cfg" );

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

	public static class DarkDungeonSystem
	{
		private static readonly Dictionary<Serial, DateTime> m_NextWarning = new Dictionary<Serial, DateTime>();

		public static bool Enabled
		{
			get { return DarkDungeonConfig.Get( "DarkDungeon.Enabled", true ); }
		}

		public static double HitChanceMultiplier
		{
			get
			{
				double value = DarkDungeonConfig.Get( "DarkDungeon.HitChanceMultiplier", 0.70 );

				if( value <= 0.0 || value > 1.0 || Double.IsNaN( value ) || Double.IsInfinity( value ) )
					value = 0.70;

				return value;
			}
		}

		public static int NearbyLightRadius
		{
			get
			{
				int value = DarkDungeonConfig.Get( "DarkDungeon.NearbyLightRadius", 4 );

				if( value < 0 )
					value = 0;
				else if( value > 12 )
					value = 12;

				return value;
			}
		}

		public static int MinimumDungeonLight
		{
			get
			{
				int value = DarkDungeonConfig.Get( "DarkDungeon.MinimumDungeonLight", 20 );

				if( value < 0 )
					value = 0;
				else if( value > 31 )
					value = 31;

				return value;
			}
		}

		public static int WarningIntervalSeconds
		{
			get
			{
				int value = DarkDungeonConfig.Get( "DarkDungeon.WarningIntervalSeconds", 30 );

				if( value < 0 )
					value = 0;
				else if( value > 600 )
					value = 600;

				return value;
			}
		}

		public static void Initialize()
		{
			CommandSystem.Register( "Darkness", AccessLevel.Player, new CommandEventHandler( Darkness_OnCommand ) );
		}

		private static void Darkness_OnCommand( CommandEventArgs e )
		{
			Mobile m = e.Mobile;

			if( m == null )
				return;

			if( !Enabled )
			{
				m.SendMessage( 0x35, "Проверка тьмы в подземельях отключена." );
				return;
			}

			bool darkDungeon = IsInDarkDungeon( m );
			bool hasLight = HasLightSource( m );
			double multiplier = HitChanceMultiplier;
			bool penalized = darkDungeon && !hasLight && multiplier < 1.0;

			m.SendMessage( 0x35, "Темное подземелье: {0}. Источник света: {1}. Штраф к меткости: {2}.",
				darkDungeon ? "да" : "нет",
				hasLight ? "да" : "нет",
				penalized ? String.Format( "x{0:F2}", multiplier ) : "нет" );
		}

		public static bool IsInDarkDungeon( Mobile m )
		{
			if( !Enabled || m == null || m.Deleted || m.Map == null || m.Map == Map.Internal )
				return false;

			Region region = m.Region;

			if( region == null || !region.IsPartOf( typeof( DungeonRegion ) ) )
				return false;

			int global, personal;

			m.ComputeLightLevels( out global, out personal );

			return global >= MinimumDungeonLight;
		}

		public static bool HasLightSource( Mobile m )
		{
			if( m == null || m.Deleted )
				return false;

			// Заклинание/зелье Night Sight
			if( m.LightLevel > 0 )
				return true;

			// Надетые/удерживаемые предметы (зажжённые факелы, фонари, свечи, магические светящиеся вещи)
			if( ContainsLightSource( m.Items ) )
				return true;

			// Светящиеся вещи в рюкзаке (например, зажжённая свеча или магический предмет)
			Container pack = m.Backpack;

			if( pack != null && ContainsLightSource( pack.Items ) )
				return true;

			int radius = NearbyLightRadius;

			if( radius > 0 && m.Map != null && m.Map != Map.Internal )
				return HasNearbyLightSource( m, radius );

			return false;
		}

		public static void ApplyHitChancePenalty( Mobile attacker, ref double chance )
		{
			if( chance <= 0.0 || !( attacker is PlayerMobile ) || attacker.Deleted || !attacker.Alive )
				return;

			if( !Enabled )
				return;

			double multiplier = HitChanceMultiplier;

			if( multiplier >= 1.0 )
				return;

			if( !IsInDarkDungeon( attacker ) || HasLightSource( attacker ) )
				return;

			chance *= multiplier;

			if( chance < 0.0 )
				chance = 0.0;

			NotifyDarkness( attacker );
		}

		private static bool ContainsLightSource( List<Item> items )
		{
			if( items == null )
				return false;

			for( int i = 0; i < items.Count; ++i )
			{
				if( IsLightSourceItem( items[i] ) )
					return true;
			}

			return false;
		}

		private static bool IsLightSourceItem( Item item )
		{
			if( item == null || item.Deleted )
				return false;

			BaseLight light = item as BaseLight;

			if( light != null )
				return light.Burning && !light.BurntOut;

			return item is LightOfTheWinterSolstice
				|| item is SoulStone
				|| item is BroadcastCrystal
				|| item is ReceiverCrystal
				|| item is SnowGlobe;
		}

		private static bool HasNearbyLightSource( Mobile m, int radius )
		{
			IPooledEnumerable eable = m.Map.GetItemsInRange( m.Location, radius );
			bool found = false;

			foreach( Item item in eable )
			{
				if( item == null || item.Deleted || item.Parent != null )
					continue;

				if( Math.Abs( item.Z - m.Z ) > 16 )
					continue;

				if( IsLightSourceItem( item ) || IsLitWorldLight( item ) )
				{
					found = true;
					break;
				}
			}

			eable.Free();

			return found;
		}

		private static bool IsLitWorldLight( Item item )
		{
			Campfire campfire = item as Campfire;

			if( campfire != null )
				return campfire.Status != CampfireStatus.Off;

			return item is DeceitBrazier;
		}

		private static void NotifyDarkness( Mobile m )
		{
			int interval = WarningIntervalSeconds;

			if( interval <= 0 )
				return;

			DateTime now = DateTime.UtcNow;
			DateTime next;

			if( m_NextWarning.TryGetValue( m.Serial, out next ) && now < next )
				return;

			m_NextWarning[m.Serial] = now.AddSeconds( interval );
			m.SendMessage( 0x22, "Кромешная тьма: вы плохо видите цель, меткость снижена. Нужен факел, фонарь, свеча или Night Sight." );
		}
	}
}
