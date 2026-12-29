using System;
using Server;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.WeaponLeveling
{
	public static class WeaponScrollLoot
	{
		// Настройки шансов выпадения (Config/WeaponLeveling.cfg)
		private static readonly double ChampionDropChance = WeaponLevelingConfig.Get("WeaponLeveling.ChampionDropChance", 0.25);
		private static readonly double EliteDropChance = WeaponLevelingConfig.Get("WeaponLeveling.EliteDropChance", 0.05);

		// Опасные монстры Lost Lands и подземелий, заменяющие отсутствующих Champion/Peerless боссов.
		private static readonly string[] DangerousDungeonMonsters = new string[]
		{
			"AncientWyrm",
			"WhiteWyrm",
			"Dragon",
			"Drake",
			"Wyvern",
			"Balron",
			"Daemon",
			"LichLord",
			"AncientLich",
			"BloodElemental",
			"PoisonElemental",
			"Titan",
			"Cyclops",
			"Efreet",
			"OphidianMatriarch",
			"OphidianArchmage",
			"TerathanMatriarch",
			"TerathanAvenger",
			"IceFiend",
			"EvilMageLord",
			"StoneGargoyle",
			"RottingCorpse",
			"Kraken",
			"SeaSerpent",
			"DeepSeaSerpent"
		};

		public static void Initialize()
		{
			// Обработчик вызывается из BaseCreature.OnDeath (в T2A нет EventSink.CreatureDeath).
		}

		public static bool IsDangerousDungeonMonster(BaseCreature victim)
		{
			if (victim == null)
				return false;

			string typeName = victim.GetType().Name;

			for (int i = 0; i < DangerousDungeonMonsters.Length; ++i)
			{
				if (String.Equals(DangerousDungeonMonsters[i], typeName, StringComparison.OrdinalIgnoreCase))
					return true;
			}

			return false;
		}

		public static void HandleCreatureDeath(BaseCreature victim, Container corpse)
		{
			if (victim == null || corpse == null || corpse.Deleted)
				return;

			// Игнорируем призванных и прирученных существ
			if (victim.Summoned || victim.Controlled || victim.NoKillAwards)
				return;

			double dropChance = 0.0;

			// Опасные монстры Lost Lands и подземелий (замена отсутствующих Champion/Peerless боссов)
			if (IsDangerousDungeonMonster(victim))
			{
				dropChance = ChampionDropChance;
			}
			// Парагоны или очень сильные монстры
			else if (victim.IsParagon || victim.Fame >= 5000)
			{
				dropChance = EliteDropChance;
			}

			if (dropChance > 0 && Utility.RandomDouble() < dropChance)
			{
				corpse.DropItem(new WeaponTemperingScroll());

				Mobile topDamager = GetTopDamager(victim);

				if (topDamager != null && topDamager.Player)
					topDamager.SendMessage(0x35, "В останках поверженного чудовища блеснул Свиток древней закалки оружия!");
			}
		}

		private static Mobile GetTopDamager(BaseCreature victim)
		{
			Mobile top = victim.LastKiller;

			if (top is BaseCreature)
				top = ((BaseCreature)top).GetMaster();

			if (top == null || !top.Player)
			{
				top = victim.FindMostTotalDamger(false);

				if (top is BaseCreature)
					top = ((BaseCreature)top).GetMaster();
			}

			return top;
		}
	}
}
