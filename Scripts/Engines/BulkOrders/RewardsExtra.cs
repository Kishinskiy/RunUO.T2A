using System;
using Server.Items;

namespace Server.Engines.BulkOrders
{
	public static class ExtraRewardUtil
	{
		public static int QuantityPoints( int quantity )
		{
			if ( quantity == 10 )
				return 10;
			else if ( quantity == 15 )
				return 25;
			else if ( quantity == 20 )
				return 50;

			return 0;
		}

		public static int WoodMaterialPoints( BulkMaterialType material )
		{
			switch ( material )
			{
				case BulkMaterialType.OakWood: return 300;
				case BulkMaterialType.AshWood: return 350;
				case BulkMaterialType.YewWood: return 400;
				case BulkMaterialType.Heartwood: return 450;
				case BulkMaterialType.Bloodwood: return 500;
				case BulkMaterialType.Frostwood: return 550;
			}

			return 0;
		}

		public static int WoodMaterialIndex( BulkMaterialType material )
		{
			switch ( material )
			{
				case BulkMaterialType.OakWood: return 1;
				case BulkMaterialType.AshWood: return 2;
				case BulkMaterialType.YewWood: return 3;
				case BulkMaterialType.Heartwood: return 4;
				case BulkMaterialType.Bloodwood: return 5;
				case BulkMaterialType.Frostwood: return 6;
			}

			return 0;
		}

		public static int MetalMaterialIndex( BulkMaterialType material )
		{
			if ( material >= BulkMaterialType.DullCopper && material <= BulkMaterialType.Valorite )
				return 1 + (int)( material - BulkMaterialType.DullCopper );

			return 0;
		}

		public static int QuantityIndex( int quantity )
		{
			return ( quantity == 20 ? 2 : quantity == 15 ? 1 : 0 );
		}

		public static int RandomizedGold( int gold )
		{
			int min = ( gold * 9 ) / 10;
			int max = ( gold * 10 ) / 9;

			return Utility.RandomMinMax( min, max );
		}
	}

	public sealed class TinkeringRewardCalculator : RewardCalculator
	{
		private static readonly ConstructCallback TinkerToolsCb = new ConstructCallback( CreateTinkerTools );
		private static readonly ConstructCallback LockpickCb = new ConstructCallback( CreateLockpicks );
		private static readonly ConstructCallback GargoylesPickaxeCb = new ConstructCallback( CreateGargoylesPickaxe );
		private static readonly ConstructCallback ProspectorsToolCb = new ConstructCallback( CreateProspectorsTool );
		private static readonly ConstructCallback PowderCb = new ConstructCallback( CreatePowder );
		private static readonly ConstructCallback ColoredAnvilCb = new ConstructCallback( CreateColoredAnvil );
		private static readonly ConstructCallback AncientHammerCb = new ConstructCallback( CreateAncientHammer );
		private static readonly ConstructCallback CbdCb = new ConstructCallback( CreateCbd );

		private static Item CreateTinkerTools( int type )
		{
			return new TinkerTools( type > 0 ? type : 150 );
		}

		private static Item CreateLockpicks( int type )
		{
			return new Lockpick( type > 0 ? type : 25 );
		}

		private static Item CreateGargoylesPickaxe( int type )
		{
			return new GargoylesPickaxe();
		}

		private static Item CreateProspectorsTool( int type )
		{
			return new ProspectorsTool();
		}

		private static Item CreatePowder( int type )
		{
			return new PowderOfTemperament();
		}

		private static Item CreateColoredAnvil( int type )
		{
			return new ColoredAnvil();
		}

		private static Item CreateAncientHammer( int type )
		{
			if ( type == 10 || type == 15 || type == 30 )
				return new AncientSmithyHammer( type );

			return new AncientSmithyHammer( 10 );
		}

		private static Item CreateCbd( int type )
		{
			return new ClothingBlessDeed();
		}

		public static readonly TinkeringRewardCalculator Instance = new TinkeringRewardCalculator();

		public override int ComputePoints( int quantity, bool exceptional, BulkMaterialType material, int itemCount, Type type )
		{
			int points = ExtraRewardUtil.QuantityPoints( quantity );

			switch ( itemCount )
			{
				case 3: points += 200; break;
				case 4: points += 300; break;
				case 5: points += 350; break;
				case 6: points += 400; break;
			}

			if ( material >= BulkMaterialType.DullCopper && material <= BulkMaterialType.Valorite )
				points += 200 + ( 50 * ( material - BulkMaterialType.DullCopper ) );

			if ( exceptional )
				points += 200;

			return points;
		}

