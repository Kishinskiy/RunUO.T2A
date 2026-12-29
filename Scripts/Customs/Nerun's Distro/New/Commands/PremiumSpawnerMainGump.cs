using System;
using System.Collections;
using System.IO;
using Server;
using Server.Mobiles; 
using Server.Items;
using Server.Commands; 
using Server.Network;
using Server.Gumps;

namespace Server.Commands 
{
	public class PremiumSpawnerCommand
	{
		public PremiumSpawnerCommand()
		{
		}

		public static void Initialize() 
		{ 
			CommandSystem.Register( "PremiumSpawner", AccessLevel.Administrator, new CommandEventHandler( PremiumSpawner_OnCommand ) );
			CommandSystem.Register( "Spawner", AccessLevel.Administrator, new CommandEventHandler( PremiumSpawner_OnCommand ) ); 
		}
 
		[Usage( "just use [PremiumSpawner" )]
		[Aliases( "Spawner" )]
		[Description( "Main Gump to access Premium Spawner functions." )]
		private static void PremiumSpawner_OnCommand( CommandEventArgs e )
		{
			e.Mobile.SendGump( new PremiumSpawnerMainGump( e ) );
		}
	}
}

namespace Server.Gumps
{
	public class PremiumSpawnerMainGump : Gump
	{
		public void AddBlackAlpha( int x, int y, int width, int height )
		{
			AddImageTiled( x, y, width, height, 2624 );
			AddAlphaRegion( x, y, width, height );
		}

