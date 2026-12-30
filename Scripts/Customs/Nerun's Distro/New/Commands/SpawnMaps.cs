using System;
using System.Collections;
using Server;
using Server.Commands;
using Server.Gumps;
using Server.Network;

namespace Server.Commands
{
	public class SpawnMapEntry
	{
		public readonly string Name;
		public readonly string FileName;
		public readonly string SpawnId;
		public readonly string Command;

		public SpawnMapEntry( string name, string fileName, string spawnId ) : this( name, fileName, spawnId, null )
		{
		}

		public SpawnMapEntry( string name, string fileName, string spawnId, string command )
		{
			Name = name;
			FileName = fileName;
			SpawnId = spawnId;
			Command = command;
		}
	}

	public class SpawnMapFacet
	{
		public readonly string Name;
		public readonly string Directory;
		public readonly string SpawnCommand;
		public readonly string UnloadCommand;
		public readonly int MapIndex;
		public readonly int SpawnButtonId;
		public readonly int UnloadButtonId;
		public readonly SpawnMapEntry[] Entries;

		public SpawnMapFacet( string name, string directory, string spawnCommand, string unloadCommand, int mapIndex, int spawnButtonId, int unloadButtonId, SpawnMapEntry[] entries )
		{
			Name = name;
			Directory = directory;
			SpawnCommand = spawnCommand;
			UnloadCommand = unloadCommand;
			MapIndex = mapIndex;
			SpawnButtonId = spawnButtonId;
			UnloadButtonId = unloadButtonId;
			Entries = entries;
		}

		public Map FacetMap
		{
			get { return Map.Maps[MapIndex]; }
		}

		public bool IsAvailable
		{
			get { return FacetMap != null; }
		}
	}

	public static class SpawnMapCatalog
	{
		public static readonly SpawnMapFacet Felucca = new SpawnMapFacet(
			"Felucca", "felucca", "spawnfelucca", "unloadfelucca", 0, 10003, 10006,
			new SpawnMapEntry[]
			{
				new SpawnMapEntry( "Blighted Grove",         "BlightedGrove.map",      "201" ),
				new SpawnMapEntry( "Britain Sewer",          "BritainSewer.map",       "202" ),
				new SpawnMapEntry( "Covetous",               "Covetous.map",           "203" ),
				new SpawnMapEntry( "Deceit",                 "Deceit.map",             "204" ),
				new SpawnMapEntry( "Despise",                "Despise.map",            "205" ),
				new SpawnMapEntry( "Destard",                "Destard.map",            "206" ),
				new SpawnMapEntry( "Fire",                   "Fire.map",               "207" ),
				new SpawnMapEntry( "Graveyards",             "Graveyards.map",         "208" ),
				new SpawnMapEntry( "Hythloth",               "Hythloth.map",           "209" ),
				new SpawnMapEntry( "Ice",                    "Ice.map",                "210" ),
				new SpawnMapEntry( "Khaldun",                "Khaldun.map",            "228" ),
				new SpawnMapEntry( "Lost Lands",             "LostLands.map",          "211" ),
				new SpawnMapEntry( "Orc Caves",              "OrcCaves.map",           "212" ),
				new SpawnMapEntry( "Outdoors",               "Outdoors.map",           "213" ),
				new SpawnMapEntry( "Painted Caves",          "PaintedCaves.map",       "214" ),
				new SpawnMapEntry( "Palace of Paroxysmus",   "PalaceOfParoxysmus.map", "215" ),
				new SpawnMapEntry( "Prism of Light",         "PrismOfLight.map",       "216" ),
				new SpawnMapEntry( "Sanctuary",              "Sanctuary.map",          "217" ),
				new SpawnMapEntry( "Sea Life",               "SeaLife.map",            "218" ),
				new SpawnMapEntry( "Shame",                  "Shame.map",              "219" ),
				new SpawnMapEntry( "Solen Hive",             "SolenHive.map",          "220" ),
				new SpawnMapEntry( "Terathan Keep",          "TerathanKeep.map",       "221" ),
				new SpawnMapEntry( "Towns Life",             "TownsLife.map",          "222" ),
				new SpawnMapEntry( "Towns People",           "TownsPeople.map",        "223" ),
				new SpawnMapEntry( "Trinsic Passage",        "TrinsicPassage.map",     "224" ),
				new SpawnMapEntry( "Vendors",                "Vendors.map",            "225" ),
				new SpawnMapEntry( "Wild Life",              "WildLife.map",           "226" ),
				new SpawnMapEntry( "Wrong",                  "Wrong.map",              "227" ),
				new SpawnMapEntry( "Mercenary Captains",     "MercenaryCaptains.map",  "229" ),
				new SpawnMapEntry( "Merchant Bots",          "MerchantBots.map",       "230" ),
				new SpawnMapEntry( "Champion Lore & Dungeons", null,                  null,  "GenChampionLore" )
			} );