		private static readonly int[][][] m_GoldTable = new int[][][]
		{
			new int[][] { new int[] { 150, 150, 225, 225, 300, 300, 350, 350, 400 }, new int[] { 225, 225, 325, 325, 450, 450, 450, 500, 500 }, new int[] { 300, 400, 500, 500, 600, 750, 750, 900, 900 } },
			new int[][] { new int[] { 300, 300, 400, 500, 600, 600, 600, 700, 700 }, new int[] { 450, 450, 650, 750, 900, 900, 900, 1000, 1000 }, new int[] { 600, 750, 850, 1000, 1200, 1800, 1800, 1800, 2000 } },
			new int[][] { new int[] { 2500, 2500, 2500, 3500, 3500, 3500, 4500, 4500, 4500 }, new int[] { 4000, 4000, 4000, 5500, 5500, 5500, 7000, 7000, 7000 }, new int[] { 6000, 7000, 7500, 8000, 8000, 9000, 9000, 10000, 10000 } },
			new int[][] { new int[] { 4000, 4000, 5000, 5750, 6500, 6500, 6500, 7500, 8500 }, new int[] { 6500, 6500, 7500, 8500, 10000, 10000, 10000, 12500, 12500 }, new int[] { 8000, 10000, 10000, 12500, 12500, 15000, 15000, 20000, 20000 } },
			new int[][] { new int[] { 4000, 4000, 4000, 5000, 5000, 5000, 6000, 6000, 6000 }, new int[] { 6000, 6000, 6000, 7500, 7500, 7500, 9000, 9000, 9000 }, new int[] { 8000, 9000, 9500, 10000, 10000, 15000, 17500, 17500, 17500 } },
			new int[][] { new int[] { 5000, 5000, 6000, 6750, 7500, 7500, 8500, 8500, 9500 }, new int[] { 7500, 7500, 8500, 9500, 11250, 11250, 11250, 15000, 15000 }, new int[] { 10000, 12500, 12500, 15000, 15000, 20000, 20000, 25000, 25000 } },
			new int[][] { new int[] { 4000, 4000, 4000, 5000, 5000, 5000, 7000, 7000, 7000 }, new int[] { 6000, 6000, 6000, 7500, 7500, 7500, 9000, 9000, 9000 }, new int[] { 8000, 9000, 9500, 10000, 10000, 15000, 15000, 20000, 20000 } },
			new int[][] { new int[] { 5000, 5000, 6000, 6750, 7500, 7500, 9000, 9000, 15000 }, new int[] { 7500, 7500, 8500, 9500, 11250, 11250, 15000, 15000, 15000 }, new int[] { 10000, 12500, 12500, 15000, 15000, 20000, 20000, 25000, 25000 } },
			new int[][] { new int[] { 5000, 5000, 6000, 6000, 7500, 7500, 9000, 9000, 10500 }, new int[] { 7500, 7500, 7500, 11250, 11250, 11250, 15000, 15000, 15000 }, new int[] { 10000, 10000, 12500, 15000, 15000, 20000, 20000, 25000, 25000 } },
			new int[][] { new int[] { 7500, 7500, 8500, 9500, 10000, 10000, 12500, 12500, 15000 }, new int[] { 11250, 11250, 12500, 13500, 15000, 15000, 20000, 20000, 25000 }, new int[] { 15000, 17500, 17500, 20000, 20000, 30000, 30000, 40000, 50000 } }
		};

		public override int ComputeGold( int quantity, bool exceptional, BulkMaterialType material, int itemCount, Type type )
		{
			int typeIndex = ( ( itemCount == 6 ? 3 : itemCount == 5 ? 2 : itemCount == 4 ? 1 : 0 ) * 2 ) + ( exceptional ? 1 : 0 );
			int quanIndex = ExtraRewardUtil.QuantityIndex( quantity );
			int mtrlIndex = ExtraRewardUtil.MetalMaterialIndex( material );

			if ( typeIndex < 0 || typeIndex >= m_GoldTable.Length )
				typeIndex = 0;

			int gold = m_GoldTable[typeIndex][quanIndex][mtrlIndex];

			return ExtraRewardUtil.RandomizedGold( gold );
		}

