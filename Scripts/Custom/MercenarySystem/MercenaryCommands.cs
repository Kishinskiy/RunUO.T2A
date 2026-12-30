using System;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.Network;
using Server.Targeting;

namespace Server.Custom.MercenarySystem
{
	public static class MercenaryCommands
	{
		public const int CommandRange = 6;
		public const int ActionRange = 2;
		private const double ActionDelaySeconds = 3.0;
		private const int StarterLockpicks = 50;

		private static readonly string[] LockpickKeywords = new string[]
		{
			"вскр", "взлом", "отпер", "отопр", "pick lock", "picklock", "unlock"
		};

		private static readonly string[] DisarmKeywords = new string[]
		{
			"обезвред", "разоруж", "снять ловуш", "снимай ловуш", "disarm", "remove trap"
		};

		private static readonly string[] HelpKeywords = new string[]
		{
			"команд", "что умеешь", "помощ", "commands", "command", "abilities", "help"
		};

		public static int StarterLockpickAmount
		{
			get { return StarterLockpicks; }
		}

		public static bool HandleSpeech( BaseMercenary merc, SpeechEventArgs e )
		{
			if ( e == null || e.Handled || e.Mobile == null || e.Speech == null )
				return false;

			if ( !IsValidOwner( merc, e.Mobile ) || !e.Mobile.InRange( merc.Location, CommandRange ) )
				return false;

			string speech = e.Speech.Trim().ToLowerInvariant();

			if ( speech.Length == 0 )
				return false;

			if ( ContainsAny( speech, HelpKeywords ) )
			{
				SendCommandHelp( merc, e.Mobile );
				e.Handled = true;
				return true;
			}

			if ( merc.Class != MercenaryClass.Thief )
				return false;

			if ( ContainsAny( speech, LockpickKeywords ) )
			{
				BeginLockpick( merc, e.Mobile );
				e.Handled = true;
				return true;
			}

			if ( ContainsAny( speech, DisarmKeywords ) )
			{
				BeginDisarm( merc, e.Mobile );
				e.Handled = true;
				return true;
			}

			return false;
		}

		private static bool ContainsAny( string speech, string[] keywords )
		{
			for ( int i = 0; i < keywords.Length; ++i )
			{
				if ( speech.IndexOf( keywords[i], StringComparison.Ordinal ) >= 0 )
					return true;
			}

			return false;
		}

		private static bool IsValidOwner( BaseMercenary merc, Mobile from )
		{
			return merc != null && from != null &&
				!merc.Deleted && !from.Deleted &&
				merc.Alive && from.Alive &&
				merc.Map != null && merc.Map == from.Map &&
				merc.IsMercenaryOwner( from );
		}

		private static void SendCommandHelp( BaseMercenary merc, Mobile from )
		{
			if ( merc.Class == MercenaryClass.Thief )
			{
				merc.SayTo( from, "Мои команды: «вскрой замок» / «pick lock» — вскрыть сундук или контейнер; «обезвредь ловушку» / «disarm trap» — обезвредить ловушку. Цель должна быть не дальше {0} клеток от меня.", ActionRange );
			}
			else
			{
				merc.SayTo( from, "Я не обучен особым командам. Доступны обычные приказы наёмника: следовать, стоять, охранять, атаковать." );
			}
		}

		public static Lockpick FindLockpick( BaseMercenary merc )
		{
			if ( merc == null || merc.Backpack == null )
				return null;

			return merc.Backpack.FindItemByType( typeof( Lockpick ), true ) as Lockpick;
		}

		public static bool BeginLockpick( BaseMercenary merc, Mobile owner )
		{
			if ( !TryValidateCommand( merc, owner ) )
				return false;

			if ( merc.Class != MercenaryClass.Thief )
			{
				merc.SayTo( owner, "Я не обучен взлому замков." );
				return false;
			}

			if ( merc.IsCommandBusy )
			{
				merc.SayTo( owner, "Я уже выполняю приказ." );
				return false;
			}

			if ( FindLockpick( merc ) == null )
			{
				merc.SayTo( owner, "У меня нет отмычек." );
				return false;
			}

			owner.SendMessage( 0x35, "Выберите запертый сундук или контейнер для взлома (не дальше {0} клеток от наёмника).", ActionRange );
			owner.Target = new LockpickTarget( merc );
			return true;
		}

