using System;
using System.Collections.Generic;
using Server.Custom.Seasons;
using Server.Items;
using Server.Network;

namespace Server.Misc
{
	public enum WeatherKind
	{
		None,
		Rain,
		Downpour,
		Snow,
		Blizzard
	}

    public class Weather
	{
		private static Map[] m_Facets;
		private static Dictionary<Map, List<Weather>> m_WeatherByFacet = new Dictionary<Map, List<Weather>>();

		public static void Initialize()
		{
			List<Map> facets = new List<Map>();

			foreach( Map map in Map.AllMaps )
			{
				if( map == null || map == Map.Internal || ( map.Rules & MapRules.Internal ) != 0 )
					continue;

				if( !facets.Contains( map ) )
					facets.Add( map );
			}

			if( facets.Count == 0 && Map.Felucca != null )
				facets.Add( Map.Felucca );

			m_Facets = facets.ToArray();

			/* Static weather (Felucca only):
			 * Format:
			 *   AddWeather( temperature, chanceOfPercipitation, chanceOfExtremeTemperature, <area ...> );
			 */

			if( Map.Felucca != null && Map.Felucca != Map.Internal )
			{
				// ice island
				AddWeatherToFacet( Map.Felucca, -15, 100, 5,
					new Rectangle2D( 3850, 160, 390, 320 ),
					new Rectangle2D( 3900, 480, 380, 180 ),
					new Rectangle2D( 4160, 660, 150, 110 ) );

				// covetous entrance, around vesper and minoc
				AddWeatherToFacet( Map.Felucca, +15, 50, 5, new Rectangle2D( 2425, 725, 250, 250 ) );

				// despise entrance, north of britain
				AddWeatherToFacet( Map.Felucca, +15, 50, 5, new Rectangle2D( 1245, 1045, 250, 250 ) );
			}

			/* Dynamic weather for every available facet. */
			for( int f = 0; f < m_Facets.Length; ++f )
			{
				Map facet = m_Facets[f];
				Rectangle2D bounds = facet == Map.Felucca ? new Rectangle2D( 0, 0, 5120, 4096 ) : new Rectangle2D( 0, 0, facet.Width, facet.Height );

				for( int i = 0; i < 15; ++i )
					AddDynamicWeatherToFacet( facet, +15, 100, 5, 8, 400, 400, bounds );
			}
		}

		private static void AddWeatherToFacet( Map facet, int temperature, int chanceOfPercipitation, int chanceOfExtremeTemperature, params Rectangle2D[] area )
		{
			new Weather( facet, area, temperature, chanceOfPercipitation, chanceOfExtremeTemperature, TimeSpan.FromSeconds( 30.0 ) );
		}

		private static void AddDynamicWeatherToFacet( Map facet, int temperature, int chanceOfPercipitation, int chanceOfExtremeTemperature, int moveSpeed, int width, int height, Rectangle2D bounds )
		{
			Rectangle2D area = new Rectangle2D();
			bool isValid = false;

			for( int j = 0; j < 10; ++j )
			{
				int maxX = Math.Max( 0, bounds.Width - width );
				int maxY = Math.Max( 0, bounds.Height - height );

				area = new Rectangle2D( bounds.X + Utility.Random( maxX + 1 ), bounds.Y + Utility.Random( maxY + 1 ), width, height );

				if( !CheckWeatherConflict( facet, null, area ) )
					isValid = true;

				if( isValid )
					break;
			}

			if( !isValid )
				return;

			Weather w = new Weather( facet, new Rectangle2D[]{ area }, temperature, chanceOfPercipitation, chanceOfExtremeTemperature, TimeSpan.FromSeconds( 30.0 ) );

			w.m_Bounds = bounds;
			w.m_MoveSpeed = moveSpeed;
		}

		public static void AddDynamicWeather( int temperature, int chanceOfPercipitation, int chanceOfExtremeTemperature, int moveSpeed, int width, int height, Rectangle2D bounds )
		{
			for( int i = 0; i < m_Facets.Length; ++i )
			{
				Rectangle2D facetBounds = m_Facets[i] == Map.Felucca ? bounds : new Rectangle2D( 0, 0, m_Facets[i].Width, m_Facets[i].Height );
				AddDynamicWeatherToFacet( m_Facets[i], temperature, chanceOfPercipitation, chanceOfExtremeTemperature, moveSpeed, width, height, facetBounds );
			}
		}

		public static void AddWeather( int temperature, int chanceOfPercipitation, int chanceOfExtremeTemperature, params Rectangle2D[] area )
		{
			for( int i = 0; i < m_Facets.Length; ++i )
				AddWeatherToFacet( m_Facets[i], temperature, chanceOfPercipitation, chanceOfExtremeTemperature, area );
		}

