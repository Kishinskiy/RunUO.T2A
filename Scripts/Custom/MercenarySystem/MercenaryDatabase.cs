using System;
using Server;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.MercenarySystem
{
	public enum MercenaryClass
	{
		Knight = 0,
		Mage = 1,
		Ranger = 2,
		Bard = 3,
		Thief = 4,
		Paladin = 5
	}

	public static class MercenaryClassUtility
	{
		public static MercenaryClass FromSerializedValue( int value )
		{
			switch ( value )
			{
				// Legacy values from removed Necromancer (6) / Samurai (7) and old class order (8/9).
				case 6:
				case 8: return MercenaryClass.Mage;
				case 7:
				case 9: return MercenaryClass.Knight;
				default:
					if ( Enum.IsDefined( typeof( MercenaryClass ), value ) )
						return (MercenaryClass)value;

					throw new ArgumentOutOfRangeException( "value", value, "Unknown mercenary class value." );
			}
		}
	}

	public static class MercenarySkillTemplate
	{
		public static double GetStartingSkill( MercenaryClass mClass, SkillName skill )
		{
			switch ( mClass )
			{
				case MercenaryClass.Knight:
					switch ( skill )
					{
						case SkillName.Swords: return 35.0;
						case SkillName.Tactics: return 30.0;
						case SkillName.Anatomy: return 25.0;
						case SkillName.Parry: return 25.0;
					}
					break;

				case MercenaryClass.Mage:
					switch ( skill )
					{
						case SkillName.Magery: return 35.0;
						case SkillName.EvalInt: return 30.0;
						case SkillName.Meditation: return 30.0;
						case SkillName.Wrestling: return 20.0;
					}
					break;

				case MercenaryClass.Ranger:
					switch ( skill )
					{
						case SkillName.Archery: return 35.0;
						case SkillName.Tactics: return 30.0;
						case SkillName.Anatomy: return 25.0;
					}
					break;

				case MercenaryClass.Bard:
					switch ( skill )
					{
						case SkillName.Musicianship: return 30.0;
						case SkillName.Discordance: return 30.0;
						case SkillName.Provocation: return 25.0;
						case SkillName.Peacemaking: return 25.0;
						case SkillName.Magery: return 20.0;
					}
					break;

				case MercenaryClass.Thief:
					switch ( skill )
					{
						case SkillName.Fencing: return 35.0;
						case SkillName.Tactics: return 30.0;
						case SkillName.Stealth: return 25.0;
						case SkillName.Lockpicking: return 30.0;
						case SkillName.RemoveTrap: return 20.0;
						case SkillName.DetectHidden: return 30.0;
					}
					break;

				case MercenaryClass.Paladin:
					switch ( skill )
					{
						case SkillName.Swords: return 35.0;
						case SkillName.Tactics: return 30.0;
						case SkillName.Healing: return 30.0;
						case SkillName.Anatomy: return 25.0;
						case SkillName.Parry: return 25.0;
						case SkillName.MagicResist: return 20.0;
					}
					break;
			}

			return 0.0;
		}

		public static void ApplyStartingSkills( BaseCreature merc, MercenaryClass mClass )
		{
			if ( merc == null )
				return;

			for ( int i = 0; i < merc.Skills.Length; ++i )
			{
				double value = GetStartingSkill( mClass, (SkillName)i );
				merc.SetSkill( (SkillName)i, value );
			}
		}
	}

	public class MercenaryProgression
	{
		public int Level { get; set; }
		public int Experience { get; set; }
		public int NextLevelExperience { get; set; }

		public MercenaryProgression()
		{
			Level = 1;
			Experience = 0;
			NextLevelExperience = 500;
		}

		public void CheckLevelUp( Mobile merc, MercenaryClass mClass )
		{
			while ( Level < 10 && Experience >= NextLevelExperience )
			{
				Experience -= NextLevelExperience;
				Level++;
				NextLevelExperience = (int)( 500 * Math.Pow( 1.8, Level - 1 ) );

				ApplyLevelBonuses( merc, mClass, Level );

				merc.Hits = merc.HitsMax;
				merc.Mana = merc.ManaMax;
				merc.Stam = merc.StamMax;

				merc.PlaySound( 0x5B6 );
				merc.PublicOverheadMessage( MessageType.Regular, 0x35, false, String.Format( "*[Уровень повышен! Ранг: {0}]*", GetRankTitle( Level ) ) );
			}
		}

		public void Restore( Mobile merc, MercenaryClass mClass, int level, int experience, int nextLevelExperience )
		{
			int restoredLevel = Math.Max( 1, Math.Min( 10, level ) );

			Level = 1;
			Experience = 0;
			NextLevelExperience = 500;

			while ( Level < restoredLevel )
			{
				Level++;
				NextLevelExperience = (int)( 500 * Math.Pow( 1.8, Level - 1 ) );
				ApplyLevelBonuses( merc, mClass, Level );
			}

			Experience = Math.Max( 0, experience );
			NextLevelExperience = Math.Max( 1, nextLevelExperience );

			merc.Hits = merc.HitsMax;
			merc.Mana = merc.ManaMax;
			merc.Stam = merc.StamMax;
		}

		private static void ApplyLevelBonuses( Mobile merc, MercenaryClass mClass, int level )
		{
			int hpBonus = ( mClass == MercenaryClass.Knight || mClass == MercenaryClass.Paladin ) ? 50 : 25;

			merc.AddStatMod( new StatMod( StatType.Str, "MercLevelUpHP_" + level, hpBonus * 2, TimeSpan.Zero ) );

			if ( mClass == MercenaryClass.Knight )
				merc.RawStr += 15;
			else if ( mClass == MercenaryClass.Mage )
				merc.RawInt += 15;
			else if ( mClass == MercenaryClass.Ranger || mClass == MercenaryClass.Thief )
				merc.RawDex += 15;
			else if ( mClass == MercenaryClass.Paladin || mClass == MercenaryClass.Bard )
			{
				merc.RawStr += 8;
				merc.RawInt += 8;
			}

			for ( int i = 0; i < merc.Skills.Length; ++i )
			{
				Skill skill = merc.Skills[i];

				if ( skill.Base > 0 )
				{
					skill.Cap += 10.0;
					skill.Base += 10.0;
				}
			}
		}

		public static string GetRankTitle( int level )
		{
			switch ( level )
			{
				case 1: return "Рекрут (Apprentice)";
				case 2: return "Послушник (Novice)";
				case 3: return "Ополченец (Footman)";
				case 4: return "Воин (Warrior)";
				case 5: return "Ветеран (Veteran)";
				case 6: return "Гвардеец (Guardsman)";
				case 7: return "Рыцарь (Knight)";
				case 8: return "Командор (Commander)";
				case 9: return "Чемпион (Champion)";
				case 10: return "Легенда (Hero)";
				default: return "Наёмник";
			}
		}
	}
}
