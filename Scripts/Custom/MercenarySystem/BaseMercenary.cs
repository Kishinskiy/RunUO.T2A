using System;
using System.Collections.Generic;
using Server;
using Server.ContextMenus;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.MercenarySystem
{
	public class BaseMercenary : BaseHire
	{
		private static readonly Type[] SwordsmanWeaponTypes = new Type[]
		{
			typeof( Broadsword ), typeof( Longsword ), typeof( ThinLongsword ), typeof( VikingSword ),
			typeof( Cutlass ), typeof( Scimitar ), typeof( Katana ),
			typeof( Axe ), typeof( BattleAxe ), typeof( DoubleAxe ), typeof( ExecutionersAxe ),
			typeof( LargeBattleAxe ), typeof( TwoHandedAxe ), typeof( Bardiche ), typeof( Halberd )
		};

		private static readonly Type[] ThiefWeaponTypes = new Type[]
		{
			typeof( Dagger ), typeof( Kryss ), typeof( ShortSpear ), typeof( Spear ),
			typeof( WarFork ), typeof( TribalSpear )
		};

		private static readonly Type[] ArcherWeaponTypes = new Type[]
		{
			typeof( Bow ), typeof( Crossbow ), typeof( HeavyCrossbow )
		};

		private static readonly Type[] MageStaffTypes = new Type[]
		{
			typeof( GnarledStaff ), typeof( QuarterStaff ), typeof( BlackStaff )
		};

		private static readonly Type[] BardInstrumentTypes = new Type[]
		{
			typeof( Tambourine ), typeof( TambourineTassel ), typeof( Drums ),
			typeof( Harp ), typeof( Lute ), typeof( LapHarp )
		};

		private MercenaryClass m_Class;
		private MercenaryProgression m_Progression;
		private bool m_CommandBusy;

		public bool IsCommandBusy
		{
			get { return m_CommandBusy; }
		}

		internal void SetCommandBusy( bool busy )
		{
			m_CommandBusy = busy;
		}

		protected override BaseAI ForcedAI
		{
			get
			{
				if ( m_Class == MercenaryClass.Bard )
					return new MercenaryBardAI( this );

				if ( m_Class == MercenaryClass.Mage )
					return new MercenaryMageAI( this );

				return null;
			}
		}

		[CommandProperty( AccessLevel.GameMaster )]
		public MercenaryClass Class
		{
			get { return m_Class; }
			set { m_Class = value; InvalidateProperties(); }
		}

		[CommandProperty( AccessLevel.GameMaster )]
		public int MercLevel
		{
			get { return m_Progression.Level; }
		}

		[CommandProperty( AccessLevel.GameMaster )]
		public int MercExp
		{
			get { return m_Progression.Experience; }
			set
			{
				m_Progression.Experience = value;
				m_Progression.CheckLevelUp( this, m_Class );
				Title = String.Format( "[{0}]", MercenaryProgression.GetRankTitle( m_Progression.Level ) );
				InvalidateProperties();
			}
		}

		public int NextLevelExperience
		{
			get { return m_Progression.NextLevelExperience; }
		}

		public void RestoreProgression( int level, int experience, int nextLevelExperience )
		{
			if ( m_Progression == null )
				m_Progression = new MercenaryProgression();

			m_Progression.Restore( this, m_Class, level, experience, nextLevelExperience );
			Title = String.Format( "[{0}]", MercenaryProgression.GetRankTitle( m_Progression.Level ) );
			InvalidateProperties();
		}

		public void RestoreAppearance( int raceIndex, bool female )
		{
			Race race = null;

			if ( raceIndex >= 0 && raceIndex < Race.Races.Length )
				race = Race.Races[raceIndex];

			if ( race == null )
				race = Race.Human;

			Female = female;
			Race = race;
		}

		public override bool IsBondable { get { return false; } }

		public override int MaxWeight
		{
			get { return 40 + (int)( 3.5 * Str ); }
		}

		[Constructable]
		public BaseMercenary() : this( (MercenaryClass)Utility.Random( 6 ) )
		{
		}

		[Constructable]
		public BaseMercenary( MercenaryClass mClass ) : base()
		{
			m_Class = mClass;
			m_Progression = new MercenaryProgression();

			ClearStarterItems();

			Female = Utility.RandomBool();
			Race = Race.Human;
			Name = NameList.RandomName( Female ? "female" : "male" );
			Title = String.Format( "[{0}]", MercenaryProgression.GetRankTitle( 1 ) );

			Hue = Race.RandomSkinHue();
			HairItemID = Race.RandomHair( Female );
			HairHue = Race.RandomHairHue();

			if ( !Female )
			{
				FacialHairItemID = Race.RandomFacialHair( Female );
				FacialHairHue = HairHue;
			}

			BaseSoundID = 0;
			ControlSlots = 2;

			EnsureBackpack();

			if ( mClass == MercenaryClass.Knight )
			{
				AI = AIType.AI_Melee;
				SetStr( 150 ); SetDex( 80 ); SetInt( 50 ); SetHits( 180 ); SetDamage( 15, 25 );
				SetSkill( SkillName.Swords, 70.0 ); SetSkill( SkillName.Tactics, 70.0 ); SetSkill( SkillName.Anatomy, 50.0 ); SetSkill( SkillName.Parry, 60.0 );
				AddItem( new PlateChest { Movable = true } );

				BaseWeapon knightWeapon = CreateRandomWeapon( SwordsmanWeaponTypes );
				AddItem( knightWeapon );

				if ( knightWeapon.Layer != Layer.TwoHanded )
					AddItem( new BronzeShield { Movable = true } );
			}
			else if ( mClass == MercenaryClass.Mage )
			{
				AI = AIType.AI_Mage;
				RangeFight = 6;
				SetStr( 80 ); SetDex( 80 ); SetInt( 150 ); SetHits( 90 ); SetMana( 300 ); SetDamage( 10, 15 );
				SetSkill( SkillName.Magery, 80.0 ); SetSkill( SkillName.EvalInt, 80.0 ); SetSkill( SkillName.Meditation, 80.0 ); SetSkill( SkillName.Wrestling, 50.0 );
				AddItem( new Robe { Movable = true, Hue = 2418 } );
				AddItem( CreateRandomItem( MageStaffTypes ) );
			}
			else if ( mClass == MercenaryClass.Ranger )
			{
				AI = AIType.AI_Archer;
				RangeFight = 6;
				SetStr( 100 ); SetDex( 150 ); SetInt( 50 ); SetHits( 120 ); SetDamage( 20, 30 );
				SetSkill( SkillName.Archery, 80.0 ); SetSkill( SkillName.Tactics, 70.0 ); SetSkill( SkillName.Anatomy, 70.0 );
				AddItem( new LeatherChest { Movable = true } );

				BaseWeapon rangerWeapon = CreateRandomWeapon( ArcherWeaponTypes );
				AddItem( rangerWeapon );

				BaseRanged ranged = rangerWeapon as BaseRanged;

				if ( ranged != null )
				{
					if ( ranged.AmmoType == typeof( Bolt ) )
						PackItem( new Bolt( 40 ) );
					else
						PackItem( new Arrow( 40 ) );
				}
			}
			else if ( mClass == MercenaryClass.Bard )
			{
				AI = AIType.AI_Mage;
				RangeFight = 6;
				SetStr( 100 ); SetDex( 100 ); SetInt( 100 ); SetHits( 132 ); SetDamage( 12, 18 );
				SetSkill( SkillName.Musicianship, 80.0 ); SetSkill( SkillName.Discordance, 80.0 );
				SetSkill( SkillName.Provocation, 70.0 ); SetSkill( SkillName.Peacemaking, 70.0 );
				SetSkill( SkillName.Magery, 60.0 );
				AddItem( new JesterSuit { Movable = true, Hue = 1161 } );
				PackItem( CreateRandomItem( BardInstrumentTypes ) );
			}
			else if ( mClass == MercenaryClass.Thief )
			{
				AI = AIType.AI_Melee;
				SetStr( 90 ); SetDex( 160 ); SetInt( 50 ); SetHits( 120 ); SetDamage( 18, 28 );
				SetSkill( SkillName.Fencing, 85.0 ); SetSkill( SkillName.Tactics, 75.0 ); SetSkill( SkillName.Stealth, 80.0 );
				SetSkill( SkillName.Lockpicking, 30.0 ); SetSkill( SkillName.RemoveTrap, 20.0 ); SetSkill( SkillName.DetectHidden, 30.0 );
				AddItem( new LeatherChest { Movable = true, Hue = 1109 } );
				AddItem( CreateRandomWeapon( ThiefWeaponTypes ) );
				PackItem( new Lockpick( MercenaryCommands.StarterLockpickAmount ) );
			}
			else if ( mClass == MercenaryClass.Paladin )
			{
				AI = AIType.AI_Melee;
				SetStr( 140 ); SetDex( 90 ); SetInt( 70 ); SetHits( 192 ); SetDamage( 20, 30 );
				SetSkill( SkillName.Swords, 80.0 ); SetSkill( SkillName.Tactics, 75.0 ); SetSkill( SkillName.Healing, 75.0 ); SetSkill( SkillName.Anatomy, 70.0 ); SetSkill( SkillName.Parry, 70.0 ); SetSkill( SkillName.MagicResist, 50.0 );
				AddItem( new PlateChest { Movable = true, Hue = 1266 } );
				AddItem( CreateRandomWeapon( SwordsmanWeaponTypes ) );
			}
		}

		private static BaseWeapon CreateRandomWeapon( Type[] types )
		{
			return (BaseWeapon)CreateRandomItem( types );
		}

		private static Item CreateRandomItem( Type[] types )
		{
			return (Item)Activator.CreateInstance( types[Utility.Random( types.Length )] );
		}

		internal BaseInstrument EnsureBardInstrument()
		{
			Container pack = Backpack;

			if ( pack != null )
			{
				BaseInstrument instrument = pack.FindItemByType( typeof( BaseInstrument ), true ) as BaseInstrument;

				if ( instrument != null )
					return instrument;
			}

			foreach ( Item item in new List<Item>( Items ) )
			{
				BaseInstrument instrument = item as BaseInstrument;

				if ( instrument != null && !instrument.Deleted )
				{
					RemoveItem( instrument );
					PackItem( instrument );
					return instrument;
				}
			}

			BaseInstrument created = CreateRandomItem( BardInstrumentTypes ) as BaseInstrument;

			if ( created != null )
				PackItem( created );

			return created;
		}

		private void ClearStarterItems()
		{
			List<Item> items = new List<Item>( Items );

			foreach ( Item item in items )
			{
				if ( item != null && item.Layer != Layer.Backpack )
					item.Delete();
			}
		}

		public void AwardExperience( int amount )
		{
			if ( amount <= 0 || m_Progression.Level >= 10 )
				return;

			m_Progression.Experience += amount;
			m_Progression.CheckLevelUp( this, m_Class );
			Title = String.Format( "[{0}]", MercenaryProgression.GetRankTitle( m_Progression.Level ) );
			InvalidateProperties();
		}

		public override void Damage( int amount, Mobile from )
		{
			if ( from != null && from.Player )
				return;

			base.Damage( amount, from );
		}

		public override void Damage( int amount, Mobile from, bool informMount )
		{
			if ( from != null && from.Player )
				return;

			base.Damage( amount, from, informMount );
		}

		public override bool OnDragDrop( Mobile from, Item dropped )
		{
			if ( IsMercenaryOwner( from ) && ( dropped is BaseWeapon || dropped is BaseArmor || dropped is BaseClothing ) )
			{
				Item current = FindItemOnLayer( dropped.Layer );

				if ( current != null )
				{
					if ( !current.Movable || !from.PlaceInBackpack( current ) )
					{
						from.SendMessage( "Не удалось убрать текущую экипировку в ваш рюкзак." );
						return false;
					}
				}

				if ( !EquipItem( dropped ) )
				{
					if ( current != null )
						AddItem( current );

					from.SendMessage( "Наёмник не может экипировать этот предмет: проверьте его требования." );
					return false;
				}

				from.PlaySound( 0x57 );
				PublicOverheadMessage( MessageType.Regular, 0x35, false, "*Спасибо за снаряжение, командир!*" );
				return true;
			}

			return base.OnDragDrop( from, dropped );
		}

		public bool IsMercenaryOwner( Mobile from )
		{
			return from != null && !from.Deleted && Controlled && ControlMaster == from;
		}

		private Container EnsureBackpack()
		{
			Container backpack = Backpack;

			if ( backpack is MercenaryBackpack )
				return backpack;

			Container mercenaryBackpack = new MercenaryBackpack { Movable = false };

			if ( backpack != null )
			{
				foreach ( Item item in new List<Item>( backpack.Items ) )
				{
					item.Internalize();
					mercenaryBackpack.DropItem( item );
				}

				backpack.Delete();
			}

			AddItem( mercenaryBackpack );
			return mercenaryBackpack;
		}

		public override bool AllowEquipFrom( Mobile from )
		{
			return IsMercenaryOwner( from );
		}

		public override bool CheckNonlocalLift( Mobile from, Item item )
		{
			return IsMercenaryOwner( from );
		}

		public override bool CheckNonlocalDrop( Mobile from, Item item, Item target )
		{
			return IsMercenaryOwner( from );
		}

		public override void OnDoubleClick( Mobile from )
		{
			if ( IsMercenaryOwner( from ) && from.InRange( this.Location, 2 ) )
				DisplayPaperdollTo( from );
			else
				base.OnDoubleClick( from );
		}

		public override void GetContextMenuEntries( Mobile from, List<ContextMenuEntry> list )
		{
			base.GetContextMenuEntries( from, list );

			if ( IsMercenaryOwner( from ) && from.Alive && from.InRange( this.Location, 2 ) )
				list.Add( new OpenBackpackEntry( from, this ) );
		}

		private class OpenBackpackEntry : ContextMenuEntry
		{
			private readonly Mobile m_From;
			private readonly BaseMercenary m_Mercenary;

			public OpenBackpackEntry( Mobile from, BaseMercenary mercenary ) : base( 6145, 2 )
			{
				m_From = from;
				m_Mercenary = mercenary;
			}

			public override void OnClick()
			{
				if ( m_Mercenary != null && !m_Mercenary.Deleted &&
					m_Mercenary.IsMercenaryOwner( m_From ) && m_From.Alive && m_From.InRange( m_Mercenary.Location, 2 ) )
				{
					Container backpack = m_Mercenary.EnsureBackpack();

					if ( backpack != null )
						backpack.DisplayTo( m_From );
					else
						m_From.SendMessage( "Не удалось открыть рюкзак наёмника." );
				}
			}
		}

		public override bool ClickTitle { get { return true; } }

		public override void OnSpeech( SpeechEventArgs e )
		{
			if ( MercenaryCommands.HandleSpeech( this, e ) )
				return;

			base.OnSpeech( e );
		}

		public BaseMercenary( Serial s ) : base( s )
		{
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );
			writer.Write( (int)2 );
			writer.Write( (int)m_Class );
			writer.Write( (int)m_Progression.Level );
			writer.Write( (int)m_Progression.Experience );
			writer.Write( (int)m_Progression.NextLevelExperience );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );
			int version = reader.ReadInt();
			m_Class = MercenaryClassUtility.FromSerializedValue( reader.ReadInt() );
			m_Progression = new MercenaryProgression();
			m_Progression.Level = reader.ReadInt();
			m_Progression.Experience = reader.ReadInt();
			m_Progression.NextLevelExperience = reader.ReadInt();

			if ( IsRangedCaster )
			{
				RangeFight = 6;
				ChangeAIType( AI );
			}

			EnsureBackpack();

			if ( version < 1 && m_Class == MercenaryClass.Thief )
			{
				if ( Skills[SkillName.Lockpicking].Base < 30.0 )
					Skills[SkillName.Lockpicking].Base = 30.0;

				if ( Skills[SkillName.RemoveTrap].Base < 20.0 )
					Skills[SkillName.RemoveTrap].Base = 20.0;

				if ( Skills[SkillName.DetectHidden].Base < 30.0 )
					Skills[SkillName.DetectHidden].Base = 30.0;

				if ( Backpack != null && Backpack.FindItemByType( typeof( Lockpick ) ) == null )
					PackItem( new Lockpick( MercenaryCommands.StarterLockpickAmount ) );
			}

			if ( version < 2 && m_Class == MercenaryClass.Bard )
			{
				if ( Skills[SkillName.Provocation].Base < 70.0 )
					Skills[SkillName.Provocation].Base = 70.0;

				if ( Skills[SkillName.Peacemaking].Base < 70.0 )
					Skills[SkillName.Peacemaking].Base = 70.0;

				EnsureBardInstrument();
			}

			foreach ( Item item in Items )
			{
				if ( item != null && !item.Deleted && item.Layer != Layer.Backpack )
					item.Movable = true;
			}

			Title = String.Format( "[{0}]", MercenaryProgression.GetRankTitle( m_Progression.Level ) );
		}

		private bool IsRangedCaster
		{
			get
			{
				return m_Class == MercenaryClass.Mage || m_Class == MercenaryClass.Bard;
			}
		}
	}

	public class MercenaryKnight : BaseMercenary
	{
		[Constructable] public MercenaryKnight() : base( MercenaryClass.Knight ) { }
		public MercenaryKnight( Serial s ) : base( s ) { }
		public override void Serialize( GenericWriter w ) { base.Serialize( w ); }
		public override void Deserialize( GenericReader r ) { base.Deserialize( r ); }
	}

	public class MercenaryMage : BaseMercenary
	{
		[Constructable] public MercenaryMage() : base( MercenaryClass.Mage ) { }
		public MercenaryMage( Serial s ) : base( s ) { }
		public override void Serialize( GenericWriter w ) { base.Serialize( w ); }
		public override void Deserialize( GenericReader r ) { base.Deserialize( r ); }
	}

	public class MercenaryRanger : BaseMercenary
	{
		[Constructable] public MercenaryRanger() : base( MercenaryClass.Ranger ) { }
		public MercenaryRanger( Serial s ) : base( s ) { }
		public override void Serialize( GenericWriter w ) { base.Serialize( w ); }
		public override void Deserialize( GenericReader r ) { base.Deserialize( r ); }
	}

	public class MercenaryBard : BaseMercenary
	{
		[Constructable] public MercenaryBard() : base( MercenaryClass.Bard ) { }
		public MercenaryBard( Serial s ) : base( s ) { }
		public override void Serialize( GenericWriter w ) { base.Serialize( w ); }
		public override void Deserialize( GenericReader r ) { base.Deserialize( r ); }
	}

	public class MercenaryThief : BaseMercenary
	{
		[Constructable] public MercenaryThief() : base( MercenaryClass.Thief ) { }
		public MercenaryThief( Serial s ) : base( s ) { }
		public override void Serialize( GenericWriter w ) { base.Serialize( w ); }
		public override void Deserialize( GenericReader r ) { base.Deserialize( r ); }
	}

	public class MercenaryPaladin : BaseMercenary
	{
		[Constructable] public MercenaryPaladin() : base( MercenaryClass.Paladin ) { }
		public MercenaryPaladin( Serial s ) : base( s ) { }
		public override void Serialize( GenericWriter w ) { base.Serialize( w ); }
		public override void Deserialize( GenericReader r ) { base.Deserialize( r ); }
	}

	public class MercenaryMageAI : MageAI
	{
		private const int MinimumCombatDistance = 5;
		private const int PreferredCombatDistance = 6;
		private const int MaximumCombatDistance = 8;

		public MercenaryMageAI( BaseCreature mobile ) : base( mobile )
		{
		}

		public override void RunTo( Mobile target )
		{
			if ( target == null || target.Deleted )
				return;

			int distance = (int)m_Mobile.GetDistanceToSqrt( target );

			if ( distance < MinimumCombatDistance )
			{
				RunFrom( target );
			}
			else if ( distance > MaximumCombatDistance && !MoveTo( target, true, PreferredCombatDistance ) )
			{
				OnFailedMove();
			}
		}
	}

	public class MercenaryBackpack : Backpack
	{
		[Constructable]
		public MercenaryBackpack()
		{
		}

		public MercenaryBackpack( Serial serial ) : base( serial )
		{
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );
			writer.Write( (int)0 );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );
			reader.ReadInt();
		}

		public override int DefaultMaxWeight
		{
			get
			{
				Mobile owner = Parent as Mobile;
				return owner is BaseMercenary ? owner.MaxWeight : base.DefaultMaxWeight;
			}
		}
	}
}
