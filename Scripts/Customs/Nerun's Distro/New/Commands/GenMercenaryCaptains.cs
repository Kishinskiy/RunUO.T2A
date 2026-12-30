using System;
using System.Collections.Generic;
using Server;
using Server.Commands;
using Server.Mobiles;

namespace Server.Commands
{
	public class GenMercenaryCaptains
	{
		private const int SpawnId = 229;
		private const string SpawnMap = "felucca/MercenaryCaptains.map";

		public static void Initialize()
		{
			CommandSystem.Register( "GenMercenaryCaptains", AccessLevel.Administrator, new CommandEventHandler( Gen_OnCommand ) );
		}

		[Usage( "GenMercenaryCaptains" )]
		[Description( "Rebuilds the Nerun's Distro mercenary captain spawners in Felucca." )]
		public static void Gen_OnCommand( CommandEventArgs e )
		{
			List<PremiumSpawner> spawners = new List<PremiumSpawner>();

			foreach ( Item item in World.Items.Values )
			{
				PremiumSpawner spawner = item as PremiumSpawner;

				if ( spawner != null && !spawner.Deleted && spawner.SpawnID == SpawnId )
					spawners.Add( spawner );
			}

			foreach ( PremiumSpawner spawner in spawners )
				spawner.Delete();

			List<Mobile> existing = new List<Mobile>();

			foreach ( Mobile m in World.Mobiles.Values )
			{
				if ( m is MercenaryCaptain && !m.Deleted )
					existing.Add( m );
			}

			foreach ( Mobile m in existing )
				m.Delete();

			SpawnGenerator.Parse( e.Mobile, SpawnMap );

			e.Mobile.SendMessage( 0x35, "Mercenary captain spawners generated in Felucca from Data/Monsters/{0}.", SpawnMap );
		}
	}
}