		public TinkeringRewardCalculator()
		{
			Groups = new RewardGroup[]
			{
				new RewardGroup( 0, new RewardItem( 1, TinkerToolsCb, 100 ) ),
				new RewardGroup( 50, new RewardItem( 1, TinkerToolsCb, 150 ), new RewardItem( 1, LockpickCb, 50 ) ),
				new RewardGroup( 100, new RewardItem( 1, TinkerToolsCb, 200 ) ),
				new RewardGroup( 200, new RewardItem( 1, LockpickCb, 100 ), new RewardItem( 1, ProspectorsToolCb ) ),
				new RewardGroup( 400, new RewardItem( 1, PowderCb ), new RewardItem( 1, GargoylesPickaxeCb ) ),
				new RewardGroup( 500, new RewardItem( 1, TinkerToolsCb, 250 ), new RewardItem( 1, ColoredAnvilCb ) ),
				new RewardGroup( 700, new RewardItem( 1, AncientHammerCb, 10 ), new RewardItem( 1, CbdCb ) ),
				new RewardGroup( 1000, new RewardItem( 1, AncientHammerCb, 15 ) )
			};
		}

	}

	public sealed class AlchemyRewardCalculator : RewardCalculator
	{
		private static readonly ConstructCallback MortarCb = new ConstructCallback( CreateMortar );
		private static readonly ConstructCallback BottleCb = new ConstructCallback( CreateBottle );
		private static readonly ConstructCallback RefreshCb = new ConstructCallback( CreateRefresh );
		private static readonly ConstructCallback HealCb = new ConstructCallback( CreateHeal );
		private static readonly ConstructCallback GreaterHealCb = new ConstructCallback( CreateGreaterHeal );
		private static readonly ConstructCallback HeatingStandCb = new ConstructCallback( CreateHeatingStand );
		private static readonly ConstructCallback CbdCb = new ConstructCallback( CreateCbd );

		private static Item CreateMortar( int type ){ return new MortarPestle( type > 0 ? type : 100 ); }
		private static Item CreateBottle( int type ){ return new Bottle( type > 0 ? type : 25 ); }
		private static Item CreateRefresh( int type ){ return new RefreshPotion(); }
		private static Item CreateHeal( int type ){ return new HealPotion(); }
		private static Item CreateGreaterHeal( int type ){ return new GreaterHealPotion(); }
		private static Item CreateHeatingStand( int type ){ return new HeatingStand(); }
		private static Item CreateCbd( int type ){ return new ClothingBlessDeed(); }

		public static readonly AlchemyRewardCalculator Instance = new AlchemyRewardCalculator();

		public override int ComputePoints( int quantity, bool exceptional, BulkMaterialType material, int itemCount, Type type )
		{
			int points = ExtraRewardUtil.QuantityPoints( quantity );

			if ( itemCount == 2 )
				points += 150;
			else if ( itemCount == 3 )
			{
				if ( type == typeof( RefreshPotion ) || type == typeof( HealPotion ) || type == typeof( CurePotion ) )
					points += 250;
				else
					points += 300;
			}
			else if ( itemCount == 4 )
				points += 200;
			else if ( itemCount == 5 )
				points += 400;
			else if ( itemCount == 6 )
				points += 350;

			return points;
		}

		private static readonly int[][] m_GoldTable = new int[][]
		{
			new int[] { 150, 225, 300 },
			new int[] { 250, 375, 500 },
			new int[] { 4000, 6000, 8000 },
			new int[] { 5000, 7500, 10000 },
			new int[] { 7500, 11250, 15000 },
			new int[] { 7500, 11250, 15000 }
		};

		public override int ComputeGold( int quantity, bool exceptional, BulkMaterialType material, int itemCount, Type type )
		{
			int index = itemCount - 1;

			if ( index < 0 )
				index = 0;
			else if ( index >= m_GoldTable.Length )
				index = m_GoldTable.Length - 1;

			int gold = m_GoldTable[index][ExtraRewardUtil.QuantityIndex( quantity )];

			return ExtraRewardUtil.RandomizedGold( gold );
		}

