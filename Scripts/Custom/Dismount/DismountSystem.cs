using System;
using Server;
using Server.Commands;
using Server.Mobiles;

namespace Server.Custom.Dismount
{
	public static class DismountSystem
	{
		public static void Initialize()
		{
			CommandSystem.Register( "Dismount", AccessLevel.Player, new CommandEventHandler( Dismount_OnCommand ) );
		}

		private static void Dismount_OnCommand( CommandEventArgs e )
		{
			Mobile m = e.Mobile;

			if( m == null || m.Deleted )
				return;

			IMount mount = m.Mount;

			if( mount == null )
			{
				m.SendMessage( 0x22, "Вы не сидите верхом." );
				return;
			}

			mount.Rider = null;
			m.SendMessage( 0x35, "Вы спешились." );
		}
	}
}
