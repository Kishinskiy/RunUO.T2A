using System;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.SkillHandlers;
using Server.Targeting;

namespace Server.Custom.MercenarySystem
{
	public class MercenaryBardAI : MercenaryMageAI
	{
		private DateTime m_NextBardTime;

		public MercenaryBardAI( BaseCreature mobile ) : base( mobile )
		{
		}

		public override bool Think()
		{
			Mobile combatant = m_Mobile.Combatant;
			BaseCreature creature = combatant as BaseCreature;

			if ( creature != null && creature.BardPacified )
			{
				m_Mobile.Warmode = false;
				return true;
			}

			return base.Think();
		}

		public override bool DoActionCombat()
		{
			Mobile combatant = m_Mobile.Combatant;

			if ( combatant != null && !combatant.Deleted && combatant.Alive && !combatant.IsDeadBondedPet &&
				combatant.Map == m_Mobile.Map && m_Mobile.CanSee( combatant ) && m_Mobile.CanBeHarmful( combatant, false ) )
			{
				if ( TryUseBardAbility( combatant ) )
				{
					RunTo( combatant );
					return true;
				}
			}

			return base.DoActionCombat();
		}

		private BaseInstrument FindInstrument()
		{
			Container pack = m_Mobile.Backpack;

			if ( pack == null )
				return null;

			BaseInstrument instrument = pack.FindItemByType( typeof( BaseInstrument ), true ) as BaseInstrument;

			if ( instrument != null )
				BaseInstrument.SetInstrument( m_Mobile, instrument );

			return instrument;
		}

		private void SetCooldown( TimeSpan delay )
		{
			DateTime next = DateTime.Now + delay;

			if ( next > m_NextBardTime )
				m_NextBardTime = next;

			if ( next > m_Mobile.NextSkillTime )
				m_Mobile.NextSkillTime = next;
		}

		public bool TryUseBardAbility( Mobile target )
		{
			if ( target == null || target.Deleted || !target.Alive || target.Map != m_Mobile.Map )
				return false;

			if ( DateTime.Now < m_NextBardTime || DateTime.Now < m_Mobile.NextSkillTime )
				return false;

			if ( m_Mobile.Spell != null && m_Mobile.Spell.IsCasting )
				return false;

			BaseInstrument instrument = FindInstrument();

			if ( instrument == null )
				return false;

			if ( m_Mobile.Hits * 100 < m_Mobile.HitsMax * 60 && TryPeacemaking( target, instrument ) )
				return true;

			if ( TryProvocation( target, instrument ) )
				return true;

			if ( TryDiscordance( target, instrument ) )
				return true;

			return false;
		}

		private bool TryPeacemaking( Mobile target, BaseInstrument instrument )
		{
			BaseCreature creature = target as BaseCreature;

			if ( creature == null || creature.Uncalmable || creature.BardPacified || !m_Mobile.CanBeHarmful( creature, false ) )
				return false;

			double diff = instrument.GetDifficultyFor( creature ) - 10.0;
			double music = m_Mobile.Skills[SkillName.Musicianship].Value;

			if ( music > 100.0 )
				diff -= ( music - 100.0 ) * 0.5;

			if ( m_Mobile.Skills[SkillName.Peacemaking].Value < diff - 25.0 )
				return false;

			if ( !BaseInstrument.CheckMusicianship( m_Mobile ) )
			{
				instrument.PlayInstrumentBadly( m_Mobile );
				instrument.ConsumeUse( m_Mobile );
				SetCooldown( TimeSpan.FromSeconds( 5.0 ) );
				return true;
			}

			if ( !m_Mobile.CheckTargetSkill( SkillName.Peacemaking, creature, diff - 25.0, diff + 25.0 ) )
			{
				instrument.PlayInstrumentBadly( m_Mobile );
				instrument.ConsumeUse( m_Mobile );
				SetCooldown( TimeSpan.FromSeconds( 5.0 ) );
				return true;
			}

			instrument.PlayInstrumentWell( m_Mobile );
			instrument.ConsumeUse( m_Mobile );

			creature.Combatant = null;
			creature.Warmode = false;

			double seconds = 100.0 - ( diff / 1.5 );

			if ( seconds > 120.0 )
				seconds = 120.0;
			else if ( seconds < 10.0 )
				seconds = 10.0;

			creature.Pacify( DateTime.Now + TimeSpan.FromSeconds( seconds ) );
			SetCooldown( TimeSpan.FromSeconds( 8.0 ) );
			return true;
		}