		public AlchemyRewardCalculator()
		{
			Groups = new RewardGroup[]
			{
				new RewardGroup( 0, new RewardItem( 1, MortarCb, 100 ) ),
				new RewardGroup( 50, new RewardItem( 1, MortarCb, 150 ), new RewardItem( 1, BottleCb, 25 ) ),
				new RewardGroup( 100, new RewardItem( 1, MortarCb, 200 ), new RewardItem( 1, RefreshCb ) ),
				new RewardGroup( 200, new RewardItem( 1, MortarCb, 250 ), new RewardItem( 1, HealCb ) ),
				new RewardGroup( 400, new RewardItem( 1, GreaterHealCb ), new RewardItem( 1, BottleCb, 50 ) ),
				new RewardGroup( 600, new RewardItem( 1, HeatingStandCb ), new RewardItem( 1, CbdCb ) ),
				new RewardGroup( 1000, new RewardItem( 1, CbdCb ) )
			};
		}

	}

	public sealed class InscriptionRewardCalculator : RewardCalculator
	{
		private static readonly ConstructCallback PenCb = new ConstructCallback( CreatePen );
		private static readonly ConstructCallback ScrollCb = new ConstructCallback( CreateScroll );
		private static readonly ConstructCallback RunebookCb = new ConstructCallback( CreateRunebook );
		private static readonly ConstructCallback SpellbookCb = new ConstructCallback( CreateSpellbook );
		private static readonly ConstructCallback CbdCb = new ConstructCallback( CreateCbd );

		private static Item CreatePen( int type ){ return new ScribesPen( type > 0 ? type : 100 ); }
		private static Item CreateScroll( int type ){ return new BlankScroll( type > 0 ? type : 50 ); }
		private static Item CreateRunebook( int type ){ return new Runebook(); }
		private static Item CreateSpellbook( int type ){ return new Spellbook(); }
		private static Item CreateCbd( int type ){ return new ClothingBlessDeed(); }

		public static readonly InscriptionRewardCalculator Instance = new InscriptionRewardCalculator();

		private RewardType[] m_Types = new RewardType[]
		{
			new RewardType( 200, typeof( ClumsyScroll ), typeof( FeeblemindScroll ), typeof( WeakenScroll ) ),
			new RewardType( 300, typeof( CurseScroll ), typeof( GreaterHealScroll ), typeof( RecallScroll ) ),
			new RewardType( 250, typeof( HealScroll ), typeof( AgilityScroll ), typeof( CunningScroll ), typeof( CureScroll ), typeof( StrengthScroll ) ),
			new RewardType( 300, typeof( BladeSpiritsScroll ), typeof( DispelFieldScroll ), typeof( MagicReflectScroll ), typeof( ParalyzeScroll ), typeof( SummonCreatureScroll ) ),
			new RewardType( 350, typeof( ChainLightningScroll ), typeof( FlamestrikeScroll ), typeof( ManaVampireScroll ), typeof( MeteorSwarmScroll ), typeof( PolymorphScroll ) ),
			new RewardType( 400, typeof( SummonAirElementalScroll ), typeof( SummonDaemonScroll ), typeof( SummonEarthElementalScroll ), typeof( SummonFireElementalScroll ), typeof( SummonWaterElementalScroll ) ),
			new RewardType( 450, typeof( Spellbook ), typeof( Runebook ) )
		};

		public override int ComputePoints( int quantity, bool exceptional, BulkMaterialType material, int itemCount, Type type )
		{
			int points = ExtraRewardUtil.QuantityPoints( quantity );

			if ( itemCount > 1 )
				points += LookupTypePoints( m_Types, type );

			return points;
		}

		private static readonly int[][] m_GoldTable = new int[][]
		{
			new int[] { 150, 225, 300 },
			new int[] { 3000, 4500, 6000 },
			new int[] { 4000, 6000, 8000 },
			new int[] { 5000, 7500, 10000 },
			new int[] { 7500, 11250, 15000 },
			new int[] { 7500, 11250, 15000 }
		};

		public override int ComputeGold( int quantity, bool exceptional, BulkMaterialType material, int itemCount, Type type )
		{
			int index = itemCount - 1;

			if ( index < 0 )
				index = 0;
			else if ( index >= m_GoldTable.Length )
				index = m_GoldTable.Length - 1;

			int gold = m_GoldTable[index][ExtraRewardUtil.QuantityIndex( quantity )];

			return ExtraRewardUtil.RandomizedGold( gold );
		}

