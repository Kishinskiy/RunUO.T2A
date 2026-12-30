using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Server.Custom.InuTheCrone
{
	internal static class InuTheCroneConfig
	{
		private static Dictionary<string, string> m_Values;

		private static void EnsureLoaded()
		{
			if( m_Values != null )
				return;

			m_Values = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );

			try
			{
				string path = Path.Combine( Core.BaseDirectory, "Config/InuTheCrone.cfg" );

				if( !File.Exists( path ) )
					return;

				using( StreamReader reader = new StreamReader( path ) )
				{
					string line;

					while( ( line = reader.ReadLine() ) != null )
					{
						line = line.Trim();

						if( line.Length == 0 || line.StartsWith( "#" ) )
							continue;

						int eq = line.IndexOf( '=' );

						if( eq <= 0 )
							continue;

						string key = line.Substring( 0, eq ).Trim();
						string value = line.Substring( eq + 1 ).Trim();

						int comment = value.IndexOf( '#' );

						if( comment >= 0 )
							value = value.Substring( 0, comment ).Trim();

						m_Values[key] = value;
					}
				}
			}
			catch
			{
			}
		}

		private static bool TryGetValue( string key, out string value )
		{
			if( m_Values.TryGetValue( key, out value ) )
				return true;

			int dot = key.LastIndexOf( '.' );

			if( dot >= 0 && dot + 1 < key.Length )
			{
				string shortKey = key.Substring( dot + 1 );

				if( m_Values.TryGetValue( shortKey, out value ) )
					return true;
			}

			value = null;
			return false;
		}

		public static bool Get( string key, bool defaultValue )
		{
			EnsureLoaded();

			string value;

			if( TryGetValue( key, out value ) )
			{
				bool parsed;

				if( Boolean.TryParse( value, out parsed ) )
					return parsed;
			}

			return defaultValue;
		}
	}
}