		public static bool BeginDisarm( BaseMercenary merc, Mobile owner )
		{
			if ( !TryValidateCommand( merc, owner ) )
				return false;

			if ( merc.Class != MercenaryClass.Thief )
			{
				merc.SayTo( owner, "Я не обучен обезвреживанию ловушек." );
				return false;
			}

			if ( merc.IsCommandBusy )
			{
				merc.SayTo( owner, "Я уже выполняю приказ." );
				return false;
			}

			if ( !HasDisarmSkills( merc ) )
			{
				merc.SayTo( owner, "Мне не хватает навыков Lockpicking, DetectHidden или RemoveTrap для работы с ловушками." );
				return false;
			}

			owner.SendMessage( 0x35, "Выберите контейнер с ловушкой для обезвреживания (не дальше {0} клеток от наёмника).", ActionRange );
			owner.Target = new DisarmTarget( merc );
			return true;
		}

		private static bool TryValidateCommand( BaseMercenary merc, Mobile owner )
		{
			if ( !IsValidOwner( merc, owner ) )
				return false;

			if ( !owner.InRange( merc.Location, CommandRange ) )
			{
				owner.SendMessage( 0x22, "Наёмник слишком далеко, чтобы услышать приказ." );
				return false;
			}

			return true;
		}

		private static bool HasDisarmSkills( BaseMercenary merc )
		{
			return merc.Skills[SkillName.Lockpicking].Value >= 50.0 &&
				merc.Skills[SkillName.DetectHidden].Value >= 50.0 &&
				merc.Skills[SkillName.RemoveTrap].Value > 0.0;
		}

		private static bool ValidateTarget( BaseMercenary merc, Mobile owner, Item item, out string error )
		{
			if ( !IsValidOwner( merc, owner ) )
			{
				error = "Наёмник больше не подчиняется вам.";
				return false;
			}

			if ( item == null || item.Deleted )
			{
				error = "Цель больше не существует.";
				return false;
			}

			if ( item.Map != merc.Map || !merc.InRange( item.GetWorldLocation(), ActionRange ) )
			{
				error = String.Format( "Наёмник должен стоять не дальше {0} клеток от цели.", ActionRange );
				return false;
			}

			error = null;
			return true;
		}

		private static void StartLockpick( BaseMercenary merc, Mobile owner, Item item, ILockpickable lockable )
		{
			if ( merc.IsCommandBusy )
			{
				owner.SendMessage( 0x22, "Наёмник уже выполняет приказ." );
				return;
			}

			merc.SetCommandBusy( true );
			merc.Direction = merc.GetDirectionTo( item );
			merc.PublicOverheadMessage( MessageType.Regular, 0x3B2, false, "*Наёмник достаёт отмычки и склоняется над замком...*" );
			merc.PlaySound( 0x241 );

			Timer.DelayCall( TimeSpan.FromSeconds( ActionDelaySeconds ), () =>
			{
				FinishLockpick( merc, owner, item, lockable );
			} );
		}

		private static void FinishLockpick( BaseMercenary merc, Mobile owner, Item item, ILockpickable lockable )
		{
			if ( merc == null )
				return;

			merc.SetCommandBusy( false );

			string error;

			if ( !ValidateTarget( merc, owner, item, out error ) )
			{
				if ( owner != null && !owner.Deleted )
					owner.SendMessage( 0x22, error );

				return;
			}

			if ( !lockable.Locked )
			{
				owner.SendMessage( 0x22, "Замок уже открыт." );
				return;
			}

			if ( lockable.LockLevel == 0 || lockable.LockLevel == -255 )
			{
				owner.SendMessage( 0x22, "Этот замок нельзя вскрыть обычными отмычками." );
				return;
			}

			if ( merc.Skills[SkillName.Lockpicking].Value < lockable.RequiredSkill )
			{
				owner.SendMessage( 0x22, "Наёмнику не хватает навыка Lockpicking (нужно {0}).", lockable.RequiredSkill );
				return;
			}

			Lockpick lockpick = FindLockpick( merc );

			if ( lockpick == null )
			{
				owner.SendMessage( 0x22, "У наёмника нет отмычек." );
				return;
			}

			if ( merc.CheckTargetSkill( SkillName.Lockpicking, item, lockable.LockLevel, lockable.MaxLockLevel ) )
			{
				lockable.LockPick( merc );
				merc.PlaySound( 0x4A );
				merc.SayTo( owner, "Замок вскрыт." );
				owner.SendMessage( 0x35, "Наёмник успешно вскрыл замок." );
			}
			else
			{
				merc.SayTo( owner, "Не удалось вскрыть замок." );
				owner.SendMessage( 0x22, "Наёмник не смог вскрыть замок." );

				if ( Utility.Random( 4 ) == 0 )
				{
					lockpick.Consume();
					merc.PlaySound( 0x3A4 );
					owner.SendMessage( 0x22, "Отмычка сломалась." );
				}
			}
		}