		public InscriptionRewardCalculator()
		{
			Groups = new RewardGroup[]
			{
				new RewardGroup( 0, new RewardItem( 1, PenCb, 100 ) ),
				new RewardGroup( 50, new RewardItem( 1, PenCb, 150 ), new RewardItem( 1, ScrollCb, 25 ) ),
				new RewardGroup( 100, new RewardItem( 1, PenCb, 200 ), new RewardItem( 1, ScrollCb, 50 ) ),
				new RewardGroup( 200, new RewardItem( 1, PenCb, 250 ), new RewardItem( 1, RunebookCb ) ),
				new RewardGroup( 400, new RewardItem( 1, SpellbookCb ), new RewardItem( 1, ScrollCb, 100 ) ),
				new RewardGroup( 700, new RewardItem( 1, CbdCb ) )
			};
		}
	}

	public sealed class CookingRewardCalculator : RewardCalculator
	{
		private static readonly ConstructCallback SkilletCb = new ConstructCallback( CreateSkillet );
		private static readonly ConstructCallback CakeCb = new ConstructCallback( CreateCake );
		private static readonly ConstructCallback CookiesCb = new ConstructCallback( CreateCookies );
		private static readonly ConstructCallback MealCb = new ConstructCallback( CreateMeal );
		private static readonly ConstructCallback CbdCb = new ConstructCallback( CreateCbd );

		private static Item CreateSkillet( int type ){ return new Skillet( type > 0 ? type : 100 ); }
		private static Item CreateCake( int type ){ return new Cake(); }
		private static Item CreateCookies( int type ){ return new Cookies(); }
		private static Item CreateMeal( int type ){ return new CookedBird( type > 0 ? type : 10 ); }
		private static Item CreateCbd( int type ){ return new ClothingBlessDeed(); }

		public static readonly CookingRewardCalculator Instance = new CookingRewardCalculator();

		private RewardType[] m_Types = new RewardType[]
		{
			new RewardType( 200, typeof( SackFlour ), typeof( Dough ) ),
			new RewardType( 250, typeof( UnbakedFruitPie ), typeof( UnbakedPeachCobbler ), typeof( UnbakedApplePie ), typeof( UnbakedPumpkinPie ) ),
			new RewardType( 300, typeof( CookedBird ), typeof( FishSteak ), typeof( FriedEggs ), typeof( LambLeg ), typeof( Ribs ) ),
			new RewardType( 350, typeof( Cookies ), typeof( Cake ), typeof( Muffins ) )
		};

		public override int ComputePoints( int quantity, bool exceptional, BulkMaterialType material, int itemCount, Type type )
		{
			int points = ExtraRewardUtil.QuantityPoints( quantity );

			if ( exceptional )
				points += 200;

			if ( itemCount > 1 )
				points += LookupTypePoints( m_Types, type );

			return points;
		}

		private static readonly int[][] m_GoldTable = new int[][]
		{
			new int[] { 150, 225, 300 },
			new int[] { 3000, 4500, 6000 },
			new int[] { 4000, 6000, 8000 },
			new int[] { 5000, 7500, 10000 },
			new int[] { 7500, 11250, 15000 },
			new int[] { 7500, 11250, 15000 }
		};

		public override int ComputeGold( int quantity, bool exceptional, BulkMaterialType material, int itemCount, Type type )
		{
			int index = itemCount - 1;

			if ( index < 0 )
				index = 0;
			else if ( index >= m_GoldTable.Length )
				index = m_GoldTable.Length - 1;

			int gold = m_GoldTable[index][ExtraRewardUtil.QuantityIndex( quantity )];

			return ExtraRewardUtil.RandomizedGold( gold );
		}

		public CookingRewardCalculator()
		{
			Groups = new RewardGroup[]
			{
				new RewardGroup( 0, new RewardItem( 1, SkilletCb, 100 ) ),
				new RewardGroup( 50, new RewardItem( 1, SkilletCb, 150 ), new RewardItem( 1, CookiesCb ) ),
				new RewardGroup( 100, new RewardItem( 1, SkilletCb, 200 ), new RewardItem( 1, CakeCb ) ),
				new RewardGroup( 200, new RewardItem( 1, SkilletCb, 250 ), new RewardItem( 1, MealCb, 10 ) ),
				new RewardGroup( 400, new RewardItem( 1, MealCb, 25 ), new RewardItem( 1, CakeCb ) ),
				new RewardGroup( 700, new RewardItem( 1, CbdCb ) )
			};
		}
	}

	public sealed class FletchingRewardCalculator : RewardCalculator
	{
		private static readonly ConstructCallback ToolsCb = new ConstructCallback( CreateTools );
		private static readonly ConstructCallback RunicCb = new ConstructCallback( CreateRunic );
		private static readonly ConstructCallback ArrowCb = new ConstructCallback( CreateArrow );
		private static readonly ConstructCallback ShaftCb = new ConstructCallback( CreateShaft );
		private static readonly ConstructCallback CbdCb = new ConstructCallback( CreateCbd );

