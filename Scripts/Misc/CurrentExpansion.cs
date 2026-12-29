using Server.Network;
using System;
using System.IO;

namespace Server
{
    public class CurrentExpansion
	{
		private const Expansion DefaultExpansion = Expansion.UOTD;

		[CallPriority( Int32.MinValue )]
		public static void Configure()
		{
			Core.Expansion = LoadExpansion();

			Mobile.InsuranceEnabled = false;
			ObjectPropertyList.Enabled = false;
			Mobile.VisibleDamageType = VisibleDamageType.Related; // None, Related or Everyone
            Mobile.GuildClickMessage = true;
			Mobile.AsciiClickMessage = true;
			Mobile.ActionDelay = TimeSpan.FromSeconds( 1.0 );
		}

		private static Expansion LoadExpansion()
		{
			string path = Path.Combine( Core.BaseDirectory, "Config", "Expansion.cfg" );

			if ( !File.Exists( path ) )
			{
				Console.WriteLine( "Expansion: {0} (default; Config/Expansion.cfg not found)", ExpansionInfo.GetInfo( DefaultExpansion ).Name );
				return DefaultExpansion;
			}

			try
			{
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

						if ( !Insensitive.Equals( key, "Expansion" ) && !Insensitive.Equals( key, "ServerExpansion" ) )
							continue;

						string value = line.Substring( eq + 1 ).Trim();

						int comment = value.IndexOf( '#' );

						if ( comment >= 0 )
							value = value.Substring( 0, comment ).Trim();

						Expansion expansion;

						if ( TryParseExpansion( value, out expansion ) )
						{
							Console.WriteLine( "Expansion: {0} (Config/Expansion.cfg)", ExpansionInfo.GetInfo( expansion ).Name );
							return expansion;
						}

						Console.WriteLine( "Expansion: warning: unknown value '{0}' in Config/Expansion.cfg; using {1}", value, ExpansionInfo.GetInfo( DefaultExpansion ).Name );
						return DefaultExpansion;
					}
				}
			}
			catch ( Exception ex )
			{
				Console.WriteLine( "Expansion: warning: unable to read Config/Expansion.cfg ({0}); using {1}", ex.Message, ExpansionInfo.GetInfo( DefaultExpansion ).Name );
				return DefaultExpansion;
			}

			Console.WriteLine( "Expansion: {0} (default; Expansion is not set in Config/Expansion.cfg)", ExpansionInfo.GetInfo( DefaultExpansion ).Name );
			return DefaultExpansion;
		}

		private static bool TryParseExpansion( string value, out Expansion expansion )
		{
			expansion = DefaultExpansion;

			if ( String.IsNullOrEmpty( value ) )
				return false;

			switch ( value.Trim().ToLowerInvariant() )
			{
				case "1":
				case "t2a":
				case "the second age":
				case "thesecondage":
				case "second age":
				case "secondage":
					expansion = Expansion.T2A;
					return true;
				case "2":
				case "uor":
				case "renaissance":
					expansion = Expansion.UOR;
					return true;
				case "3":
				case "uotd":
				case "td":
				case "third dawn":
				case "thirddawn":
					expansion = Expansion.UOTD;
					return true;
				default:
					return false;
			}
		}
	}
}
