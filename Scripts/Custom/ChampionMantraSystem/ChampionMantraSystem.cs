using System;
using System.IO;
using Server;
using Server.Commands;
using Server.Mobiles;
using Server.Network;

namespace Server.Engines.CannedEvil
{
	public class ChampionMantraSystem
	{
		private static Timer m_WatchdogTimer;
		private static bool m_FirstGenHandled = false;

		private static readonly string m_FirstGenMarker = Path.Combine(
			Core.BaseDirectory,
			Path.Combine( "Saves", Path.Combine( "Custom", "ChampionMantraSystem.initialized" ) ) );

		public static void Configure()
		{
			EventSink.WorldLoad += OnWorldLoad;
		}

		public static void Initialize()
		{
			EventSink.Speech += OnPlayerSpeech;

			Timer.DelayCall( TimeSpan.FromSeconds( 1.0 ), new TimerCallback( DeactivateAllOnFirstGen ) );

			// Команда для принудительного перевода всех алтарей в режим мантры.
			CommandSystem.Register( "SyncMantraAltar", AccessLevel.GameMaster, new CommandEventHandler( SyncMantraAltar_OnCommand ) );

			// Фоновая проверка, чтобы никакой другой скрипт не включил авто-рестарт алтарей.
			m_WatchdogTimer = Timer.DelayCall( TimeSpan.FromMinutes( 1.0 ), TimeSpan.FromMinutes( 1.0 ), new TimerCallback( EnforceMantraRules ) );
		}

		private static void SyncMantraAltar_OnCommand( CommandEventArgs e )
		{
			EnforceMantraRules();
			e.Mobile.SendMessage( 0x58, "Все алтари чемпионов переведены в режим пробуждения по мантре (AutoRestart отключен)." );
		}

		private static void DeactivateAllOnFirstGen()
		{
			// При первой загрузке после установки системы усыпляем все алтари.
			// Маркер нужен, чтобы не сбрасывать активные алтари при каждом перезапуске.
			if ( !File.Exists( m_FirstGenMarker ) && !m_FirstGenHandled )
			{
				m_FirstGenHandled = true;
				ForceSleepAllAltars();

				try
				{
					string directory = Path.GetDirectoryName( m_FirstGenMarker );

					if ( !string.IsNullOrEmpty( directory ) && !Directory.Exists( directory ) )
						Directory.CreateDirectory( directory );

					File.WriteAllText( m_FirstGenMarker, DateTime.UtcNow.ToString( "o" ) );
				}
				catch
				{
				}

				Console.WriteLine( "ChampionMantraSystem: Первая генерация мира — все алтари чемпионов переведены в неактивный режим." );
			}
		}

		public static void ForceSleepAllAltars()
		{
			if ( ChampionSpawn.AllSpawns == null )
				return;

			foreach ( ChampionSpawn spawn in ChampionSpawn.AllSpawns )
			{
				if ( spawn == null || spawn.Deleted )
					continue;

				spawn.AutoRestart = false;

				if ( spawn.Active )
					spawn.Active = false;
			}
		}

		private static void OnWorldLoad()
		{
			EnforceMantraRules();
		}

		/// <summary>
		/// Отключает автоматический запуск у всех алтарей, оставляя только пробуждение по мантре.
		/// </summary>
		public static void EnforceMantraRules()
		{
			if ( ChampionSpawn.AllSpawns == null )
				return;

			foreach ( ChampionSpawn spawn in ChampionSpawn.AllSpawns )
			{
				if ( spawn == null || spawn.Deleted )
					continue;

				if ( spawn.AutoRestart )
					spawn.AutoRestart = false;
			}
		}

		private static void OnPlayerSpeech( SpeechEventArgs e )
		{
			PlayerMobile pm = e.Mobile as PlayerMobile;

			if ( pm == null || !pm.Alive || pm.Map == null || string.IsNullOrWhiteSpace( e.Speech ) )
				return;

			string text = e.Speech.Trim();

			foreach ( ChampionSpawn spawn in ChampionSpawn.AllSpawns )
			{
				if ( spawn == null || spawn.Deleted || spawn.Active || pm.Map != spawn.Map || !pm.InRange( spawn.Location, 5 ) )
					continue;

				string requiredMantra = GetRequiredMantra( spawn.Type );

				if ( requiredMantra != null && string.Equals( text, requiredMantra, StringComparison.OrdinalIgnoreCase ) )
				{
					e.Blocked = true;

					// Проверка кулдауна после убийства чемпиона.
					if ( spawn.RestartTime != DateTime.MinValue && DateTime.Now < spawn.RestartTime )
					{
						pm.SendMessage( 0x22, "Алтарь находится на стадии перезарядки. Сейчас пробудить его может только Рыцарь Доблести (Knight of Valor)." );
						continue;
					}

					spawn.AutoRestart = false;
					spawn.Active = true;

					pm.PlaySound( 0x243 );
					Effects.SendLocationEffect( spawn.Location, spawn.Map, 0x3709, 30, 10, 1161, 0 );
					pm.FixedParticles( 0x375A, 9, 20, 5027, EffectLayer.Waist );

					spawn.PublicOverheadMessage( MessageType.Regular, 0x35, false, "*Мантра принята древними силами*" );

					string spawnName = GetSpawnName( spawn );
					pm.SendMessage( 0x58, String.Format( "[Алтарь {0}]: Заклинание сработало! Первая волна монстров пробуждается...", spawnName ) );
					break;
				}
			}
		}

		private static string GetSpawnName( ChampionSpawn spawn )
		{
			if ( !string.IsNullOrEmpty( spawn.SpawnName ) )
				return spawn.SpawnName;

			int index = (int)spawn.Type;

			if ( index >= 0 && index < ChampionSpawnInfo.Table.Length )
				return ChampionSpawnInfo.GetInfo( spawn.Type ).Name;

			return "Champion";
		}

		public static string GetRequiredMantra( ChampionSpawnType type )
		{
			switch ( type )
			{
				case ChampionSpawnType.UnholyTerror: return "corp por";
				case ChampionSpawnType.VerminHorde: return "des mani";
				case ChampionSpawnType.ColdBlood: return "an ex por";
				case ChampionSpawnType.Abyss: return "kal vas flam";
				case ChampionSpawnType.Arachnid: return "an mani";
				case ChampionSpawnType.ForestLord: return "vas corp sanct";
				case ChampionSpawnType.Acid: return "in vas por";
				default: return null;
			}
		}
	}
}