		private CommandEventArgs m_CommandEventArgs;
		public PremiumSpawnerMainGump( CommandEventArgs e ) : base( 50,50 )
		{
			m_CommandEventArgs = e;
			Closable = true;
			Dragable = true;

			SpawnMapFacet[] facets = SpawnMapCatalog.GetAvailableFacets();
			int spawnRows = facets.Length + 2; // facet spawn buttons + champion altars + champion lore
			int spawnTop = 106;
			int spawnHeight = 20 + ( spawnRows * 18 ) + 8;
			int unloadTop = spawnTop + spawnHeight + 6;
			int unloadHeight = 20 + ( facets.Length * 18 ) + 8;

			AddPage(1);

			AddBackground( 0, 0, 267, 450, 5054 );

			AddHtml( 8, 8, 250, 42, "        PREMIUM SPAWNER<BR>" + "by Nerun  v5.2.1  |  " + ExpansionInfo.CurrentExpansion.Name, true, false );

			AddBlackAlpha( 8, 58, 250, 42 );

			AddBlackAlpha( 8, spawnTop, 250, spawnHeight );

			AddBlackAlpha( 8, unloadTop, 250, unloadHeight );

			AddButton( 220, 405, 0x158A, 0x158B, 10000, GumpButtonType.Reply, 1 ); //Quit Button
//Options---------------------
			AddLabel( 10, 60, 52, "WORLD CREATION OPTIONS" );
			AddLabel( 10, spawnTop + 2, 52, "SPAWN OPTIONS" );
			AddLabel( 10, unloadTop + 2, 52, "UNLOAD SPAWNS" );

			AddLabel( 45, 78, 52, "Create World gump" );
			AddButton( 25, 78, 0x845, 0x846, 10001, GumpButtonType.Reply, 0 );

			int y = spawnTop + 20;

			for( int i = 0; i < facets.Length; ++i )
			{
				AddLabel( 45, y, 52, "Spawn " + facets[i].Name );
				AddButton( 25, y, 0x845, 0x846, facets[i].SpawnButtonId, GumpButtonType.Reply, 0 );
				y += 18;
			}

			AddLabel( 45, y, 52, "Generate Champion Altars" );
			AddButton( 25, y, 0x845, 0x846, 10020, GumpButtonType.Reply, 0 );
			y += 18;

			AddLabel( 45, y, 52, "Generate Champion Lore & Dungeons" );
			AddButton( 25, y, 0x845, 0x846, 10021, GumpButtonType.Reply, 0 );

			y = unloadTop + 20;

			for( int i = 0; i < facets.Length; ++i )
			{
				AddLabel( 45, y, 52, "Unload " + facets[i].Name + " spawns" );
				AddButton( 25, y, 0x845, 0x846, facets[i].UnloadButtonId, GumpButtonType.Reply, 0 );
				y += 18;
			}

			AddLabel( 120, 410, 200, "1/3" );
			AddButton( 145, 410, 0x15E1, 0x15E5, 0, GumpButtonType.Page, 2 );
// -----------------------------------------
			AddPage(2);

			AddBackground( 0, 0, 267, 450, 5054 );

			AddHtml( 8, 8, 250, 42, "        PREMIUM SPAWNER<BR>" + "by Nerun                   v5.2.1", true, false );

			AddBlackAlpha( 8, 58, 250, 110 );

			AddBlackAlpha( 8, 176, 250, 130 );

			AddBlackAlpha( 8, 314, 250, 88 );

			AddButton( 220, 405, 0x158A, 0x158B, 10000, GumpButtonType.Reply, 1 ); //Quit Button
//Options---------------------
			AddLabel( 10, 60, 52, "SAVE OPTIONS" );
			AddLabel( 10, 178, 52, "REMOVE OPTIONS" );
			AddLabel( 10, 316, 52, "EDITION OPTIONS" );

			AddLabel( 45, 80, 52, "Save All spawns (spawns.map)" );
			AddButton( 25, 80, 0x845, 0x846, 10008, GumpButtonType.Reply, 0 );

			AddLabel( 45, 100, 52, "Save 'By Hand' spawns (byhand.map)" );
			AddButton( 25, 100, 0x845, 0x846, 10009, GumpButtonType.Reply, 0 );

			AddLabel( 45, 120, 52, "Save spawns inside Region" );
			AddButton( 25, 120, 0x845, 0x846, 10010, GumpButtonType.Reply, 0 );

			AddLabel( 45, 140, 52, "Save spawns by Coordinates" );
			AddButton( 25, 140, 0x845, 0x846, 10011, GumpButtonType.Reply, 0 );

			AddLabel( 45, 198, 52, "Remove All spawners (all facets)" );
			AddButton( 25, 198, 0x845, 0x846, 10012, GumpButtonType.Reply, 0 );

			AddLabel( 45, 218, 52, "Remove All spawners (current map)" );
			AddButton( 25, 218, 0x845, 0x846, 10013, GumpButtonType.Reply, 0 );

			AddLabel( 45, 238, 52, "Remove spawners by ID" );
			AddButton( 25, 238, 0x845, 0x846, 10014, GumpButtonType.Reply, 0 );

			AddLabel( 45, 258, 52, "Remove spawners by Coordinates" );
			AddButton( 25, 258, 0x845, 0x846, 10015, GumpButtonType.Reply, 0 );

			AddLabel( 45, 278, 52, "Remove spawners inside Region" );
			AddButton( 25, 278, 0x845, 0x846, 10016, GumpButtonType.Reply, 0 );

			AddLabel( 45, 336, 52, "Spawn Editor" );
			AddButton( 25, 336, 0x845, 0x846, 10017, GumpButtonType.Reply, 0 );

			AddLabel( 45, 356, 52, "Clear All Facets" );
			AddButton( 25, 356, 0x845, 0x846, 10018, GumpButtonType.Reply, 0 );

			AddLabel( 45, 376, 52, "Set my own body to GM Style" );
			AddButton( 25, 376, 0x845, 0x846, 10019, GumpButtonType.Reply, 0 );

			AddLabel( 120, 410, 200, "2/3" );
			AddButton( 100, 410, 0x15E3, 0x15E7, 0, GumpButtonType.Page, 1 );
			AddButton( 145, 410, 0x15E1, 0x15E5, 0, GumpButtonType.Page, 3 );
// -----------------------------------------
			AddPage(3);

			AddBackground( 0, 0, 267, 450, 5054 );

			AddHtml( 8, 8, 250, 42, "        PREMIUM SPAWNER<BR>" + "by Nerun                   v5.2.1", true, false );

			AddBlackAlpha( 8, 58, 250, 50 );

			AddBlackAlpha( 8, 116, 250, 70 );

			AddButton( 220, 405, 0x158A, 0x158B, 10000, GumpButtonType.Reply, 1 ); //Quit Button
//Options---------------------
			AddLabel( 10, 60, 52, "CONVERSION UTILITY" );
			AddLabel( 10, 118, 52, "SMART PLAYER RANGE SENSITIVE" );

			AddLabel( 45, 80, 52, "RunUO Spawns to PremiumSpawner" );
			AddButton( 25, 80, 0x845, 0x846, 10200, GumpButtonType.Reply, 0 );

			AddLabel( 45, 138, 52, "Turn on" );
			AddButton( 25, 138, 0x845, 0x846, 10301, GumpButtonType.Reply, 0 );

			AddLabel( 45, 158, 52, "Turn off" );
			AddButton( 25, 158, 0x845, 0x846, 10302, GumpButtonType.Reply, 0 );

			AddLabel( 120, 410, 200, "3/3" );
			AddButton( 100, 410, 0x15E3, 0x15E7, 0, GumpButtonType.Page, 2 );
		}

