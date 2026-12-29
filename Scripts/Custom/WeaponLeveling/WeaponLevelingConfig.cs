using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Server.Custom.WeaponLeveling
{
	internal static class WeaponLevelingConfig
	{
		private static Dictionary<string, string> m_Values;

		private static void EnsureLoaded()
		{
			if ( m_Values != null )
				return;

			m_Values = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );

			try
			{
				string path = Path.Combine( Core.BaseDirectory, "Config/WeaponLeveling.cfg" );

				if ( !File.Exists( path ) )
					return;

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
						string value = line.Substring( eq + 1 ).Trim();

						int comment = value.IndexOf( '#' );

						if ( comment >= 0 )
							value = value.Substring( 0, comment ).Trim();

						m_Values[key] = value;
					}
				}
			}
			catch
			{
			}
		}

		public static int Get( string key, int defaultValue )
		{
			EnsureLoaded();

			string value;

			if ( m_Values.TryGetValue( key, out value ) )
			{
				int parsed;

				if ( int.TryParse( value, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed ) )
					return parsed;
			}

			return defaultValue;
		}

		public static double Get( string key, double defaultValue )
		{
			EnsureLoaded();

			string value;

			if ( m_Values.TryGetValue( key, out value ) )
			{
				double parsed;

				if ( double.TryParse( value, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed ) )
					return parsed;
			}

			return defaultValue;
		}
	}
}