		private static Item CreateTools( int type ){ return new FletcherTools( type > 0 ? type : 100 ); }
		private static Item CreateRunic( int type )
		{
			switch ( type )
			{
				default:
				case 0: return new RunicFletcherTool( CraftResource.OakWood, 45 );
				case 1: return new RunicFletcherTool( CraftResource.AshWood, 35 );
				case 2: return new RunicFletcherTool( CraftResource.YewWood, 25 );
				case 3: return new RunicFletcherTool( CraftResource.Heartwood, 15 );
			}
		}
		private static Item CreateArrow( int type ){ return new Arrow( type > 0 ? type : 100 ); }
		private static Item CreateShaft( int type ){ return new Shaft( type > 0 ? type : 100 ); }
		private static Item CreateCbd( int type ){ return new ClothingBlessDeed(); }

		public static readonly FletchingRewardCalculator Instance = new FletchingRewardCalculator();

		private RewardType[] m_Types = new RewardType[]
		{
			new RewardType( 200, typeof( Arrow ), typeof( Bolt ) ),
			new RewardType( 300, typeof( Bow ) ),
			new RewardType( 300, typeof( Crossbow ), typeof( HeavyCrossbow ) )
		};

		public override int ComputePoints( int quantity, bool exceptional, BulkMaterialType material, int itemCount, Type type )
		{
			int points = ExtraRewardUtil.QuantityPoints( quantity );

			if ( exceptional )
				points += 200;

			points += ExtraRewardUtil.WoodMaterialPoints( material );

			if ( itemCount > 1 )
				points += LookupTypePoints( m_Types, type );

			return points;
		}

		private static readonly int[][][] m_GoldTable = new int[][][]
		{
			new int[][] { new int[] { 150, 150, 225, 225, 300, 300, 400 }, new int[] { 225, 225, 325, 325, 450, 450, 600 }, new int[] { 300, 400, 500, 500, 600, 750, 1000 } },
			new int[][] { new int[] { 300, 300, 400, 500, 600, 600, 800 }, new int[] { 450, 450, 650, 750, 900, 900, 1200 }, new int[] { 600, 750, 850, 1000, 1200, 1800, 2400 } },
			new int[][] { new int[] { 4000, 4000, 4000, 5000, 5000, 5000, 6666 }, new int[] { 6000, 6000, 6000, 7500, 7500, 7500, 10000 }, new int[] { 8000, 9000, 9500, 10000, 10000, 15000, 20000 } },
			new int[][] { new int[] { 5000, 5000, 6000, 6750, 7500, 7500, 10000 }, new int[] { 7500, 7500, 8500, 9500, 11250, 11250, 15000 }, new int[] { 10000, 12500, 12500, 15000, 15000, 20000, 26666 } },
			new int[][] { new int[] { 5000, 5000, 6000, 6000, 7500, 7500, 10000 }, new int[] { 7500, 7500, 7500, 11250, 11250, 11250, 15000 }, new int[] { 10000, 10000, 12500, 15000, 15000, 20000, 26666 } },
			new int[][] { new int[] { 7500, 7500, 8500, 9500, 10000, 10000, 13333 }, new int[] { 11250, 11250, 12500, 13500, 15000, 15000, 20000 }, new int[] { 15000, 17500, 17500, 20000, 20000, 30000, 40000 } }
		};

		public override int ComputeGold( int quantity, bool exceptional, BulkMaterialType material, int itemCount, Type type )
		{
			int typeIndex = ( ( itemCount == 5 ? 2 : itemCount == 4 ? 1 : 0 ) * 2 ) + ( exceptional ? 1 : 0 );

			if ( typeIndex < 0 || typeIndex >= m_GoldTable.Length )
				typeIndex = 0;

			int gold = m_GoldTable[typeIndex][ExtraRewardUtil.QuantityIndex( quantity )][ExtraRewardUtil.WoodMaterialIndex( material )];

			return ExtraRewardUtil.RandomizedGold( gold );
		}