		public static List<Weather> GetWeatherList( Map facet )
		{
			if ( facet == null )
				return null;

			List<Weather> list = null;
			m_WeatherByFacet.TryGetValue( facet, out list );

			if ( list == null )
				m_WeatherByFacet[facet] = list = new List<Weather>();

			return list;
		}

		public static bool CheckWeatherConflict( Map facet, Weather exclude, Rectangle2D area )
		{
			List<Weather> list = GetWeatherList( facet );

			if ( list == null )
				return false;

			for ( int i = 0; i < list.Count; ++i )
			{
				Weather w = list[i];

				if ( w != exclude && w.IntersectsWith( area ) )
					return true;
			}

			return false;
		}

		private Map m_Facet;
		private Rectangle2D[] m_Area;
		private int m_Temperature;
		private int m_ChanceOfPercipitation;
		private int m_ChanceOfExtremeTemperature;

		public Map Facet{ get{ return m_Facet; } }
		public Rectangle2D[] Area{ get{ return m_Area; } set{ m_Area = value; } }
		public int Temperature{ get{ return m_Temperature; } set{ m_Temperature = value; } }
		public int ChanceOfPercipitation{ get{ return m_ChanceOfPercipitation; } set{ m_ChanceOfPercipitation = value; } }
		public int ChanceOfExtremeTemperature{ get{ return m_ChanceOfExtremeTemperature; } set{ m_ChanceOfExtremeTemperature = value; } }

		// For dynamic weather:
		private Rectangle2D m_Bounds;
		private int m_MoveSpeed;
		private int m_MoveAngleX, m_MoveAngleY;

		public Rectangle2D Bounds{ get{ return m_Bounds; } set{ m_Bounds = value; } }
		public int MoveSpeed{ get{ return m_MoveSpeed; } set{ m_MoveSpeed = value; } }
		public int MoveAngleX{ get{ return m_MoveAngleX; } set{ m_MoveAngleX = value; } }
		public int MoveAngleY{ get{ return m_MoveAngleY; } set{ m_MoveAngleY = value; } }

		public static bool CheckIntersection( Rectangle2D r1, Rectangle2D r2 )
		{
			if ( r1.X >= (r2.X + r2.Width) )
				return false;

			if ( r2.X >= (r1.X + r1.Width) )
				return false;

			if ( r1.Y >= (r2.Y + r2.Height) )
				return false;

			if ( r2.Y >= (r1.Y + r1.Height) )
				return false;

			return true;
		}

		public static bool CheckContains( Rectangle2D big, Rectangle2D small )
		{
			if ( small.X < big.X )
				return false;

			if ( small.Y < big.Y )
				return false;

			if ( (small.X + small.Width) > (big.X + big.Width) )
				return false;

			if ( (small.Y + small.Height) > (big.Y + big.Height) )
				return false;

			return true;
		}

		public virtual bool IntersectsWith( Rectangle2D area )
		{
			for ( int i = 0; i < m_Area.Length; ++i )
			{
				if ( CheckIntersection( area, m_Area[i] ) )
					return true;
			}

			return false;
		}

		public Weather( Map facet, Rectangle2D[] area, int temperature, int chanceOfPercipitation, int chanceOfExtremeTemperature, TimeSpan interval )
		{
			m_Facet = facet;
			m_Area = area;
			m_Temperature = temperature;
			m_ChanceOfPercipitation = chanceOfPercipitation;
			m_ChanceOfExtremeTemperature = chanceOfExtremeTemperature;

			List<Weather> list = GetWeatherList( facet );

			if ( list != null )
				list.Add( this );

			Timer.DelayCall( TimeSpan.FromSeconds( (0.2+(Utility.RandomDouble()*0.8)) * interval.TotalSeconds ), interval, new TimerCallback( OnTick ) );
		}

		public virtual void Reposition()
		{
			if ( m_Area.Length == 0 )
				return;

			int width = m_Area[0].Width;
			int height = m_Area[0].Height;

			Rectangle2D area = new Rectangle2D();
			bool isValid = false;

			for ( int j = 0; j < 10; ++j )
			{
				area = new Rectangle2D( m_Bounds.X + Utility.Random( m_Bounds.Width - width ), m_Bounds.Y + Utility.Random( m_Bounds.Height - height ), width, height );

				if ( !CheckWeatherConflict( m_Facet, this, area ) )
					isValid = true;

				if ( isValid )
					break;
			}

			if ( !isValid )
				return;

			m_Area[0] = area;
		}

