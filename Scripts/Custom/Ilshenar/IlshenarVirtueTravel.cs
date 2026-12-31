using System;
using System.Collections.Generic;
using System.IO;
using Server.Commands;
using Server.Custom.KarmaVirtueSystem;
using Server.Mobiles;
using Server.Services.Virtues;

namespace Server.Custom.Ilshenar
{
	internal static class IlshenarVirtueTravelConfig
	{
		private static Dictionary<string, string> m_Values;

		private static void EnsureLoaded()
		{
			if ( m_Values != null )
				return;

			m_Values = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );

			try
			{
				string path = Path.Combine( Core.BaseDirectory, "Config/Ilshenar.cfg" );

				if ( !File.Exists( path ) )
					return;

				using ( StreamReader reader = new StreamReader( path ) )
				{
					string line;

					while ( ( line = reader.ReadLine() ) != null )
					{
						line = line.Trim();

						if ( line.Length == 0 || line.StartsWith( "#" ) )
							continue;

						int eq = line.IndexOf( '=' );

						if ( eq <= 0 )
							continue;

						string key = line.Substring( 0, eq ).Trim();
						string value = line.Substring( eq + 1 ).Trim();

						int comment = value.IndexOf( '#' );

						if ( comment >= 0 )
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
			if ( m_Values.TryGetValue( key, out value ) )
				return true;

			int dot = key.LastIndexOf( '.' );

			if ( dot >= 0 && dot + 1 < key.Length )
			{
				string shortKey = key.Substring( dot + 1 );

				if ( m_Values.TryGetValue( shortKey, out value ) )
					return true;
			}

			value = null;
			return false;
		}

		public static bool Get( string key, bool defaultValue )
		{
			EnsureLoaded();

			string value;

			if ( TryGetValue( key, out value ) )
			{
				bool parsed;

				if ( Boolean.TryParse( value, out parsed ) )
					return parsed;
			}

			return defaultValue;
		}
	}

	public static class IlshenarVirtueTravel
	{
		public static bool VirtueTravelEnabled
		{
			get { return IlshenarVirtueTravelConfig.Get( "Ilshenar.VirtueTravel.Enabled", true ); }
		}
		private const string MigrationMarkerFileName = "IlshenarEnabled.v1.initialized";
		private const int MosaicMinZ = 10;
		private const int MosaicMaxZ = 25;
		private const int ShrineReturnRange = 15;
		private const int ShrineMaxZDelta = 20;

		private sealed class VirtuePortal
		{
			public readonly VirtueName Virtue;
			public readonly int MinX, MaxX, MinY, MaxY;
			public readonly Point3D Destination;

			public Point3D ReturnPoint
			{
				get { return new Point3D( MinX, MinY, 15 ); }
			}

			public VirtuePortal( VirtueName virtue, int minX, int maxX, int minY, int maxY, int x, int y, int z )
			{
				Virtue = virtue;
				MinX = minX;
				MaxX = maxX;
				MinY = minY;
				MaxY = maxY;
				Destination = new Point3D( x, y, z );
			}
		}

		// The eight virtue floor mosaics in Britain's Chamber of Virtue (Felucca).
		// Each mosaic is a 2x2 tile image in the client map; standing on it and
		// pronouncing that virtue's mantra opens the way to its Ilshenar shrine.
		private static readonly VirtuePortal[] Portals = new VirtuePortal[]
		{
			new VirtuePortal( VirtueName.Humility,     1543, 1544, 1585, 1586,  287, 1016,   0 ),
			new VirtuePortal( VirtueName.Sacrifice,    1541, 1542, 1593, 1594, 1175, 1287, -30 ),
			new VirtuePortal( VirtueName.Compassion,   1547, 1548, 1593, 1594, 1217,  469, -13 ),
			new VirtuePortal( VirtueName.Valor,        1538, 1539, 1599, 1600,  527,  218, -44 ),
			new VirtuePortal( VirtueName.Spirituality, 1544, 1545, 1599, 1600, 1532, 1341,  -3 ),
			new VirtuePortal( VirtueName.Justice,      1550, 1551, 1599, 1600,  987, 1007, -35 ),
			new VirtuePortal( VirtueName.Honor,        1541, 1542, 1605, 1606,  748,  728, -29 ),
			new VirtuePortal( VirtueName.Honesty,      1547, 1548, 1605, 1606,  720, 1356, -60 )
		};

		public static void Initialize()
		{
			EventSink.Speech += OnSpeech;
			EventSink.ServerStarted += OnServerStarted;
		}

		private static void OnServerStarted()
		{
			EnsureIlshenarDecoration();
		}

		private static void OnSpeech( SpeechEventArgs e )
		{
			if ( e.Handled )
				return;

			Mobile from = e.Mobile;

			if ( from == null || !from.Player || !from.Alive )
				return;

			string speech = e.Speech == null ? String.Empty : e.Speech.Trim();

			if ( speech.Length == 0 )
				return;

			if ( from.Map == Map.Felucca )
			{
				HandleChamberSpeech( e, from, speech );
				return;
			}

			if ( from.Map == Map.Ilshenar )
				HandleIlshenarSpeech( e, from, speech );
		}

		private static void HandleChamberSpeech( SpeechEventArgs e, Mobile from, string speech )
		{
			VirtuePortal portal = FindPortal( from );

			if ( portal == null )
				return;

			string expected = GetMantra( portal.Virtue );

			if ( expected != null && String.Equals( speech, expected, StringComparison.OrdinalIgnoreCase ) )
			{
				e.Handled = true;

				if ( !VirtueTravelEnabled )
				{
					from.SendMessage( 0x22, "Телепортация в Ильшенар по мантрам отключена настройками сервера (Config/Ilshenar.cfg)." );
					return;
				}

				if ( Map.Ilshenar == null || Map.Ilshenar == Map.Internal )
				{
					from.SendMessage( 0x22, "Святилище {0} в Ильшенаре недоступно: карта Ильшенар не загружена в текущей эпохе.", portal.Virtue );
					return;
				}

				TeleportToVirtue( from, portal );
				return;
			}

			for ( int i = 0; i < Portals.Length; ++i )
			{
				string otherMantra = GetMantra( Portals[i].Virtue );

				if ( otherMantra != null && String.Equals( speech, otherMantra, StringComparison.OrdinalIgnoreCase ) )
				{
					e.Handled = true;
					from.SendMessage( 0x22, "Вы стоите на изображении добродетели {0}. Её мантра — {1}.", portal.Virtue, expected );
					return;
				}
			}
		}

		private static void HandleIlshenarSpeech( SpeechEventArgs e, Mobile from, string speech )
		{
			VirtuePortal shrine = FindIlshenarShrine( from );

			if ( shrine == null )
				return;

			string expected = GetMantra( shrine.Virtue );

			if ( expected != null && String.Equals( speech, expected, StringComparison.OrdinalIgnoreCase ) )
			{
				e.Handled = true;

				if ( !VirtueTravelEnabled )
				{
					from.SendMessage( 0x22, "Телепортация по мантрам между Ильшенаром и Залом Добродетелей отключена настройками сервера (Config/Ilshenar.cfg)." );
					return;
				}

				TeleportFromVirtue( from, shrine );
				return;
			}

			for ( int i = 0; i < Portals.Length; ++i )
			{
				string otherMantra = GetMantra( Portals[i].Virtue );

				if ( otherMantra != null && String.Equals( speech, otherMantra, StringComparison.OrdinalIgnoreCase ) )
				{
					e.Handled = true;
					from.SendMessage( 0x22, "Вы находитесь у святилища {0}. Его мантра — {1}.", shrine.Virtue, expected );
					return;
				}
			}
		}

		private static VirtuePortal FindPortal( Mobile from )
		{
			if ( from.Z < MosaicMinZ || from.Z > MosaicMaxZ )
				return null;

			for ( int i = 0; i < Portals.Length; ++i )
			{
				VirtuePortal portal = Portals[i];

				if ( from.X >= portal.MinX && from.X <= portal.MaxX && from.Y >= portal.MinY && from.Y <= portal.MaxY )
					return portal;
			}

			return null;
		}

		private static VirtuePortal FindIlshenarShrine( Mobile from )
		{
			if ( from.Map != Map.Ilshenar )
				return null;

			for ( int i = 0; i < Portals.Length; ++i )
			{
				VirtuePortal portal = Portals[i];
				Point3D destination = portal.Destination;

				if ( Math.Abs( from.Z - destination.Z ) > ShrineMaxZDelta )
					continue;

				if ( from.InRange( new Point2D( destination.X, destination.Y ), ShrineReturnRange ) )
					return portal;
			}

			return null;
		}

		private static string GetMantra( VirtueName virtue )
		{
			ShrineData[] shrines = KarmaVirtueManager.Shrines;

			for ( int i = 0; i < shrines.Length; ++i )
			{
				if ( shrines[i].Virtue == virtue )
					return shrines[i].Mantra;
			}

			return null;
		}

		private static void TeleportToVirtue( Mobile from, VirtuePortal portal )
		{
			Map map = Map.Ilshenar;
			Point3D destination = portal.Destination;

			BaseCreature.TeleportPets( from, destination, map );

			Point3D source = from.Location;
			Map sourceMap = from.Map;

			from.Combatant = null;
			from.Warmode = false;
			from.MoveToWorld( destination, map );

			Effects.PlaySound( source, sourceMap, 0x1FE );
			Effects.PlaySound( destination, map, 0x1FE );
			from.SendMessage( 0x35, "Изображение {0} вспыхивает, и вы переноситесь к святилищу {0} в Ильшенаре.", portal.Virtue );
		}

		private static void TeleportFromVirtue( Mobile from, VirtuePortal portal )
		{
			Map map = Map.Felucca;
			Point3D destination = portal.ReturnPoint;

			BaseCreature.TeleportPets( from, destination, map );

			Point3D source = from.Location;
			Map sourceMap = from.Map;

			from.Combatant = null;
			from.Warmode = false;
			from.MoveToWorld( destination, map );

			Effects.PlaySound( source, sourceMap, 0x1FE );
			Effects.PlaySound( destination, map, 0x1FE );
			from.SendMessage( 0x35, "Святилище {0} откликается на вашу мантру, и вы возвращаетесь в Зал Добродетелей Британии.", portal.Virtue );
		}

		private static void EnsureIlshenarDecoration()
		{
			string marker = GetMarkerPath();

			if ( File.Exists( marker ) )
				return;

			Map map = Map.Ilshenar;

			if ( map == null || map == Map.Internal )
				return;

			bool generated = false;

			try
			{
				if ( Directory.Exists( "Data/Decoration/Ilshenar" ) )
				{
					Decorate.Generate( "Data/Decoration/Ilshenar", map );
					generated = true;
				}

				if ( Directory.Exists( "Data/Decoration/Mondain's Legacy/Ilshenar" ) )
				{
					Decorate.Generate( "Data/Decoration/Mondain's Legacy/Ilshenar", map );
					generated = true;
				}

				if ( generated )
				{
					WriteMarker( marker );
					Console.WriteLine( "[Ilshenar] Decoration ensured (shrines, teleporters, cities, doors and Mondain's Legacy areas)." );
				}
			}
			catch ( Exception ex )
			{
				Console.WriteLine( "[Ilshenar] Failed to generate Ilshenar decoration: {0}", ex.Message );
			}
		}

		private static string GetMarkerPath()
		{
			return Path.Combine( Core.BaseDirectory, Path.Combine( "Saves", Path.Combine( "Custom", MigrationMarkerFileName ) ) );
		}

		private static void WriteMarker( string path )
		{
			try
			{
				string directory = Path.GetDirectoryName( path );

				if ( !String.IsNullOrEmpty( directory ) && !Directory.Exists( directory ) )
					Directory.CreateDirectory( directory );

				File.WriteAllText( path, DateTime.UtcNow.ToString( "o" ) );
			}
			catch
			{
			}
		}
	}
}
