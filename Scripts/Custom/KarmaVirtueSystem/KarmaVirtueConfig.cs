using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Server.Custom.KarmaVirtueSystem
{
	internal static class KarmaVirtueConfig
	{
		private static Dictionary<string, string> m_Values;

		private static void EnsureLoaded()
		{
			if ( m_Values != null )
				return;

			m_Values = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );

			try
			{
				string path = Path.Combine( Core.BaseDirectory, "Config/KarmaVirtue.cfg" );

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
				// Configuration is optional; defaults are used when it cannot be read.
			}
		}

		public static TimeSpan Get( string key, TimeSpan defaultValue )
		{
			EnsureLoaded();

			string value;

			if ( m_Values.TryGetValue( key, out value ) )
			{
				TimeSpan parsed;

				if ( TimeSpan.TryParse( value, CultureInfo.InvariantCulture, out parsed ) )
					return parsed;

				double seconds;

				if ( double.TryParse( value, NumberStyles.Float, CultureInfo.InvariantCulture, out seconds ) )
					return TimeSpan.FromSeconds( seconds );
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