		public static readonly SpawnMapFacet Trammel = new SpawnMapFacet(
			"Trammel", "trammel", "spawntrammel", "unloadtrammel", 1, 10002, 10005,
			new SpawnMapEntry[]
			{
				new SpawnMapEntry( "Blighted Grove",         "BlightedGrove.map",      "101" ),
				new SpawnMapEntry( "Britain Sewer",          "BritainSewer.map",       "102" ),
				new SpawnMapEntry( "Covetous",               "Covetous.map",           "103" ),
				new SpawnMapEntry( "Deceit",                 "Deceit.map",             "104" ),
				new SpawnMapEntry( "Despise",                "Despise.map",            "105" ),
				new SpawnMapEntry( "Destard",                "Destard.map",            "106" ),
				new SpawnMapEntry( "Fire",                   "Fire.map",               "107" ),
				new SpawnMapEntry( "Graveyards",             "Graveyards.map",         "108" ),
				new SpawnMapEntry( "Hythloth",               "Hythloth.map",           "109" ),
				new SpawnMapEntry( "Ice",                    "Ice.map",                "110" ),
				new SpawnMapEntry( "Lost Lands",             "LostLands.map",          "111" ),
				new SpawnMapEntry( "Orc Caves",              "OrcCaves.map",           "112" ),
				new SpawnMapEntry( "Outdoors",               "Outdoors.map",           "113" ),
				new SpawnMapEntry( "Painted Caves",          "PaintedCaves.map",       "114" ),
				new SpawnMapEntry( "Palace of Paroxysmus",   "PalaceOfParoxysmus.map", "115" ),
				new SpawnMapEntry( "Prism of Light",         "PrismOfLight.map",       "116" ),
				new SpawnMapEntry( "Sanctuary",              "Sanctuary.map",          "117" ),
				new SpawnMapEntry( "Sea Life",               "SeaLife.map",            "118" ),
				new SpawnMapEntry( "Shame",                  "Shame.map",              "119" ),
				new SpawnMapEntry( "Solen Hive",             "SolenHive.map",          "120" ),
				new SpawnMapEntry( "Terathan Keep",          "TerathanKeep.map",       "121" ),
				new SpawnMapEntry( "Towns Life",             "TownsLife.map",          "122" ),
				new SpawnMapEntry( "Towns People",           "TownsPeople.map",        "123" ),
				new SpawnMapEntry( "Trinsic Passage",        "TrinsicPassage.map",     "124" ),
				new SpawnMapEntry( "Vendors",                "Vendors.map",            "125" ),
				new SpawnMapEntry( "Wild Life",              "WildLife.map",           "126" ),
				new SpawnMapEntry( "Wrong",                  "Wrong.map",              "127" )
			} );

		public static readonly SpawnMapFacet Ilshenar = new SpawnMapFacet(
			"Ilshenar", "ilshenar", "spawnilshenar", "unloadilshenar", 2, 10004, 10007,
			new SpawnMapEntry[]
			{
				new SpawnMapEntry( "Ancient Lair",           "Ancientlair.map",        "301" ),
				new SpawnMapEntry( "Ankh",                   "Ankh.map",               "302" ),
				new SpawnMapEntry( "Blood",                  "Blood.map",              "303" ),
				new SpawnMapEntry( "Exodus",                 "Exodus.map",             "304" ),
				new SpawnMapEntry( "Mushroom",               "Mushroom.map",           "305" ),
				new SpawnMapEntry( "Outdoors",               "Outdoors.map",           "306" ),
				new SpawnMapEntry( "Ratman Cave",            "Ratmancave.map",         "307" ),
				new SpawnMapEntry( "Rock",                   "Rock.map",               "308" ),
				new SpawnMapEntry( "Sorcerers",              "Sorcerers.map",          "309" ),
				new SpawnMapEntry( "Spectre",                "Spectre.map",            "310" ),
				new SpawnMapEntry( "Towns",                  "Towns.map",              "311" ),
				new SpawnMapEntry( "Vendors",                "Vendors.map",            "312" ),
				new SpawnMapEntry( "Wisp",                   "Wisp.map",               "313" ),
				new SpawnMapEntry( "Twisted Weald",          "TwistedWeald.map",       "314" )
			} );