		public FletchingRewardCalculator()
		{
			Groups = new RewardGroup[]
			{
				new RewardGroup( 0, new RewardItem( 1, ToolsCb, 100 ) ),
				new RewardGroup( 50, new RewardItem( 1, ToolsCb, 150 ), new RewardItem( 1, ArrowCb, 100 ) ),
				new RewardGroup( 100, new RewardItem( 1, ToolsCb, 200 ), new RewardItem( 1, ShaftCb, 100 ) ),
				new RewardGroup( 200, new RewardItem( 1, ToolsCb, 250 ), new RewardItem( 1, RunicCb, 0 ) ),
				new RewardGroup( 400, new RewardItem( 1, RunicCb, 1 ), new RewardItem( 1, ToolsCb, 250 ) ),
				new RewardGroup( 600, new RewardItem( 1, RunicCb, 2 ), new RewardItem( 1, CbdCb ) ),
				new RewardGroup( 800, new RewardItem( 1, RunicCb, 3 ) )
			};
		}
	}

	public sealed class CarpentryRewardCalculator : RewardCalculator
	{
		private static readonly ConstructCallback SawCb = new ConstructCallback( CreateSaw );
		private static readonly ConstructCallback RunicSawCb = new ConstructCallback( CreateRunicSaw );
		private static readonly ConstructCallback HideDeedCb = new ConstructCallback( CreateHideDeed );
		private static readonly ConstructCallback TapestryDeedCb = new ConstructCallback( CreateTapestryDeed );
		private static readonly ConstructCallback BearRugDeedCb = new ConstructCallback( CreateBearRugDeed );
		private static readonly ConstructCallback CbdCb = new ConstructCallback( CreateCbd );

		private static Item CreateSaw( int type ){ return new DovetailSaw( type > 0 ? type : 100 ); }
		private static Item CreateRunicSaw( int type )
		{
			switch ( type )
			{
				default:
				case 0: return new RunicDovetailSaw( CraftResource.OakWood, 45 );
				case 1: return new RunicDovetailSaw( CraftResource.AshWood, 35 );
				case 2: return new RunicDovetailSaw( CraftResource.YewWood, 25 );
				case 3: return new RunicDovetailSaw( CraftResource.Heartwood, 15 );
			}
		}
		private static Item CreateHideDeed( int type )
		{
			switch ( Utility.Random( 4 ) )
			{
				default:
				case 0: return new SmallStretchedHideEastDeed();
				case 1: return new SmallStretchedHideSouthDeed();
				case 2: return new MediumStretchedHideEastDeed();
				case 3: return new MediumStretchedHideSouthDeed();
			}
		}
		private static Item CreateTapestryDeed( int type )
		{
			switch ( Utility.Random( 4 ) )
			{
				default:
				case 0: return new LightFlowerTapestryEastDeed();
				case 1: return new LightFlowerTapestrySouthDeed();
				case 2: return new DarkFlowerTapestryEastDeed();
				case 3: return new DarkFlowerTapestrySouthDeed();
			}
		}
		private static Item CreateBearRugDeed( int type )
		{
			switch ( Utility.Random( 4 ) )
			{
				default:
				case 0: return new BrownBearRugEastDeed();
				case 1: return new BrownBearRugSouthDeed();
				case 2: return new PolarBearRugEastDeed();
				case 3: return new PolarBearRugSouthDeed();
			}
		}
		private static Item CreateCbd( int type ){ return new ClothingBlessDeed(); }

		public static readonly CarpentryRewardCalculator Instance = new CarpentryRewardCalculator();

		private RewardType[] m_Types = new RewardType[]
		{
			new RewardType( 250, typeof( TallCabinet ), typeof( ShortCabinet ) ),
			new RewardType( 250, typeof( RedArmoire ), typeof( ElegantArmoire ), typeof( MapleArmoire ), typeof( CherryArmoire ), typeof( FancyArmoire ), typeof( Armoire ) ),
			new RewardType( 300, typeof( PlainWoodenChest ), typeof( OrnateWoodenChest ), typeof( GildedWoodenChest ), typeof( WoodenFootLocker ), typeof( FinishedWoodenChest ), typeof( WoodenChest ) ),
			new RewardType( 250, typeof( LapHarp ), typeof( Lute ), typeof( Drums ), typeof( Harp ) ),
			new RewardType( 200, typeof( GnarledStaff ), typeof( QuarterStaff ), typeof( ShepherdsCrook ) ),
			new RewardType( 300, typeof( WoodenBox ), typeof( EmptyBookcase ), typeof( WoodenBench ), typeof( WoodenThrone ) )
		};

