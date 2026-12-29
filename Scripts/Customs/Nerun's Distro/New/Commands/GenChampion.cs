using System;
using System.Collections;
using Server;
using Server.Mobiles;
using Server.Items;
using Server.Engines.CannedEvil;
using Server.Commands;

namespace Server.Commands
{
	public class GenChampionSpawn
	{
		public static void Initialize()
		{
			CommandSystem.Register( "GenChampions" , AccessLevel.Administrator, new CommandEventHandler( Champ_OnCommand ) );
		}

		[Usage( "GenChampions" )]
		[Description( "Install the Nerun ChampionSpawnController in Felucca at 1415 1695." )]
		public static void Champ_OnCommand( CommandEventArgs e )
		{
			if ( !Core.UOTD )
				e.Mobile.SendMessage( 0x22, "Warning: champion altars are intended for the Third Dawn era." );

			// Replace any previous controller and its altars so the command is idempotent.
			ArrayList controllers = new ArrayList();

			foreach ( Item item in World.Items.Values )
			{
				if ( item is ChampionSpawnController && !item.Deleted )
					controllers.Add( item );
			}

			foreach ( Item item in controllers )
				item.Delete();

			ChampionSpawnController controller = new ChampionSpawnController();

			controller.MoveToWorld( new Point3D( 1415, 1695, 0 ), Map.Felucca );
			controller.Active = true;

			e.Mobile.SendMessage( "Champion altars generated in Felucca. Controller placed at 1415 1695." );
		}
	}
}