		public static readonly SpawnMapFacet Malas = new SpawnMapFacet(
			"Malas", "malas", "spawnmalas", "unloadmalas", 3, 10104, 10107,
			new SpawnMapEntry[]
			{
				new SpawnMapEntry( "Doom",                   "Doom.map",               "401" ),
				new SpawnMapEntry( "North",                  "North.map",              "402" ),
				new SpawnMapEntry( "Orc Forts",              "OrcForts.map",           "403" ),
				new SpawnMapEntry( "South",                  "South.map",              "404" ),
				new SpawnMapEntry( "Vendors",                "Vendors.map",            "405" ),
				new SpawnMapEntry( "Citadel",                "Citadel.map",            "406" ),
				new SpawnMapEntry( "Labyrinth",              "Labyrinth.map",          "407" )
			} );

		public static readonly SpawnMapFacet Tokuno = new SpawnMapFacet(
			"Tokuno", "tokuno", "spawntokuno", "unloadtokuno", 4, 10105, 10108,
			new SpawnMapEntry[]
			{
				new SpawnMapEntry( "Fan Dancers Dojo",       "FanDancersDojo.map",     "501" ),
				new SpawnMapEntry( "Outdoors",               "Outdoors.map",           "502" ),
				new SpawnMapEntry( "Towns Life",             "TownsLife.map",          "503" ),
				new SpawnMapEntry( "Vendors",                "Vendors.map",            "504" ),
				new SpawnMapEntry( "Wild Life",              "WildLife.map",           "505" ),
				new SpawnMapEntry( "Yomutso Mines",          "YomutsoMines.map",       "506" )
			} );

		public static readonly SpawnMapFacet[] Facets = new SpawnMapFacet[]
		{
			Felucca, Trammel, Ilshenar, Malas, Tokuno
		};

		public static SpawnMapFacet[] GetAvailableFacets()
		{
			ArrayList available = new ArrayList();

			for ( int i = 0; i < Facets.Length; ++i )
			{
				if ( Facets[i].IsAvailable )
					available.Add( Facets[i] );
			}

			return (SpawnMapFacet[])available.ToArray( typeof( SpawnMapFacet ) );
		}

		public static bool CheckFacetAvailable( Mobile from, SpawnMapFacet facet )
		{
			if ( facet.FacetMap != null )
				return true;

			from.SendMessage( 0x22, String.Format( "{0} is not available in era {1}: its map is not registered or client map files are missing.", facet.Name, ExpansionInfo.CurrentExpansion.Name ) );
			return false;
		}
	}

	public class Spawn
	{
		public Spawn()
		{
		}

		public static void Initialize()
		{
			CommandSystem.Register( "SpawnTrammel", AccessLevel.Administrator, new CommandEventHandler( SpawnTrammel_OnCommand ) );
			CommandSystem.Register( "SpawnFelucca", AccessLevel.Administrator, new CommandEventHandler( SpawnFelucca_OnCommand ) );
			CommandSystem.Register( "SpawnMalas", AccessLevel.Administrator, new CommandEventHandler( SpawnMalas_OnCommand ) );
			CommandSystem.Register( "SpawnIlshenar", AccessLevel.Administrator, new CommandEventHandler( SpawnIlshenar_OnCommand ) );
			CommandSystem.Register( "SpawnTokuno", AccessLevel.Administrator, new CommandEventHandler( SpawnTokuno_OnCommand ) );
		}

		[Usage( "SpawnTrammel" )]
		[Description( "Spawn Trammel with a menu (requires Renaissance era and Trammel map files)." )]
		private static void SpawnTrammel_OnCommand( CommandEventArgs e )
		{
			SpawnFacet( e, SpawnMapCatalog.Trammel );
		}

		[Usage( "SpawnFelucca" )]
		[Description( "Spawn Felucca with a menu." )]
		private static void SpawnFelucca_OnCommand( CommandEventArgs e )
		{
			SpawnFacet( e, SpawnMapCatalog.Felucca );
		}