		public override int ComputePoints( int quantity, bool exceptional, BulkMaterialType material, int itemCount, Type type )
		{
			int points = ExtraRewardUtil.QuantityPoints( quantity );

			if ( exceptional )
				points += 200;

			points += ExtraRewardUtil.WoodMaterialPoints( material );

			if ( itemCount > 1 )
				points += LookupTypePoints( m_Types, type );

			return points;
		}

		private static readonly int[][][] m_GoldTable = new int[][][]
		{
			new int[][] { new int[] { 150, 150, 225, 225, 300, 300, 400 }, new int[] { 225, 225, 325, 325, 450, 450, 500 }, new int[] { 300, 400, 500, 500, 600, 750, 1000 } },
			new int[][] { new int[] { 300, 300, 400, 500, 600, 600, 800 }, new int[] { 450, 450, 650, 750, 900, 900, 1000 }, new int[] { 600, 750, 850, 1000, 1200, 1800, 2000 } },
			new int[][] { new int[] { 2000, 2000, 2000, 2500, 2500, 2500, 3000 }, new int[] { 3000, 3000, 3000, 3750, 3750, 3750, 4000 }, new int[] { 4000, 4500, 4500, 5000, 5000, 7500, 8000 } },
			new int[][] { new int[] { 2500, 2500, 3000, 3350, 3350, 4000, 4500 }, new int[] { 3750, 3750, 4250, 4750, 5200, 5200, 6000 }, new int[] { 5000, 6100, 6100, 7000, 7000, 10000, 12000 } },
			new int[][] { new int[] { 4000, 4000, 4000, 5000, 5000, 5000, 6000 }, new int[] { 6000, 6000, 6000, 7500, 7500, 7500, 9000 }, new int[] { 8000, 9000, 9500, 10000, 10000, 15000, 18000 } },
			new int[][] { new int[] { 5000, 5000, 6000, 6750, 7500, 7500, 9000 }, new int[] { 7500, 7500, 8500, 9500, 11250, 11250, 12000 }, new int[] { 10000, 12500, 12500, 15000, 15000, 20000, 25000 } },
			new int[][] { new int[] { 5000, 5000, 6000, 6000, 7500, 7500, 9000 }, new int[] { 7500, 7500, 7500, 11250, 11250, 11250, 13000 }, new int[] { 10000, 10000, 12500, 15000, 15000, 20000, 25000 } },
			new int[][] { new int[] { 7500, 7500, 8500, 9500, 10000, 10000, 12000 }, new int[] { 11250, 11250, 12500, 13500, 15000, 15000, 17000 }, new int[] { 15000, 17500, 17500, 20000, 20000, 30000, 35000 } }
		};

		public override int ComputeGold( int quantity, bool exceptional, BulkMaterialType material, int itemCount, Type type )
		{
			int typeIndex = ( ( itemCount >= 5 ? 2 : itemCount == 4 ? 1 : 0 ) * 2 ) + ( exceptional ? 1 : 0 );

			if ( typeIndex < 0 || typeIndex >= m_GoldTable.Length )
				typeIndex = 0;

			int gold = m_GoldTable[typeIndex][ExtraRewardUtil.QuantityIndex( quantity )][ExtraRewardUtil.WoodMaterialIndex( material )];

			return ExtraRewardUtil.RandomizedGold( gold );
		}

		public CarpentryRewardCalculator()
		{
			Groups = new RewardGroup[]
			{
				new RewardGroup( 0, new RewardItem( 1, SawCb, 100 ) ),
				new RewardGroup( 50, new RewardItem( 1, SawCb, 150 ), new RewardItem( 1, HideDeedCb ) ),
				new RewardGroup( 100, new RewardItem( 1, SawCb, 200 ), new RewardItem( 1, TapestryDeedCb ) ),
				new RewardGroup( 200, new RewardItem( 1, SawCb, 250 ), new RewardItem( 1, BearRugDeedCb ) ),
				new RewardGroup( 400, new RewardItem( 1, RunicSawCb, 0 ), new RewardItem( 1, HideDeedCb ) ),
				new RewardGroup( 600, new RewardItem( 1, RunicSawCb, 1 ), new RewardItem( 1, BearRugDeedCb ) ),
				new RewardGroup( 800, new RewardItem( 1, RunicSawCb, 2 ), new RewardItem( 1, CbdCb ) ),
				new RewardGroup( 1000, new RewardItem( 1, RunicSawCb, 3 ) )
			};
		}
	}
}
