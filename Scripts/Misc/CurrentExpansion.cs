using Server.Network;
using System;

namespace Server
{
    public class CurrentExpansion
	{
		[CallPriority( Int32.MinValue )]
		public static void Configure()
		{
			// Эпоха поднята до Third Dawn (UO:TD); карта по-прежнему только Felucca.
			Core.Expansion = Expansion.UOTD;

			Mobile.InsuranceEnabled = false;
			ObjectPropertyList.Enabled = false;
			Mobile.VisibleDamageType = VisibleDamageType.Related; // None, Related or Everyone
            Mobile.GuildClickMessage = true;
			Mobile.AsciiClickMessage = true;
			Mobile.ActionDelay = TimeSpan.FromSeconds( 1.0 );
		}
	}
}
