using System;
using System.Collections.Generic;
using Server;
using Server.Commands;
using Server.Mobiles;

namespace Server.Commands
{
	public class GenMercenaryCaptains
	{
		private static readonly Point2D[] TownBanks = new Point2D[]
		{
			new Point2D( 1425, 1690 ), // Britain
			new Point2D( 2503, 552 ),  // Minoc
			new Point2D( 1897, 2684 ), // Trinsic
			new Point2D( 3734, 2149 ), // Magincia
			new Point2D( 587, 2146 ),  // Skara Brae
			new Point2D( 1317, 3773 ), // Jhelom
			new Point2D( 2881, 684 ),  // Vesper
			new Point2D( 4471, 1156 ), // Moonglow
			new Point2D( 532, 958 ),   // Yew
			new Point2D( 2245, 1231 ), // Cove
			new Point2D( 5275, 3977 ), // Delucia
			new Point2D( 5669, 3131 ), // Papua
			new Point2D( 3764, 1317 ), // Nujel'm
			new Point2D( 3695, 2511 )  // Ocllo
		};

		public static void Initialize()
		{
			CommandSystem.Register( "GenMercenaryCaptains", AccessLevel.Administrator, new CommandEventHandler( Gen_OnCommand ) );
		}

		[Usage( "GenMercenaryCaptains" )]
		[Description( "Rebuilds mercenary captain NPCs in Felucca towns." )]
		public static void Gen_OnCommand( CommandEventArgs e )
		{
			List<Mobile> existing = new List<Mobile>();

			foreach ( Mobile m in World.Mobiles.Values )
			{
				if ( m is MercenaryCaptain && !m.Deleted )
					existing.Add( m );
			}

			foreach ( Mobile m in existing )
				m.Delete();

			int count = 0;

			for ( int i = 0; i < TownBanks.Length; ++i )
			{
				Point3D loc = FindSpawnPoint( TownBanks[i].X, TownBanks[i].Y );
				MercenaryCaptain captain = new MercenaryCaptain();
				captain.MoveToWorld( loc, Map.Felucca );
				++count;
			}

			e.Mobile.SendMessage( 0x35, "Mercenary captains generated in Felucca: {0}.", count );
		}

		private static Point3D FindSpawnPoint( int sx, int sy )
		{
			Map map = Map.Felucca;

			for ( int radius = 0; radius <= 6; ++radius )
			{
				for ( int x = sx - radius; x <= sx + radius; ++x )
				{
					for ( int y = sy - radius; y <= sy + radius; ++y )
					{
						if ( Math.Abs( x - sx ) != radius && Math.Abs( y - sy ) != radius )
							continue;

						int z = map.GetAverageZ( x, y );

						if ( map.CanFit( x, y, z, 16, false, false, true ) )
							return new Point3D( x, y, z );
					}
				}
			}

			return new Point3D( sx, sy, map.GetAverageZ( sx, sy ) );
		}
	}
}
