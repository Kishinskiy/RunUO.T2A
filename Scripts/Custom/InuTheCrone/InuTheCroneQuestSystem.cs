using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Server;
using Server.Commands;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.InuTheCrone
{
	public static class InuTheCroneQuestSystem
	{
		public const int NotStarted = 0;
		public const int FindOdda = 1;
		public const int FindTablet = 2;
		public const int ReturnToOdda = 3;
		public const int SpeakYrigor = 4;
		public const int TalkToKurai = 5;
		public const int Completed = 6;

		public const string SecretPassword = "charvory";
		public const string CipherRunes = "KWYBCE";
		public const string CipherAnswer = "yrigor";
		public const string InuWispWords = "manifestationsofwisdom";

		private static readonly Point3D InuLocation = new Point3D( 1422, 1690, 0 );
		private static readonly Point3D KuraiLocation = new Point3D( 1420, 1690, 0 );
		private static readonly Point3D OddaLocation = new Point3D( 3795, 1279, 0 );
		private static readonly Point3D TabletLocation = new Point3D( 1168, 2640, 0 );
		private static readonly Point3D SewerSignLocation = new Point3D( 6049, 1430, 20 );
		private const int SewerSignRange = 3;
		private const int NpcTalkRange = 6;

		private static readonly string SavePath = Path.Combine( Core.BaseDirectory, "Saves/Custom/InuTheCroneQuest.bin" );
		private static readonly Dictionary<Serial, int> m_Progress = new Dictionary<Serial, int>();

		private static InuCrone m_Inu;
		private static KuraiKabuto m_Kurai;
		private static OddaTheScribe m_Odda;
		private static InuRuneTablet m_Tablet;

		public static bool Enabled
		{
			get { return InuTheCroneConfig.Get( "InuTheCrone.Enabled", true ); }
		}

		public static void Initialize()
		{
			CommandSystem.Register( "InuQuest", AccessLevel.Player, new CommandEventHandler( InuQuest_OnCommand ) );
			CommandSystem.Register( "InuQuestReset", AccessLevel.GameMaster, new CommandEventHandler( InuQuestReset_OnCommand ) );
			CommandSystem.Register( "InuQuestComplete", AccessLevel.GameMaster, new CommandEventHandler( InuQuestComplete_OnCommand ) );
			CommandSystem.Register( "SpawnInuQuest", AccessLevel.Administrator, new CommandEventHandler( SpawnInuQuest_OnCommand ) );

			EventSink.Speech += OnSpeech;
			EventSink.WorldSave += e => Save();
			EventSink.Shutdown += e => Save();
			EventSink.ServerStarted += OnServerStarted;
		}

		private static void OnServerStarted()
		{
			Load();

			if ( !Enabled )
				RemoveWorld();
			else
				ResolveWorld();
		}

		public static void ResolveWorld()
		{
			if ( !Enabled )
			{
				RemoveWorld();
				return;
			}

			if ( m_Inu == null || m_Inu.Deleted )
				m_Inu = FindMobile<InuCrone>();

			if ( m_Kurai == null || m_Kurai.Deleted )
				m_Kurai = FindMobile<KuraiKabuto>();

			if ( m_Odda == null || m_Odda.Deleted )
				m_Odda = FindMobile<OddaTheScribe>();

			if ( m_Tablet == null || m_Tablet.Deleted )
			{
				m_Tablet = null;

				foreach ( Item item in World.Items.Values )
				{
					if ( item is InuRuneTablet && !item.Deleted )
					{
						m_Tablet = (InuRuneTablet)item;
						break;
					}
				}
			}
		}

		public static void EnsureWorld()
		{
			if ( !Enabled )
			{
				RemoveWorld();
				return;
			}

			Map map = Map.Felucca;

			if ( map == null || map == Map.Internal )
				return;

			ResolveWorld();

			if ( m_Inu == null || m_Inu.Deleted )
			{
				m_Inu = new InuCrone();
				m_Inu.MoveToWorld( InuLocation, map );
			}

			if ( m_Kurai == null || m_Kurai.Deleted )
			{
				m_Kurai = new KuraiKabuto();
				m_Kurai.MoveToWorld( KuraiLocation, map );
			}

			if ( m_Odda == null || m_Odda.Deleted )
			{
				m_Odda = new OddaTheScribe();
				m_Odda.MoveToWorld( OddaLocation, map );
			}

			if ( m_Tablet == null || m_Tablet.Deleted )
			{
				m_Tablet = new InuRuneTablet();
				m_Tablet.MoveToWorld( TabletLocation, map );
			}
		}

		private static T FindMobile<T>() where T : Mobile
		{
			foreach ( Mobile m in World.Mobiles.Values )
			{
				if ( m is T && !m.Deleted )
					return (T)m;
			}

			return null;
		}

		public static void RemoveWorld()
		{
			List<Mobile> mobiles = new List<Mobile>();
			List<Item> items = new List<Item>();

			foreach ( Mobile m in World.Mobiles.Values )
			{
				if ( !m.Deleted && ( m is InuCrone || m is KuraiKabuto || m is OddaTheScribe ) )
					mobiles.Add( m );
			}

			foreach ( Item item in World.Items.Values )
			{
				if ( !item.Deleted && item is InuRuneTablet )
					items.Add( item );
			}

			for ( int i = 0; i < mobiles.Count; ++i )
				mobiles[i].Delete();

			for ( int i = 0; i < items.Count; ++i )
				items[i].Delete();

			m_Inu = null;
			m_Kurai = null;
			m_Odda = null;
			m_Tablet = null;
		}

		public static int GetStage( Mobile m )
		{
			if ( m == null )
				return NotStarted;

			int stage;

			if ( m_Progress.TryGetValue( m.Serial, out stage ) )
				return stage;

			return NotStarted;
		}

		private static void SetStage( Mobile m, int stage )
		{
			if ( m == null )
				return;

			m_Progress[m.Serial] = stage;
			Save();
		}

		public static bool HasLearnedPassword( Mobile m )
		{
			return GetStage( m ) >= Completed;
		}

		private static void OnSpeech( SpeechEventArgs e )
		{
			if ( e.Handled || !Enabled )
				return;

			Mobile from = e.Mobile;

			if ( from == null || !from.Player || !from.Alive || from.Map != Map.Felucca )
				return;

			string speech = e.Speech == null ? String.Empty : e.Speech.Trim();

			if ( speech.Length == 0 )
				return;

			string lower = speech.ToLowerInvariant();

			if ( from.InRange( SewerSignLocation, SewerSignRange ) && lower.IndexOf( SecretPassword, StringComparison.OrdinalIgnoreCase ) >= 0 )
			{
				if ( !HasLearnedPassword( from ) )
				{
					e.Handled = true;
					from.PlaySound( 0x5C3 );
					from.SendMessage( 0x22, "Знак на стене безмолвствует. Вы ещё не узнали тайное слово у Ину Вещуньи и её жука." );
				}

				return;
			}

			if ( m_Inu != null && !m_Inu.Deleted && from.InRange( m_Inu.Location, NpcTalkRange ) )
			{
				if ( IsNujelMention( lower ) )
				{
					e.Handled = true;
					SendNujelHint( from );
					return;
				}

				if ( lower.IndexOf( CipherAnswer, StringComparison.OrdinalIgnoreCase ) >= 0 )
				{
					e.Handled = true;
					ProcessYrigor( from );
					return;
				}

				if ( lower.Contains( "ину" ) || lower.Contains( "inu" ) )
				{
					e.Handled = true;
					InteractInu( from );
					return;
				}
			}

			if ( m_Odda != null && !m_Odda.Deleted && from.InRange( m_Odda.Location, NpcTalkRange ) )
			{
				if ( lower.Contains( "одда" ) || lower.Contains( "одду" ) || lower.Contains( "odda" ) || lower.Contains( "нужельм" ) )
				{
					e.Handled = true;
					InteractOdda( from );
					return;
				}
			}

			if ( m_Kurai != null && !m_Kurai.Deleted && from.InRange( m_Kurai.Location, NpcTalkRange ) )
			{
				if ( lower.Contains( "курай" ) || lower.Contains( "kurai" ) || lower.Contains( "кабуто" ) || lower.Contains( "kabuto" ) )
				{
					e.Handled = true;
					InteractKurai( from );
					return;
				}
			}
		}

		private static bool IsNujelMention( string lower )
		{
			return lower.IndexOf( "нужельм", StringComparison.OrdinalIgnoreCase ) >= 0
				|| lower.IndexOf( "нуджельм", StringComparison.OrdinalIgnoreCase ) >= 0
				|| lower.IndexOf( "нуджелм", StringComparison.OrdinalIgnoreCase ) >= 0
				|| lower.IndexOf( "nujel", StringComparison.OrdinalIgnoreCase ) >= 0;
		}

		private static void SendNujelHint( Mobile from )
		{
			from.SendMessage( 0x35, "Ину кивает: «Нужельм — город-остров, окружённый водой. Общественные лунные врата туда не ведут: найми корабль в порту, используй руну с реколлом или попроси мага открыть гейт. Одда ждёт у доков, в точке 3795, 1279»." );
		}

		private static void ProcessYrigor( Mobile from )
		{
			int stage = GetStage( from );

			if ( stage < SpeakYrigor )
			{
				from.SendMessage( 0x22, "Ину качает головой: «Ты ещё не готов произнести это слово. Сначала разгадай руны»." );
				return;
			}

			if ( stage == SpeakYrigor )
			{
				SetStage( from, TalkToKurai );
				from.PlaySound( 0x5C3 );
				from.SendMessage( 0x35, "Ину вздрагивает и улыбается: «Yrigor... Да. Тогда слушай: Manifestations of Wisdom. Это слово откроет туман красному духу. А теперь... если меня уведут, найди моего жука Курая Кабуто. Он запомнил последнее слово похитителей. Спроси его о том, что он слышал»." );
				return;
			}

			if ( stage >= TalkToKurai )
				from.SendMessage( 0x35, "Ину тихо шепчет: «Слово уже прозвучало. Теперь поговори с Кураем Кабуто»." );
		}

		public static void InteractInu( Mobile from )
		{
			if ( from == null || !from.Player || !from.Alive || !Enabled )
				return;

			int stage = GetStage( from );

			if ( stage == NotStarted )
			{
				SetStage( from, FindOdda );
				from.SendMessage( 0x35, "Ину поднимает мутные глаза: «Слова... слова повсюду, но не всякое слово стоит произносить. В Нужельме, у доков, живёт Одда. Она считает буквы лучше, чем я помню имена. Найди её и спроси о руне с добрым и злым словом. Нужельм — город-остров: общественные лунные врата туда не ведут, так что найми корабль, возьми руну с реколлом или попроси мага открыть гейт»." );
				from.SendMessage( 0x3B2, "Задание начато: найдите Одду у доков Нужельма (3795, 1279). Нужельм — остров, лунные врата туда не ведут: нужен корабль, руна с реколлом или гейт." );
				return;
			}

			switch ( stage )
			{
				case FindOdda:
					from.SendMessage( 0x35, "Ину бормочет: «Одда... доки Нужельма. Ступай, она уже ждёт вестей от меня. Нужельм — остров: лунные врата туда не ведут, нужен корабль, руна с реколлом или гейт»." );
					break;
				case FindTablet:
					from.SendMessage( 0x35, "Ину качает головой: «Одда умеет читать старые руны. Не возвращайся ко мне, пока не поговоришь с ней»." );
					break;
				case ReturnToOdda:
					from.SendMessage( 0x35, "Ину улыбается: «Ты уже нашёл руны? Тогда покажи их Одде. Она сложит буквы»." );
					break;
				case SpeakYrigor:
					from.SendMessage( 0x35, "Ину прикрывает глаза: «Одда уже назвала тебе слово? Скажи его мне»." );
					break;
				case TalkToKurai:
					from.SendMessage( 0x35, "Ину указывает на жука рядом: «Курай Кабуто помнит, что шептали похитители. Спроси его»." );
					break;
				case Completed:
					from.SendMessage( 0x35, "Ину тихо смеётся: «Тайное слово уже при тебе. Ступай к знаку в канализации Британии»." );
					break;
			}
		}

		public static void InteractOdda( Mobile from )
		{
			if ( from == null || !from.Player || !from.Alive || !Enabled )
				return;

			int stage = GetStage( from );

			if ( stage == NotStarted )
			{
				from.SendMessage( 0x22, "Одда не поднимает глаз от книги: «Я не разговариваю с теми, кто не пришёл от Ину. Сначала навести старую вещунью у Первого банка Британии»." );
				return;
			}

			if ( stage == FindOdda )
			{
				SetStage( from, FindTablet );
				from.SendMessage( 0x35, "Одда отрывает взгляд от книги: «Ину? Да, она видит то, что скрыто. Если она послала тебя, вот моя просьба. Чуть к западу от входа в Дестард, в старой хижине дикарей, лежит каменная табличка «Studies: The Shattering». Принеси мне хотя бы её руны — я сумею сложить их с буквами Нужельма. Ищи у 1168, 2640»." );
				from.SendMessage( 0x3B2, "Задание обновлено: найдите и прочитайте каменную табличку возле Дестарда (1168, 2640)." );
				return;
			}

			if ( stage == FindTablet )
			{
				from.SendMessage( 0x35, "Одда нетерпеливо постукивает пером: «Табличка у старой хижины дикарей рядом с Дестардом, координаты 1168, 2640. Прочитайте руны и возвращайтесь»." );
				return;
			}

			if ( stage == ReturnToOdda )
			{
				SetStage( from, SpeakYrigor );
				from.SendMessage( 0x35, "Одда шепчет: «Доброе и злое слово... N-U-J-E-L-M. Складываем буквы по порядку с K-W-Y-B-C-E: K+N=Y, W+U=R, Y+J=I, B+E=G, C+L=O, E+M=R. Получается YRIGOR. Скажи это Ину — и она ответит»." );
				from.SendMessage( 0x3B2, "Задание обновлено: вернитесь к Ину у банка Британии и произнесите слово «yrigor»." );
				return;
			}

			if ( stage == SpeakYrigor )
			{
				from.SendMessage( 0x35, "Одда кивает: «Скажи Ину слово YRIGOR. Только произнеси его рядом с ней»." );
				return;
			}

			if ( stage == TalkToKurai )
			{
				from.SendMessage( 0x35, "Одда хмурится: «Ину замолчала? Тогда всё серьёзно. Её жук Курай Кабуто сидит у банка Британии. Он помнит последние слова похитителей»." );
				return;
			}

			from.SendMessage( 0x35, "Одда улыбается: «Слово уже твоё. Ступай к знаку в канализации Британии, и да хранят тебя буквы»." );
		}

		public static void ReadTablet( Mobile from )
		{
			if ( from == null || !from.Player || !from.Alive || !Enabled )
				return;

			int stage = GetStage( from );

			from.SendMessage( 0x35, "На каменной табличке выцарапаны руны: {0}. Внизу приписка: «Сложи с буквами Нужельма — и узнаешь, что скрывает доброе и злое слово».", CipherRunes );

			if ( stage == FindTablet )
			{
				SetStage( from, ReturnToOdda );
				from.SendMessage( 0x3B2, "Руны переписаны: {0}. Возвращайтесь к Одде у доков Нужельма (3795, 1279).", CipherRunes );
			}
			else if ( stage < FindTablet )
			{
				from.SendMessage( 0x22, "Руны пока ничего вам не говорят. Сначала расспросите Ину и её знакомую Одду." );
			}
		}

		public static void InteractKurai( Mobile from )
		{
			if ( from == null || !from.Player || !from.Alive || !Enabled )
				return;

			int stage = GetStage( from );

			if ( stage < TalkToKurai )
			{
				from.SendMessage( 0x35, "Жук Курай Кабуто тревожно щёлкает и перебирает лапками. Кажется, он ждёт, пока Ину скажет своё слово." );
				return;
			}

			if ( stage == TalkToKurai )
			{
				SetStage( from, Completed );
				from.PlaySound( 0x4E7 );
				from.SendMessage( 0x35, "Жук щёлкает надкрыльями и выстукивает руны: C-H-A-R-V-O-R-Y. Пароль: {0}. Теперь знак в канализации Британии ответит вам." , SecretPassword );
				from.SendMessage( 0x3B2, "Пароль добавлен в журнал ([InuQuest). Знак находится в канализации Британии у рычагов (6049, 1430)." );
				GrantNote( from );
				return;
			}

			from.SendMessage( 0x35, "Курай Кабуто вновь выстукивает: {0}.", SecretPassword );
		}

		private static void GrantNote( Mobile from )
		{
			if ( from == null || from.Backpack == null )
				return;

			foreach ( Item item in from.Backpack.Items )
			{
				if ( item is InuCharvoryNote && !item.Deleted )
					return;
			}

			from.AddToBackpack( new InuCharvoryNote() );
		}

		private static void InuQuest_OnCommand( CommandEventArgs e )
		{
			if ( e.Mobile == null )
				return;

			if ( !Enabled )
			{
				e.Mobile.SendMessage( 0x22, "Квест Inu the Crone отключён в Config/InuTheCrone.cfg." );
				return;
			}

			e.Mobile.SendGump( new InuTheCroneQuestGump( e.Mobile ) );
		}

		private static void SpawnInuQuest_OnCommand( CommandEventArgs e )
		{
			if ( e.Mobile == null )
				return;

			if ( !Enabled )
			{
				e.Mobile.SendMessage( 0x22, "Квест Inu the Crone отключён в Config/InuTheCrone.cfg." );
				return;
			}

			EnsureWorld();
			e.Mobile.SendMessage( 0x35, "[InuQuest] Участники квеста заспавнены (или уже были на месте)." );
		}

		private static void InuQuestReset_OnCommand( CommandEventArgs e )
		{
			if ( e.Mobile == null )
				return;

			if ( e.Arguments.Length > 0 && String.Equals( e.Arguments[0], "all", StringComparison.OrdinalIgnoreCase ) )
			{
				m_Progress.Clear();
				Save();
				e.Mobile.SendMessage( 0x35, "[InuQuest] Прогресс всех игроков сброшен." );
				return;
			}

			Mobile target = ResolveTarget( e );

			if ( target == null )
			{
				e.Mobile.SendMessage( 0x22, "Игрок не найден. Используйте: [InuQuestReset, [InuQuestReset Имя] или [InuQuestReset all]." );
				return;
			}

			m_Progress.Remove( target.Serial );
			Save();
			e.Mobile.SendMessage( 0x35, "[InuQuest] Прогресс игрока {0} сброшен.", target.Name );
		}

		private static void InuQuestComplete_OnCommand( CommandEventArgs e )
		{
			if ( e.Mobile == null )
				return;

			Mobile target = ResolveTarget( e );

			if ( target == null )
			{
				e.Mobile.SendMessage( 0x22, "Игрок не найден. Используйте: [InuQuestComplete или [InuQuestComplete Имя]." );
				return;
			}

			SetStage( target, Completed );
			GrantNote( target );
			target.SendMessage( 0x35, "Ину Вещунья раскрыла вам тайное слово: {0}.", SecretPassword );
			e.Mobile.SendMessage( 0x35, "[InuQuest] Игроку {0} выдан пароль.", target.Name );
		}

		private static Mobile ResolveTarget( CommandEventArgs e )
		{
			if ( e.Arguments.Length == 0 )
				return e.Mobile;

			string name = String.Join( " ", e.Arguments );

			foreach ( Mobile m in World.Mobiles.Values )
			{
				if ( m is PlayerMobile && !m.Deleted && String.Equals( m.Name, name, StringComparison.OrdinalIgnoreCase ) )
					return m;
			}

			return null;
		}

		public static string GetStageHint( int stage )
		{
			switch ( stage )
			{
				case NotStarted:
					return "Поговорите с Ину Вещуньей у Первого банка Британии (1422, 1690).";
				case FindOdda:
					return "Найдите Одду у доков Нужельма (3795, 1279). Нужельм — город-остров, общественные лунные врата туда не ведут: нужен корабль, руна с реколлом или гейт.";
				case FindTablet:
					return "Найдите и прочитайте каменную табличку «Studies: The Shattering» чуть к западу от входа в Дестард (1168, 2640).";
				case ReturnToOdda:
					return "Возвращайтесь к Одде в Нужельм и покажите ей переписанные руны KWYBCE.";
				case SpeakYrigor:
					return "Вернитесь к Ину у банка Британии и произнесите рядом с ней слово «yrigor».";
				case TalkToKurai:
					return "Поговорите с жуком Кураем Кабуто рядом с Ину у банка Британии.";
				case Completed:
					return "Пароль получен. Произнесите его у знака в канализации Британии (6049, 1430).";
				default:
					return String.Empty;
			}
		}

		private static string GetStageName( int index )
		{
			switch ( index )
			{
				case 1: return "Поговорить с Ину Вещуньей у банка Британии";
				case 2: return "Найти Одду у доков Нужельма";
				case 3: return "Найти и прочитать табличку возле Дестарда";
				case 4: return "Вернуться к Одде и расшифровать руну";
				case 5: return "Произнести «yrigor» Ину";
				case 6: return "Расспросить Курая Кабуто и получить пароль";
				default: return String.Empty;
			}
		}

		public class InuTheCroneQuestGump : Gump
		{
			public InuTheCroneQuestGump( Mobile from ) : base( 50, 50 )
			{
				Closable = true;
				Dragable = true;

				int stage = GetStage( from );

				AddPage( 0 );
				AddBackground( 0, 0, 450, 360, 5054 );
				AddLabel( 20, 12, 200, "Тайна Ину Вещуньи" );
				AddImageTiled( 15, 38, 420, 265, 3004 );

				StringBuilder sb = new StringBuilder();
				sb.Append( "<BASEFONT COLOR=#E0E0E0>" );

				for ( int i = 1; i <= 6; ++i )
				{
					string mark = stage >= i ? "[x]" : "[ ]";
					sb.Append( mark ).Append( " " ).Append( GetStageName( i ) ).Append( "<br>" );
				}

				sb.Append( "<br><b>Текущая цель:</b><br>" ).Append( GetStageHint( stage ) );

				if ( stage >= SpeakYrigor )
					sb.Append( "<br><br><b>Слово Ину:</b> " ).Append( InuWispWords );

				if ( stage >= Completed )
					sb.Append( "<br><b>Тайный пароль:</b> " ).Append( SecretPassword );

				sb.Append( "</BASEFONT>" );

				AddHtml( 25, 45, 400, 245, sb.ToString(), false, false );
				AddButton( 205, 320, 247, 249, 0, GumpButtonType.Reply, 0 );
			}

			public override void OnResponse( NetState state, RelayInfo info )
			{
				state.Mobile.CloseGump( typeof( InuTheCroneQuestGump ) );
			}
		}

		public static void Save()
		{
			BinaryFileWriter writer = null;

			try
			{
				string folder = Path.GetDirectoryName( SavePath );

				if ( !String.IsNullOrEmpty( folder ) && !Directory.Exists( folder ) )
					Directory.CreateDirectory( folder );

				writer = new BinaryFileWriter( SavePath, true );
				writer.Write( (int)1 );
				writer.Write( m_Progress.Count );

				foreach ( KeyValuePair<Serial, int> kvp in m_Progress )
				{
					writer.Write( (int)kvp.Key );
					writer.Write( kvp.Value );
				}
			}
			catch ( Exception ex )
			{
				Console.WriteLine( "[InuQuest] Save error: {0}", ex.Message );
			}
			finally
			{
				if ( writer != null )
					writer.Close();
			}
		}

		private static void Load()
		{
			m_Progress.Clear();

			if ( !File.Exists( SavePath ) || new FileInfo( SavePath ).Length == 0 )
				return;

			try
			{
				using ( FileStream stream = new FileStream( SavePath, FileMode.Open, FileAccess.Read, FileShare.Read ) )
				using ( BinaryReader binReader = new BinaryReader( stream ) )
				{
					GenericReader reader = new BinaryFileReader( binReader );
					int version = reader.ReadInt();

					if ( version != 1 )
						return;

					int count = reader.ReadInt();

					for ( int i = 0; i < count; ++i )
					{
						Serial serial = (Serial)reader.ReadInt();
						int stage = reader.ReadInt();
						m_Progress[serial] = stage;
					}
				}
			}
			catch ( Exception ex )
			{
				Console.WriteLine( "[InuQuest] Load error: {0}", ex.Message );
				m_Progress.Clear();
			}
		}
	}
}
