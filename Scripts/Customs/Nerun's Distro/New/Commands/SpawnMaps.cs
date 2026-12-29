using System;
using System.Collections;
using Server;
using Server.Commands;
using Server.Gumps;
using Server.Network;

namespace Server.Commands
{
	public class Spawn
	{
		public Spawn()
		{
		}

		public static void Initialize()
		{
			CommandSystem.Register( "SpawnFelucca", AccessLevel.Administrator, new CommandEventHandler( SpawnFelucca_OnCommand ) );
		}

		[Usage( "SpawnFelucca" )]
		[Description( "Spawn Third Dawn era Felucca spawns with a menu." )]
		private static void SpawnFelucca_OnCommand( CommandEventArgs e )
		{
			e.Mobile.SendGump( new FeluccaGump( e ) );
		}
	}
}

namespace Server.Gumps
{
	public class FeluccaGump : Gump
	{
		private static readonly string[][] Maps = new string[][]
		{
			new string[] { "Britain Sewer",   "BritainSewer.map" },
			new string[] { "Covetous",        "Covetous.map" },
			new string[] { "Deceit",          "Deceit.map" },
			new string[] { "Despise",         "Despise.map" },
			new string[] { "Destard",         "Destard.map" },
			new string[] { "Fire",            "Fire.map" },
			new string[] { "Graveyards",      "Graveyards.map" },
			new string[] { "Hythloth",        "Hythloth.map" },
			new string[] { "Ice",             "Ice.map" },
			new string[] { "Khaldun",         "Khaldun.map" },
			new string[] { "Lost Lands",      "LostLands.map" },
			new string[] { "Orc Caves",       "OrcCaves.map" },
			new string[] { "Outdoors",        "Outdoors.map" },
			new string[] { "Sea Life",        "SeaLife.map" },
			new string[] { "Shame",           "Shame.map" },
			new string[] { "Terathan Keep",   "TerathanKeep.map" },
			new string[] { "Towns Life",      "TownsLife.map" },
			new string[] { "Towns People",    "TownsPeople.map" },
			new string[] { "Trinsic Passage", "TrinsicPassage.map" },
			new string[] { "Vendors",         "Vendors.map" },
			new string[] { "Wild Life",       "WildLife.map" },
			new string[] { "Wrong",           "Wrong.map" },
			new string[] { "Champion Lore & Dungeons", null }
		};

		public FeluccaGump( CommandEventArgs e ) : base( 50, 50 )
		{
			Closable = true;
			Dragable = true;

			int pages = ( Maps.Length + 7 ) / 8;

			for( int page = 0; page < pages; ++page )
			{
				AddPage( page + 1 );

				AddBackground( 0, 0, 240, 310, 5054 );
				AddLabel( 75, 2, 200, "FELUCCA (THIRD DAWN)" );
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

					if( index >= Maps.Length )
						break;

					int y = 51 + ( row * 25 );

					AddLabel( 35, y, 200, Maps[index][0] );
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

			from.Say( "SPAWNING FELUCCA..." );

			for( int i = 0; i < Maps.Length; ++i )
			{
				if( !selections.Contains( 101 + i ) )
					continue;

				if( Maps[i][1] == null )
					CommandSystem.Handle( from, String.Format( "{0}GenChampionLore", prefix ) );
				else
					CommandSystem.Handle( from, String.Format( "{0}Spawngen felucca/{1}", prefix, Maps[i][1] ) );
			}

			from.Say( "Spawn generation completed!" );
		}
	}
}