		private static void RunCommand( Mobile from, string command )
		{
			string prefix = Server.Commands.CommandSystem.Prefix;
			CommandSystem.Handle( from, String.Format( "{0}{1}", prefix, command ) );
			CommandSystem.Handle( from, String.Format( "{0}spawner", prefix ) );
		}

		public override void OnResponse( NetState state, RelayInfo info )
		{
			Mobile from = state.Mobile;

			for( int i = 0; i < SpawnMapCatalog.Facets.Length; ++i )
			{
				SpawnMapFacet facet = SpawnMapCatalog.Facets[i];

				if( info.ButtonID == facet.SpawnButtonId )
				{
					RunCommand( from, facet.SpawnCommand );
					return;
				}

				if( info.ButtonID == facet.UnloadButtonId )
				{
					RunCommand( from, facet.UnloadCommand );
					return;
				}
			}

			switch( info.ButtonID )
			{
				case 10000:
				{
					//Quit
					break;
				}
				case 10001:
				{
					RunCommand( from, "createworld" );
					break;
				}
				case 10020:
				{
					RunCommand( from, "genchampions" );
					break;
				}
				case 10021:
				{
					RunCommand( from, "genchampionlore" );
					break;
				}
				case 10008:
				{
					RunCommand( from, "spawngen save" );
					break;
				}
				case 10009:
				{
					RunCommand( from, "spawngen savebyhand" );
					break;
				}
				case 10010:
				{
					RunCommand( from, "GumpSaveRegion" );
					break;
				}
				case 10011:
				{
					RunCommand( from, "GumpSaveCoordinate" );
					break;
				}
				case 10012:
				{
					RunCommand( from, "spawngen remove" );
					break;
				}
				case 10013:
				{
					RunCommand( from, "spawnrem" );
					break;
				}
				case 10014:
				{
					RunCommand( from, "GumpRemoveID" );
					break;
				}
				case 10015:
				{
					RunCommand( from, "GumpRemoveCoordinate" );
					break;
				}
				case 10016:
				{
					RunCommand( from, "GumpRemoveRegion" );
					break;
				}
				case 10017:
				{
					RunCommand( from, "editor" );
					break;
				}
				case 10018:
				{
					RunCommand( from, "clearall" );
					break;
				}
				case 10019:
				{
					RunCommand( from, "gmbody" );
					break;
				}
				case 10200:
				{
					RunCommand( from, "rse" );
					break;
				}
				case 10301:
				{
					string prefix = Server.Commands.CommandSystem.Prefix;
					CommandSystem.Handle( from, String.Format( "{0}global set smartprs true where premiumspawner", prefix ) );
					CommandSystem.Handle( from, String.Format( "{0}spawner", prefix ) );

					ArrayList pri = new ArrayList();

					foreach ( Item item in World.Items.Values )
					{
						if ( item is PremiumSpawner )
						{
							pri.Add( item );
						}
					}

					foreach ( Item spawner in pri )
					{
						((PremiumSpawner)spawner).Respawn();
					}

					break;
				}
				case 10302:
				{
					string prefix = Server.Commands.CommandSystem.Prefix;
					CommandSystem.Handle( from, String.Format( "{0}global set smartprs false where premiumspawner", prefix ) );
					CommandSystem.Handle( from, String.Format( "{0}spawner", prefix ) );

					ArrayList pri = new ArrayList();

					foreach ( Item item in World.Items.Values )
					{
						if ( item is PremiumSpawner )
						{
							pri.Add( item );
						}
					}

					foreach ( Item spawner in pri )
					{
						((PremiumSpawner)spawner).Respawn();
					}

					break;
				}
			}
		}
	}
}