		private static void StartDisarm( BaseMercenary merc, Mobile owner, TrapableContainer container )
		{
			if ( merc.IsCommandBusy )
			{
				owner.SendMessage( 0x22, "Наёмник уже выполняет приказ." );
				return;
			}

			merc.SetCommandBusy( true );
			merc.Direction = merc.GetDirectionTo( container );
			merc.PublicOverheadMessage( MessageType.Regular, 0x3B2, false, "*Наёмник внимательно осматривает ловушку...*" );
			merc.PlaySound( 0x241 );

			Timer.DelayCall( TimeSpan.FromSeconds( ActionDelaySeconds ), () =>
			{
				FinishDisarm( merc, owner, container );
			} );
		}

		private static void FinishDisarm( BaseMercenary merc, Mobile owner, TrapableContainer container )
		{
			if ( merc == null )
				return;

			merc.SetCommandBusy( false );

			string error;

			if ( !ValidateTarget( merc, owner, container, out error ) )
			{
				if ( owner != null && !owner.Deleted )
					owner.SendMessage( 0x22, error );

				return;
			}

			if ( container.TrapType == TrapType.None )
			{
				owner.SendMessage( 0x22, "На этом контейнере уже нет ловушки." );
				return;
			}

			if ( merc.CheckTargetSkill( SkillName.RemoveTrap, container, container.TrapPower, container.TrapPower + 30 ) )
			{
				container.TrapPower = 0;
				container.TrapLevel = 0;
				container.TrapType = TrapType.None;

				merc.PlaySound( 0x241 );
				merc.SayTo( owner, "Ловушка обезврежена." );
				owner.SendMessage( 0x35, "Наёмник успешно обезвредил ловушку." );
			}
			else
			{
				merc.SayTo( owner, "Не удалось обезвредить ловушку." );
				owner.SendMessage( 0x22, "Наёмник не смог обезвредить ловушку, но она не сработала." );
			}
		}

		private class LockpickTarget : Target
		{
			private readonly BaseMercenary m_Mercenary;

			public LockpickTarget( BaseMercenary mercenary ) : base( 12, false, TargetFlags.None )
			{
				m_Mercenary = mercenary;
			}

			protected override void OnTarget( Mobile from, object targeted )
			{
				if ( m_Mercenary == null || !IsValidOwner( m_Mercenary, from ) )
					return;

				Item item = targeted as Item;
				ILockpickable lockable = targeted as ILockpickable;

				if ( item == null || lockable == null )
				{
					from.SendMessage( 0x22, "Это нельзя вскрыть отмычками." );
					return;
				}

				string error;

				if ( !ValidateTarget( m_Mercenary, from, item, out error ) )
				{
					from.SendMessage( 0x22, error );
					return;
				}

				if ( !lockable.Locked )
				{
					from.SendMessage( 0x22, "Это не заперто." );
					return;
				}

				if ( lockable.LockLevel == 0 || lockable.LockLevel == -255 )
				{
					from.SendMessage( 0x22, "Этот замок нельзя вскрыть обычными отмычками." );
					return;
				}

				if ( m_Mercenary.Skills[SkillName.Lockpicking].Value < lockable.RequiredSkill )
				{
					from.SendMessage( 0x22, "Наёмнику не хватает навыка Lockpicking (нужно {0}).", lockable.RequiredSkill );
					return;
				}

				if ( FindLockpick( m_Mercenary ) == null )
				{
					from.SendMessage( 0x22, "У наёмника нет отмычек." );
					return;
				}

				StartLockpick( m_Mercenary, from, item, lockable );
			}
		}

		private class DisarmTarget : Target
		{
			private readonly BaseMercenary m_Mercenary;

			public DisarmTarget( BaseMercenary mercenary ) : base( 12, false, TargetFlags.None )
			{
				m_Mercenary = mercenary;
			}

			protected override void OnTarget( Mobile from, object targeted )
			{
				if ( m_Mercenary == null || !IsValidOwner( m_Mercenary, from ) )
					return;

				TrapableContainer container = targeted as TrapableContainer;

				if ( container == null )
				{
					from.SendMessage( 0x22, "Это не контейнер с ловушкой." );
					return;
				}

				string error;

				if ( !ValidateTarget( m_Mercenary, from, container, out error ) )
				{
					from.SendMessage( 0x22, error );
					return;
				}

				if ( container.TrapType == TrapType.None )
				{
					from.SendMessage( 0x22, "На этом контейнере нет ловушки." );
					return;
				}

				if ( !HasDisarmSkills( m_Mercenary ) )
				{
					from.SendMessage( 0x22, "Наёмнику не хватает навыков для обезвреживания ловушек." );
					return;
				}

				StartDisarm( m_Mercenary, from, container );
			}
		}
	}
}
