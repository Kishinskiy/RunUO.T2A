using System;
using System.Collections.Generic;
using System.IO;
using Server;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.MercenarySystem
{
	public class FallenMercenaryData
	{
		public string OwnerAccount { get; set; }
		public string MercName { get; set; }
		public MercenaryClass Class { get; set; }
		public int Level { get; set; }
		public int Exp { get; set; }
		public int NextLevelExperience { get; set; }
		public int PurchasePrice { get; set; }
		public int RaceIndex { get; set; }
		public bool Female { get; set; }
		public List<Item> EquippedItems { get; set; }

		public FallenMercenaryData()
		{
			EquippedItems = new List<Item>();
		}

		public void Serialize( GenericWriter writer )
		{
			writer.Write( OwnerAccount );
			writer.Write( MercName );
			writer.Write( (int)Class );
			writer.Write( Level );
			writer.Write( Exp );
			writer.Write( NextLevelExperience );
			writer.Write( PurchasePrice );
			writer.Write( RaceIndex );
			writer.Write( Female );
			writer.Write( EquippedItems.Count );

			for ( int i = 0; i < EquippedItems.Count; ++i )
				writer.Write( EquippedItems[i] );
		}

		public static FallenMercenaryData Deserialize( GenericReader reader, int version )
		{
			FallenMercenaryData data = new FallenMercenaryData();
			data.OwnerAccount = reader.ReadString();
			data.MercName = reader.ReadString();
			data.Class = MercenaryClassUtility.FromSerializedValue( reader.ReadInt() );
			data.Level = reader.ReadInt();
			data.Exp = reader.ReadInt();

			if ( version >= 2 )
			{
				data.NextLevelExperience = reader.ReadInt();
				data.PurchasePrice = reader.ReadInt();

				if ( version >= 3 )
				{
					data.RaceIndex = reader.ReadInt();
					data.Female = reader.ReadBool();
				}
				else
				{
					data.RaceIndex = Race.Human.RaceIndex;
				}
			}
			else
			{
				data.NextLevelExperience = (int)( 500 * Math.Pow( 1.8, Math.Max( 0, data.Level - 1 ) ) );
				data.PurchasePrice = MercenaryContract.GetPurchasePrice( data.Class, data.Level );
				data.RaceIndex = Race.Human.RaceIndex;
			}

			int itemCount = reader.ReadInt();
			data.EquippedItems = new List<Item>();

			for ( int i = 0; i < itemCount; ++i )
			{
				Item item = reader.ReadItem();

				if ( item != null && !item.Deleted )
					data.EquippedItems.Add( item );
			}

			return data;
		}
	}

	public static class MercenaryRescueSystem
	{
		private static readonly string _savePath = Path.Combine( Core.BaseDirectory, "Saves", "Custom", "MercenaryRescue.bin" );

		private static readonly Dictionary<string, List<FallenMercenaryData>> _rescueRoster
			= new Dictionary<string, List<FallenMercenaryData>>();
		private static bool _initialized;

		public static void Initialize()
		{
			if ( _initialized )
				return;

			_initialized = true;
			EventSink.WorldSave += e => Save();
			EventSink.Shutdown += e => Save();
			Load();
		}

		public static void HandleCreatureDeath( Mobile victim, Container corpse )
		{
			if ( victim == null )
				return;

			AwardKillExperience( victim );

			BaseMercenary merc = victim as BaseMercenary;

			if ( merc == null || merc.Deleted )
				return;

			PlayerMobile pm = merc.ControlMaster as PlayerMobile;

			if ( pm == null || pm.Account == null )
				return;

			string accName = pm.Account.Username.ToLowerInvariant().Trim();

			FallenMercenaryData fallenData = new FallenMercenaryData
			{
				OwnerAccount = accName,
				MercName = merc.RawName,
				Class = merc.Class,
				Level = merc.MercLevel,
				Exp = merc.MercExp,
				NextLevelExperience = merc.NextLevelExperience,
				PurchasePrice = MercenaryContract.GetPurchasePrice( merc.Class, merc.MercLevel ),
				RaceIndex = merc.Race != null ? merc.Race.RaceIndex : Race.Human.RaceIndex,
				Female = merc.Female
			};

			List<Item> ownedItems = new List<Item>( merc.Items );

			foreach ( Item item in ownedItems )
			{
				if ( item != null && !item.Deleted )
				{
					item.Movable = true;
					fallenData.EquippedItems.Add( item );
					item.Internalize();
				}
			}

			ClearCorpse( corpse );

			if ( !_rescueRoster.TryGetValue( accName, out List<FallenMercenaryData> list ) )
			{
				list = new List<FallenMercenaryData>();
				_rescueRoster[accName] = list;
			}

			list.Add( fallenData );

			pm.PlaySound( 0x5C3 );
			pm.SendMessage( 0x22, String.Format( "[Гильдия Наёмников]: Ваш спутник {0} пал в бою! Его снаряжение и душа спасены Вербовщиками. Вы можете выкупить его у любого Капитана Наёмников в городах.", merc.Name ) );

			Timer.DelayCall( TimeSpan.FromMilliseconds( 50 ), () =>
			{
				if ( merc != null && !merc.Deleted )
					merc.Delete();
			} );
		}

		private static void ClearCorpse( Container corpse )
		{
			if ( corpse == null || corpse.Deleted )
				return;

			List<Item> items = new List<Item>( corpse.Items );

			foreach ( Item item in items )
			{
				if ( item != null && !item.Deleted )
					item.Delete();
			}
		}

		private static void AwardKillExperience( Mobile creature )
		{
			BaseCreature killed = creature as BaseCreature;

			if ( killed == null || killed.DamageEntries == null )
				return;

			for ( int i = 0; i < killed.DamageEntries.Count; ++i )
			{
				DamageEntry entry = killed.DamageEntries[i];
				BaseMercenary mercenary = entry.Damager as BaseMercenary;

				if ( entry.HasExpired || mercenary == null || mercenary.Deleted || !mercenary.Controlled ||
					!( mercenary.ControlMaster is PlayerMobile ) )
					continue;

				mercenary.AwardExperience( Math.Max( 15, killed.HitsMax / 3 ) );
			}
		}

		public static BaseMercenary RestoreMercenary( PlayerMobile owner, FallenMercenaryData data )
		{
			if ( owner == null || data == null || owner.Deleted || !owner.Alive )
				return null;

			BaseMercenary merc = new BaseMercenary( data.Class );
			merc.RestoreAppearance( data.RaceIndex, data.Female );
			merc.Name = data.MercName;
			merc.RestoreProgression( data.Level, data.Exp, data.NextLevelExperience );

			List<Item> starterItems = new List<Item>( merc.Items );

			foreach ( Item item in starterItems )
			{
				if ( item != null && !item.Deleted )
					item.Delete();
			}

			foreach ( Item item in data.EquippedItems )
			{
				if ( item != null && !item.Deleted )
				{
					item.Movable = true;
					merc.AddItem( item );
				}
			}

			Container pack = merc.Backpack;

			if ( pack != null )
			{
				List<Item> packItems = new List<Item>( pack.Items );

				foreach ( Item item in packItems )
				{
					if ( item != null && !item.Deleted &&
						item.Layer != Layer.Invalid && item.Layer != Layer.Backpack && item.Layer <= Layer.LastUserValid )
					{
						merc.EquipItem( item );
					}
				}
			}

			if ( merc.Class == MercenaryClass.Thief && merc.Backpack != null && merc.Backpack.FindItemByType( typeof( Lockpick ) ) == null )
				merc.PackItem( new Lockpick( MercenaryCommands.StarterLockpickAmount ) );

			if ( merc.Class == MercenaryClass.Bard )
				merc.EnsureBardInstrument();

			merc.MoveToWorld( owner.Location, owner.Map );

			if ( !merc.SetControlMaster( owner ) )
			{
				merc.Delete();
				return null;
			}

			merc.ControlTarget = owner;
			merc.ControlOrder = OrderType.Follow;
			return merc;
		}

		public static void Save()
		{
			try
			{
				string folder = Path.GetDirectoryName( _savePath );

				if ( !Directory.Exists( folder ) )
					Directory.CreateDirectory( folder );

				BinaryFileWriter writer = new BinaryFileWriter( _savePath, true );

				try
				{
					writer.Write( (int)3 );
					writer.Write( _rescueRoster.Count );

					foreach ( KeyValuePair<string, List<FallenMercenaryData>> kvp in _rescueRoster )
					{
						writer.Write( kvp.Key );
						writer.Write( kvp.Value.Count );

						for ( int i = 0; i < kvp.Value.Count; ++i )
							kvp.Value[i].Serialize( writer );
					}
				}
				finally
				{
					writer.Close();
				}
			}
			catch ( Exception ex )
			{
				Console.WriteLine( "[MercenaryRescueSystem] Save failed: {0}", ex );
			}
		}

		public static void Load()
		{
			_rescueRoster.Clear();

			if ( !File.Exists( _savePath ) )
				return;

			try
			{
				using ( FileStream stream = new FileStream( _savePath, FileMode.Open, FileAccess.Read, FileShare.Read ) )
				{
					using ( BinaryReader binReader = new BinaryReader( stream ) )
					{
						GenericReader reader = new BinaryFileReader( binReader );
						int version = reader.ReadInt();

						if ( version < 1 || version > 3 )
							return;

						int accountCount = reader.ReadInt();

						for ( int i = 0; i < accountCount; ++i )
						{
							string accName = reader.ReadString();
							int mercCount = reader.ReadInt();
							List<FallenMercenaryData> list = new List<FallenMercenaryData>();

							for ( int j = 0; j < mercCount; ++j )
							{
								FallenMercenaryData data = FallenMercenaryData.Deserialize( reader, version );
								data.PurchasePrice = MercenaryContract.GetPurchasePrice( data.Class, data.Level );
								list.Add( data );
							}

							_rescueRoster[accName] = list;
						}
					}
				}
			}
			catch ( Exception ex )
			{
				Console.WriteLine( "[MercenaryRescueSystem] Load failed: {0}", ex );
			}
		}

		public static List<FallenMercenaryData> GetFallenMercenaries( PlayerMobile pm )
		{
			if ( pm == null || pm.Account == null )
				return null;

			string accName = pm.Account.Username.ToLowerInvariant().Trim();
			_rescueRoster.TryGetValue( accName, out List<FallenMercenaryData> list );
			return list;
		}

		public static bool RemoveFromRoster( PlayerMobile pm, FallenMercenaryData data )
		{
			if ( pm == null || pm.Account == null || data == null )
				return false;

			string accName = pm.Account.Username.ToLowerInvariant().Trim();

			if ( _rescueRoster.TryGetValue( accName, out List<FallenMercenaryData> list ) )
			{
				bool removed = list.Remove( data );

				if ( list.Count == 0 )
					_rescueRoster.Remove( accName );

				return removed;
			}

			return false;
		}
	}
}