		private bool TryProvocation( Mobile target, BaseInstrument instrument )
		{
			BaseCreature first = target as BaseCreature;

			if ( first == null || first.Controlled || first.Unprovokable || first.BardProvoked || first.BardPacified )
				return false;

			int range = BaseInstrument.GetBardRange( m_Mobile, SkillName.Provocation );
			BaseCreature second = FindProvocationTarget( first, range );

			if ( second == null )
				return false;

			double diff = ( ( instrument.GetDifficultyFor( first ) + instrument.GetDifficultyFor( second ) ) * 0.5 ) - 5.0;
			double music = m_Mobile.Skills[SkillName.Musicianship].Value;

			if ( music > 100.0 )
				diff -= ( music - 100.0 ) * 0.5;

			if ( m_Mobile.Skills[SkillName.Provocation].Value < diff - 25.0 )
				return false;

			if ( !m_Mobile.CanBeHarmful( first, true ) || !m_Mobile.CanBeHarmful( second, true ) )
				return false;

			if ( !BaseInstrument.CheckMusicianship( m_Mobile ) )
			{
				instrument.PlayInstrumentBadly( m_Mobile );
				instrument.ConsumeUse( m_Mobile );
				SetCooldown( TimeSpan.FromSeconds( 5.0 ) );
				return true;
			}

			if ( !m_Mobile.CheckTargetSkill( SkillName.Provocation, first, diff - 25.0, diff + 25.0 ) )
			{
				instrument.PlayInstrumentBadly( m_Mobile );
				instrument.ConsumeUse( m_Mobile );
				SetCooldown( TimeSpan.FromSeconds( 5.0 ) );
				return true;
			}

			instrument.PlayInstrumentWell( m_Mobile );
			instrument.ConsumeUse( m_Mobile );

			first.Provoke( m_Mobile, second, true );
			SetCooldown( TimeSpan.FromSeconds( 10.0 ) );
			return true;
		}

		private BaseCreature FindProvocationTarget( BaseCreature first, int range )
		{
			BaseCreature best = null;
			double bestScore = double.MinValue;

			foreach ( Mobile m in m_Mobile.GetMobilesInRange( range ) )
			{
				BaseCreature creature = m as BaseCreature;

				if ( creature == null || creature == first || creature.Deleted || !creature.Alive || creature.IsDeadBondedPet ||
					creature.Controlled || creature.Unprovokable || creature.BardProvoked || creature.BardPacified )
					continue;

				if ( creature.Map != first.Map || !first.InRange( creature.Location, range ) || !m_Mobile.CanBeHarmful( creature, false ) )
					continue;

				double score = -m_Mobile.GetDistanceToSqrt( creature );

				if ( creature.Combatant == m_Mobile )
					score += 100.0;

				if ( creature.Combatant == first || first.Combatant == creature )
					score += 50.0;

				if ( best == null || score > bestScore )
				{
					best = creature;
					bestScore = score;
				}
			}

			return best;
		}

		private bool TryDiscordance( Mobile target, BaseInstrument instrument )
		{
			if ( target.Player )
				return false;

			BaseCreature creature = target as BaseCreature;

			if ( creature != null && ( creature.BardImmune || creature.Controlled || creature.BardPacified ) )
				return false;

			int effect = 0;

			if ( Discordance.GetEffect( target, ref effect ) )
				return false;

			if ( !m_Mobile.CanBeHarmful( target, false ) )
				return false;

			double diff = instrument.GetDifficultyFor( target ) - 10.0;
			double music = m_Mobile.Skills[SkillName.Musicianship].Value;

			if ( music > 100.0 )
				diff -= ( music - 100.0 ) * 0.5;

			if ( m_Mobile.Skills[SkillName.Discordance].Value < diff - 25.0 )
				return false;

			Target discordanceTarget = new Discordance.DiscordanceTarget( m_Mobile, instrument );
			discordanceTarget.Invoke( m_Mobile, target );
			SetCooldown( TimeSpan.FromSeconds( 8.0 ) );
			return true;
		}
	}
}