		[Usage( "SpawnMalas" )]
		[Description( "Spawn Malas with a menu (requires Malas/Age of Shadows map)." )]
		private static void SpawnMalas_OnCommand( CommandEventArgs e )
		{
			SpawnFacet( e, SpawnMapCatalog.Malas );
		}

		[Usage( "SpawnIlshenar" )]
		[Description( "Spawn Ilshenar with a menu (requires Third Dawn era and Ilshenar map files)." )]
		private static void SpawnIlshenar_OnCommand( CommandEventArgs e )
		{
			SpawnFacet( e, SpawnMapCatalog.Ilshenar );
		}

		[Usage( "SpawnTokuno" )]
		[Description( "Spawn Tokuno with a menu (requires Samurai Empire map)." )]
		private static void SpawnTokuno_OnCommand( CommandEventArgs e )
		{
			SpawnFacet( e, SpawnMapCatalog.Tokuno );
		}

		private static void SpawnFacet( CommandEventArgs e, SpawnMapFacet facet )
		{
			if ( !SpawnMapCatalog.CheckFacetAvailable( e.Mobile, facet ) )
				return;

			e.Mobile.SendGump( new FacetSpawnGump( e, facet ) );
		}
	}
}

namespace Server.Gumps
{
	public class FacetSpawnGump : Gump
	{
		private readonly SpawnMapFacet m_Facet;

		public FacetSpawnGump( CommandEventArgs e, SpawnMapFacet facet ) : base( 50, 50 )
		{
			m_Facet = facet;
			Closable = true;
			Dragable = true;

			SpawnMapEntry[] maps = facet.Entries;
			int pages = ( maps.Length + 7 ) / 8;

			for( int page = 0; page < pages; ++page )
			{
				AddPage( page + 1 );

				AddBackground( 0, 0, 240, 310, 5054 );
				AddLabel( 55, 2, 200, String.Format( "{0} ({1})", facet.Name.ToUpperInvariant(), ExpansionInfo.CurrentExpansion.Name.ToUpperInvariant() ) );
				AddImageTiled( 10, 20, 220, 232, 3004 );

				AddLabel( 30, 27, 200, "Map name" );
				AddLabel( 167, 27, 200, "Spawn It" );

				AddImageTiled( 20, 25, 2, 222, 10003 );
				AddImageTiled( 163, 25, 2, 222, 10003 );
				AddImageTiled( 218, 25, 2, 222, 10003 );

				for( int row = 0; row <= 8; ++row )
					AddImageTiled( 20, 25 + ( row * 25 ), 200, 2, 10001 );

				for( int row = 0; row < 8; ++row )
				{
					int index = ( page * 8 ) + row;

					if( index >= maps.Length )
						break;

					int y = 51 + ( row * 25 );

					AddLabel( 35, y, 200, maps[index].Name );
					AddCheck( 182, y - 3, 210, 211, true, 101 + index );
				}

				AddLabel( 110, 255, 200, String.Format( "{0}/{1}", page + 1, pages ) );

				if( page > 0 )
					AddButton( 10, 255, 0xFAE, 0xFB0, 0, GumpButtonType.Page, page );

				if( page < pages - 1 )
					AddButton( 200, 255, 0xFA5, 0xFA7, 0, GumpButtonType.Page, page + 2 );

				AddButton( 55, 280, 247, 249, 1, GumpButtonType.Reply, 0 );
				AddButton( 125, 280, 241, 243, 0, GumpButtonType.Reply, 0 );
			}
		}

		public override void OnResponse( NetState state, RelayInfo info )
		{
			Mobile from = state.Mobile;

			if( info.ButtonID != 1 )
				return;

			ArrayList selections = new ArrayList( info.Switches );
			string prefix = Server.Commands.CommandSystem.Prefix;

			from.Say( String.Format( "SPAWNING {0}...", m_Facet.Name.ToUpperInvariant() ) );

			for( int i = 0; i < m_Facet.Entries.Length; ++i )
			{
				if( !selections.Contains( 101 + i ) )
					continue;

				SpawnMapEntry entry = m_Facet.Entries[i];

				if( entry.Command != null )
					CommandSystem.Handle( from, String.Format( "{0}{1}", prefix, entry.Command ) );
				else
					CommandSystem.Handle( from, String.Format( "{0}Spawngen {1}/{2}", prefix, m_Facet.Directory, entry.FileName ) );
			}

			from.Say( "Spawn generation completed!" );
		}
	}
}
