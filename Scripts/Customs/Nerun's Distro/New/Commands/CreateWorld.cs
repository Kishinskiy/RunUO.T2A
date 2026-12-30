using System;
using System.Collections;
using Server;
using Server.Commands;
using Server.Gumps;
using Server.Network;

namespace Server.Commands
{
	public class CreateWorld
	{
		public CreateWorld()
		{
		}

		public static void Initialize()
		{
			CommandSystem.Register( "Createworld", AccessLevel.Administrator, new CommandEventHandler( Create_OnCommand ) );
		}

		[Usage( "Createworld" )]
		[Description( "Create a world for the configured era with a menu." )]
		private static void Create_OnCommand( CommandEventArgs e )
		{
			e.Mobile.SendGump( new CreateWorldGump( e ) );
		}
	}
}

namespace Server.Gumps
{
	public class CreateWorldGump : Gump
	{
		private static readonly string[][] Options = new string[][]
		{
			new string[] { "MoonGen",     "Moongates (Felucca)" },
			new string[] { "DoorGen",     "Doors" },
			new string[] { "Decorate",    "Decorate" },
			new string[] { "SignGen",     "Signs" },
			new string[] { "TelGen",      "Teleporters" },
			new string[] { "GenChampions", "Champion altars" },
			new string[] { "GenChampionLore", "Champion lore & dungeons" },
			new string[] { "GenMercenaryCaptains", "Mercenary captains (Felucca)" }
		};

		public CreateWorldGump( CommandEventArgs e ) : base( 50, 50 )
		{
			Closable = true;
			Dragable = true;

			AddPage( 1 );

			AddBackground( 0, 0, 250, 270, 5054 );
			AddLabel( 25, 2, 200, String.Format( "CREATE WORLD GUMP ({0})", ExpansionInfo.CurrentExpansion.Name ) );
			AddImageTiled( 10, 20, 230, 205, 3004 );

			for( int i = 0; i < Options.Length; ++i )
			{
				int y = 28 + ( i * 26 );

				AddLabel( 25, y, 200, Options[i][1] );
				AddCheck( 210, y - 2, 210, 211, true, 101 + i );
			}

			AddButton( 40, 235, 247, 249, 1, GumpButtonType.Reply, 0 );
			AddButton( 110, 235, 241, 243, 0, GumpButtonType.Reply, 0 );
		}

		public override void OnResponse( NetState state, RelayInfo info )
		{
			Mobile from = state.Mobile;

			if( info.ButtonID != 1 )
				return;

			ArrayList selections = new ArrayList( info.Switches );
			string prefix = Server.Commands.CommandSystem.Prefix;

			from.Say( "CREATING WORLD..." );

			for( int i = 0; i < Options.Length; ++i )
			{
				if( selections.Contains( 101 + i ) )
				{
					from.Say( String.Format( "Running {0}...", Options[i][1] ) );
					CommandSystem.Handle( from, String.Format( "{0}{1}", prefix, Options[i][0] ) );
				}
			}

			from.Say( "World generation completed!" );
		}
	}
}