		public virtual void RecalculateMovementAngle()
		{
			double angle = Utility.RandomDouble() * Math.PI * 2.0;

			double cos = Math.Cos( angle );
			double sin = Math.Sin( angle );

			m_MoveAngleX = (int)(100 * cos);
			m_MoveAngleY = (int)(100 * sin);
		}

		public virtual void MoveForward()
		{
			if ( m_Area.Length == 0 )
				return;

			for ( int i = 0; i < 5; ++i ) // try 5 times to find a valid spot
			{
				int xOffset = (m_MoveSpeed * m_MoveAngleX) / 100;
				int yOffset = (m_MoveSpeed * m_MoveAngleY) / 100;

				Rectangle2D oldArea = m_Area[0];
				Rectangle2D newArea = new Rectangle2D( oldArea.X + xOffset, oldArea.Y + yOffset, oldArea.Width, oldArea.Height );

				if ( !CheckWeatherConflict( m_Facet, this, newArea ) && CheckContains( m_Bounds, newArea ) )
				{
					m_Area[0] = newArea;
					break;
				}

				RecalculateMovementAngle();
			}
		}

		private const int WeatherRefreshIntervalStages = 10;

		private int m_Stage;
		private bool m_Active;
		private bool m_ExtremeTemperature;
		private bool m_Severe;
		private int m_CurrentDensity;
		private int m_CurrentTemperature;
		private int m_CurrentPacketType;
		private WeatherKind m_CurrentKind;

		public bool Active { get { return m_Active; } }
		public bool IsPrecipitating { get { return m_Active && m_CurrentDensity > 0 && m_CurrentKind != WeatherKind.None; } }
		public bool IsSevere { get { return IsPrecipitating && m_Severe; } }
		public WeatherKind Kind { get { return m_CurrentKind; } }
		public int CurrentDensity { get { return m_CurrentDensity; } }
		public int CurrentTemperature { get { return m_CurrentTemperature; } }
		public bool IsRaining { get { return IsPrecipitating && ( m_CurrentKind == WeatherKind.Rain || m_CurrentKind == WeatherKind.Downpour ); } }
		public bool IsSnowing { get { return IsPrecipitating && ( m_CurrentKind == WeatherKind.Snow || m_CurrentKind == WeatherKind.Blizzard ); } }
		public bool IsDownpour { get { return IsPrecipitating && m_CurrentKind == WeatherKind.Downpour; } }
		public bool IsBlizzard { get { return IsPrecipitating && m_CurrentKind == WeatherKind.Blizzard; } }

		public static Weather FindWeatherAt( Map map, Point3D loc )
		{
			if( map == null || map == Map.Internal )
				return null;

			List<Weather> list = GetWeatherList( map );

			if( list == null )
				return null;

			Rectangle2D point = new Rectangle2D( loc.X, loc.Y, 1, 1 );
			Weather best = null;
			int bestScore = -1;

			for( int i = 0; i < list.Count; ++i )
			{
				Weather w = list[i];

				if( w == null || !w.IsPrecipitating || !w.IntersectsWith( point ) )
					continue;

				int score = ( w.IsSevere ? 1000 : 0 ) + w.CurrentDensity;

				if( score > bestScore )
				{
					best = w;
					bestScore = score;
				}
			}

			return best;
		}

		public static void ResetSeasonWeather()
		{
			foreach( KeyValuePair<Map, List<Weather>> kvp in m_WeatherByFacet )
			{
				List<Weather> list = kvp.Value;

				if( list == null )
					continue;

				for( int i = 0; i < list.Count; ++i )
				{
					Weather w = list[i];

					if( w == null )
						continue;

					bool hadWeather = w.m_CurrentDensity > 0 || w.m_CurrentKind != WeatherKind.None;

					w.m_Active = false;
					w.m_Severe = false;
					w.m_Stage = 0;
					w.m_CurrentDensity = 0;
					w.m_CurrentTemperature = 0;
					w.m_CurrentPacketType = 0xFE;
					w.m_CurrentKind = WeatherKind.None;

					if( hadWeather )
						w.SendWeatherToArea( 0xFE, 0, 0 );
				}
			}
		}

		private void SendWeatherToArea( int type, int density, int temperature )
		{
			List<NetState> states = NetState.Instances;
			Packet weatherPacket = null;

			for( int i = 0; i < states.Count; ++i )
			{
				NetState ns = states[i];
				Mobile mob = ns.Mobile;

				if( mob == null || mob.Map != m_Facet )
					continue;

				bool contains = ( m_Area.Length == 0 );

				for( int j = 0; !contains && j < m_Area.Length; ++j )
					contains = m_Area[j].Contains( mob.Location );

				if( !contains )
					continue;

				if( weatherPacket == null )
					weatherPacket = Packet.Acquire( new Server.Network.Weather( type, density, temperature ) );

				ns.Send( weatherPacket );
			}

			Packet.Release( weatherPacket );
		}

