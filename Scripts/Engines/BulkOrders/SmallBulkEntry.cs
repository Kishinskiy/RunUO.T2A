using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Server.Engines.Craft;
using Server.Items;

namespace Server.Engines.BulkOrders
{
	public class SmallBulkEntry
	{
		private Type m_Type;
		private int m_Number;
		private int m_Graphic;
		private int m_Hue;

		public Type Type{ get{ return m_Type; } }
		public int Number{ get{ return m_Number; } set{ m_Number = value; } }
		public int Graphic{ get{ return m_Graphic; } }
		public int Hue{ get{ return m_Hue; } }

		public SmallBulkEntry( Type type, int number, int graphic ) : this( type, number, graphic, 0 )
		{
		}

		public SmallBulkEntry( Type type, int number, int graphic, int hue )
		{
			m_Type = type;
			m_Number = number;
			m_Graphic = graphic;
			m_Hue = hue;
		}

		#region Small BOD entry sets
		public static SmallBulkEntry[] BlacksmithWeapons{ get{ return GetEntries( "Blacksmith", "weapons" ); } }
		public static SmallBulkEntry[] BlacksmithArmor{ get{ return GetEntries( "Blacksmith", "armor" ); } }
		public static SmallBulkEntry[] TailorCloth{ get{ return GetEntries( "Tailoring", "cloth" ); } }
		public static SmallBulkEntry[] TailorLeather{ get{ return GetEntries( "Tailoring", "leather" ); } }

		public static SmallBulkEntry[] AlchemySmalls{ get{ return GetEntries( "Alchemy", "smalls" ); } }
		public static SmallBulkEntry[] InscriptionSmalls{ get{ return GetEntries( "Inscription", "smalls" ); } }
		public static SmallBulkEntry[] TinkeringSmalls{ get{ return GetEntries( "Tinkering", "smalls" ); } }
		public static SmallBulkEntry[] TinkeringSmallsRegular{ get{ return GetEntries( "Tinkering", "smallsregular" ); } }
		public static SmallBulkEntry[] FletchingSmalls{ get{ return GetEntries( "Fletching", "smalls" ); } }
		public static SmallBulkEntry[] FletchingSmallsRegular{ get{ return GetEntries( "Fletching", "smallsregular" ); } }
		public static SmallBulkEntry[] CarpentrySmalls{ get{ return GetEntries( "Carpentry", "smalls" ); } }
		public static SmallBulkEntry[] CookingSmalls{ get{ return GetEntries( "Cooking", "smalls" ); } }
		public static SmallBulkEntry[] CookingSmallsRegular{ get{ return GetEntries( "Cooking", "smallsregular" ); } }
		#endregion

		private static Hashtable m_Cache;

		public static SmallBulkEntry[] GetEntries( string type, string name )
		{
			if ( m_Cache == null )
				m_Cache = new Hashtable();

			Hashtable table = (Hashtable)m_Cache[type];

			if ( table == null )
				m_Cache[type] = table = new Hashtable();

			SmallBulkEntry[] entries = (SmallBulkEntry[])table[name];

			if ( entries == null )
				table[name] = entries = LoadEntries( type, name );

			return entries;
		}

		public static SmallBulkEntry[] LoadEntries( string type, string name )
		{
			return LoadEntriesFromFile( String.Format( "Data/Bulk Orders/{0}/{1}.cfg", type, name ), type );
		}

		public static SmallBulkEntry[] LoadEntries( string path )
		{
			return LoadEntriesFromFile( path, null );
		}

		private static Type ResolveType( string name, string profession )
		{
			if ( name == null )
				return null;

			name = name.Trim();

			switch ( name )
			{
				case "SmithyHammer": name = "SmithHammer"; break;
				case "Spoon": name = "SpoonLeft"; break;
				case "Fork": name = "ForkLeft"; break;
				case "Knife": name = "KnifeLeft"; break;
				case "MagicUntrapScroll": name = "MagicUnTrapScroll"; break;
				case "FlameStrikeScroll": name = "FlamestrikeScroll"; break;
			}

			Type type = ScriptCompiler.FindTypeByName( name );

			if ( type == null || !typeof( Item ).IsAssignableFrom( type ) )
				return null;

			CraftSystem system = GetCraftSystem( profession );

			if ( system != null && system.CraftItems.SearchFor( type ) == null )
				return null;

			return type;
		}

		private static CraftSystem GetCraftSystem( string profession )
		{
			switch ( profession )
			{
				case "Blacksmith": return DefBlacksmithy.CraftSystem;
				case "Tailoring": return DefTailoring.CraftSystem;
				case "Alchemy": return DefAlchemy.CraftSystem;
				case "Inscription": return DefInscription.CraftSystem;
				case "Tinkering": return DefTinkering.CraftSystem;
				case "Fletching": return DefBowFletching.CraftSystem;
				case "Carpentry": return DefCarpentry.CraftSystem;
				case "Cooking": return DefCooking.CraftSystem;
			}

			return null;
		}

		public static SmallBulkEntry[] LoadEntriesFromFile( string path, string profession )
		{
			path = Path.Combine( Core.BaseDirectory, path );

			List<SmallBulkEntry> list = new List<SmallBulkEntry>();

			if ( File.Exists( path ) )
			{
				using ( StreamReader ip = new StreamReader( path ) )
				{
					string line;

					while ( (line = ip.ReadLine()) != null )
					{
						string trimmed = line.Trim();

						if ( trimmed.Length == 0 || trimmed.StartsWith( "#" ) )
							continue;

						try
						{
							string[] split;

							if ( trimmed.IndexOf( ',' ) >= 0 )
								split = trimmed.Split( ',' );
							else
								split = trimmed.Split( new char[] { '\t', ' ' }, StringSplitOptions.RemoveEmptyEntries );

							if ( split.Length < 2 )
								continue;

							Type type = ResolveType( split[0], profession );
							int graphic = Utility.ToInt32( split[1].Trim() );

							if ( type != null && graphic > 0 )
							{
								int number = graphic < 0x4000 ? 1020000 + graphic : 1078872 + graphic;
								int hue = 0;

								if ( split.Length >= 3 && split[2].Trim().Length > 0 )
									number = Utility.ToInt32( split[2].Trim() );

								if ( split.Length >= 4 && split[3].Trim().Length > 0 )
									hue = Utility.ToInt32( split[3].Trim() );

								list.Add( new SmallBulkEntry( type, number, graphic, hue ) );
							}
						}
						catch
						{
						}
					}
				}
			}

			return list.ToArray();
		}
	}
}