		public virtual void OnTick()
		{
			if( m_Stage == 0 )
			{
				int chance = m_ChanceOfPercipitation;

				if( SeasonSystem.Enabled )
				{
					chance = SeasonSystem.AdjustPrecipitationChance( m_Facet.Season, chance );
					m_ExtremeTemperature = false;
				}
				else
				{
					m_ExtremeTemperature = ( m_ChanceOfExtremeTemperature > Utility.Random( 100 ) );
				}

				m_Active = ( chance > Utility.Random( 100 ) );
				m_Severe = m_Active && SeasonSystem.Enabled && SeasonSystem.RollSevereWeather( m_Facet.Season );

				if( m_Active && m_MoveSpeed > 0 )
				{
					Reposition();
					RecalculateMovementAngle();
				}
			}
			else if( m_Active && m_MoveSpeed > 0 )
			{
				MoveForward();
			}

			int type, density, temperature;
			WeatherKind kind;

			ComputeWeather( out type, out density, out temperature, out kind );

			bool hadWeather = m_CurrentKind != WeatherKind.None || m_CurrentDensity > 0;
			bool hasWeather = kind != WeatherKind.None && density > 0;
			bool changed = type != m_CurrentPacketType || density != m_CurrentDensity || temperature != m_CurrentTemperature || kind != m_CurrentKind;
			bool refresh = hasWeather && ( m_Stage % WeatherRefreshIntervalStages ) == 0;

			if( changed || refresh )
			{
				// TazUO/ClassicUO не обновляют погоду, если пришел пакет с тем же типом.
				// Поэтому смену интенсивности (обычный снег ↔ метель) и периодическое
				// продление делаем через stop + start.
				if( hadWeather )
					SendWeatherToArea( 0xFE, 0, 0 );

				if( hasWeather )
					SendWeatherToArea( type, density, temperature );

				m_CurrentPacketType = type;
				m_CurrentDensity = density;
				m_CurrentTemperature = temperature;
				m_CurrentKind = kind;
			}
			else if( hasWeather )
			{
				// Повтор для входящих позже игроков и старых клиентов; современные
				// клиенты одинаковый тип игнорируют, поэтому им нужен refresh выше.
				SendWeatherToArea( type, density, temperature );
			}

			m_Stage++;
			m_Stage %= 30;
		}

		private void ComputeWeather( out int type, out int density, out int temperature, out WeatherKind kind )
		{
			type = 0xFE;
			density = 0;
			temperature = 0;
			kind = WeatherKind.None;

			if( !m_Active )
				return;

			if( SeasonSystem.Enabled )
			{
				bool winter = m_Facet.Season == SeasonSystem.Winter;

				temperature = SeasonSystem.GetWeatherTemperature( m_Facet.Season, m_Severe, m_Temperature );
				type = winter ? 2 : 0;
				kind = winter ? ( m_Severe ? WeatherKind.Blizzard : WeatherKind.Snow ) : ( m_Severe ? WeatherKind.Downpour : WeatherKind.Rain );
				density = SeasonSystem.GetPrecipitationDensity( m_Severe );
			}
			else
			{
				temperature = m_Temperature;

				if( m_ExtremeTemperature )
					temperature *= -1;

				type = temperature > 0 ? 0 : 2;
				kind = type == 2 ? WeatherKind.Snow : WeatherKind.Rain;
				density = Math.Max( 5, Math.Min( 70, m_ChanceOfPercipitation * 70 / 100 ) );
			}
		}
	}

	public class WeatherMap : MapItem
	{
		public override string DefaultName
		{
			get { return "weather map"; }
		}

		[Constructable]
		public WeatherMap()
		{
			SetDisplay( 0, 0, 5119, 4095, 400, 400 );
		}

		public override void OnDoubleClick( Mobile from )
		{
			Map facet = from.Map;

			if ( facet == null )
				return;

			List<Weather> list = Weather.GetWeatherList( facet );

			ClearPins();

			for ( int i = 0; i < list.Count; ++i )
			{
				Weather w = list[i];

				for ( int j = 0; j < w.Area.Length; ++j )
					AddWorldPin( w.Area[j].X + (w.Area[j].Width/2), w.Area[j].Y + (w.Area[j].Height/2) );
			}

			base.OnDoubleClick( from );
		}

		public WeatherMap( Serial serial ) : base( serial )
		{
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 0 );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();
		}
	}
}