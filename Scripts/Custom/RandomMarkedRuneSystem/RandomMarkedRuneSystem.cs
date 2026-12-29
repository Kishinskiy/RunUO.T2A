using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml;
using Server;
using Server.Commands;
using Server.Items;
using Server.Mobiles;
using Server.Regions;

namespace Server.Custom
{
	public class CustomTreasureSpot
	{
		public string Title { get; }
		public Point3D Location { get; }
		public Map Map { get; }
		public int Radius { get; }
		public int Hue { get; }

		public CustomTreasureSpot(string title, int x, int y, int z, Map map, int radius, int hue)
		{
			Title = title;
			Location = new Point3D(x, y, z);
			Map = map;
			Radius = radius;
			Hue = hue;
		}
	}

	public static class RandomMarkedRuneSystem
	{
		private static readonly string XmlPath =
			Path.Combine(Core.BaseDirectory, "Data", "Custom", "CustomRuneSpots.xml");

		public static List<CustomTreasureSpot> XmlTreasureSpots { get; private set; } = new List<CustomTreasureSpot>();

		public static void Initialize()
		{
			LoadSpotsFromXml();

			CommandSystem.Register("ReloadRuneSpots", AccessLevel.Administrator, new CommandEventHandler(ReloadRuneSpots_OnCommand));
			CommandSystem.Register("GiveRandomRunes", AccessLevel.GameMaster, new CommandEventHandler(GiveRandomRunes_OnCommand));

			// Таймер раз в 2 секунды проверяет, не прилетел ли игрок к точке активной SecretStashRune
			Timer.DelayCall(TimeSpan.FromSeconds(2.0), TimeSpan.FromSeconds(2.0), CheckPlayersForStashRunes);
		}

		private static void ReloadRuneSpots_OnCommand(CommandEventArgs e)
		{
			LoadSpotsFromXml();
			e.Mobile.SendMessage(0x35, $"[RandomRunes] Загружено особых точек из XML: {XmlTreasureSpots.Count}.");
		}

		private static void GiveRandomRunes_OnCommand(CommandEventArgs e)
		{
			for (int i = 0; i < 5; i++)
			{
				e.Mobile.AddToBackpack(CreateRandomMarkedRune());
			}

			e.Mobile.SendMessage(0x44, "5 случайных размеченных рун тайников добавлены в ваш рюкзак.");
		}

		private static void CheckPlayersForStashRunes()
		{
			foreach (Mobile m in World.Mobiles.Values)
			{
				PlayerMobile pm = m as PlayerMobile;

				if (pm == null || pm.Deleted || pm.NetState == null || !pm.Alive || pm.Backpack == null)
					continue;

				Item[] runes = pm.Backpack.FindItemsByType(typeof(SecretStashRune), true);

				for (int i = 0; i < runes.Length; i++)
				{
					SecretStashRune stashRune = runes[i] as SecretStashRune;

					if (stashRune != null && !stashRune.Claimed)
						stashRune.TryTriggerAtLocation(pm);
				}
			}
		}

		public static void LoadSpotsFromXml()
		{
			XmlTreasureSpots.Clear();

			if (!File.Exists(XmlPath))
			{
				Console.WriteLine(
					$"[RandomRunes] Файл {XmlPath} не найден. Все руны будут генерироваться случайно по карте.");
				return;
			}

			try
			{
				XmlDocument doc = new XmlDocument();
				doc.Load(XmlPath);

				XmlNodeList nodes = doc.SelectNodes("//Spot");

				if (nodes == null)
					return;

				foreach (XmlNode node in nodes)
				{
					XmlElement el = node as XmlElement;

					if (el == null)
						continue;

					CustomTreasureSpot spot = ParseSpotElement(el);

					if (spot != null)
						XmlTreasureSpots.Add(spot);
				}

				Console.WriteLine($"[RandomRunes] Загружено особых точек из XML: {XmlTreasureSpots.Count}.");
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[RandomRunes] Ошибка чтения CustomRuneSpots.xml: {ex.Message}");
			}
		}

		private static CustomTreasureSpot ParseSpotElement(XmlElement el)
		{
			string title = GetStringAttribute(el, "title", "Древний тайник");
			int x = GetIntAttribute(el, "x", 0);
			int y = GetIntAttribute(el, "y", 0);
			int z = GetIntAttribute(el, "z", 0);
			string mapName = GetStringAttribute(el, "map", "Felucca");
			string hueStr = GetStringAttribute(el, "hue", "0x490");

			// Если в XML не указан radius, для глубинных точек берем разброс 25, для остальных 10
			int defaultRadius = (el.ParentNode != null && el.ParentNode.Name == "DungeonDeepPoints") ? 25 : 10;
			int radius = GetIntAttribute(el, "radius", defaultRadius);

			if (x == 0 && y == 0)
				return null;

			// В T2A зарегистрирована только Felucca; неизвестные карты и Trammel-координаты
			// используем на Felucca, чтобы не создавать руны на несуществующих картах.
			Map map = ResolveMap(mapName);
			int hue = ParseHue(hueStr);

			return new CustomTreasureSpot(title, x, y, z, map, radius, hue);
		}

		private static string GetStringAttribute(XmlElement el, string name, string defaultValue)
		{
			string value = el.GetAttribute(name);

			if (string.IsNullOrWhiteSpace(value))
				return defaultValue;

			return value.Trim();
		}

		private static int GetIntAttribute(XmlElement el, string name, int defaultValue)
		{
			string value = el.GetAttribute(name);

			if (string.IsNullOrWhiteSpace(value))
				return defaultValue;

			int parsed;

			if (int.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
				return parsed;

			return defaultValue;
		}

		private static Map ResolveMap(string mapName)
		{
			if (!string.IsNullOrWhiteSpace(mapName))
			{
				try
				{
					Map parsed = Map.Parse(mapName);

					if (parsed != null && parsed != Map.Internal)
						return parsed == Map.Felucca ? parsed : Map.Felucca;
				}
				catch
				{
					// В Felucca-only мире другие карты не зарегистрированы.
				}
			}

			return Map.Felucca;
		}

		private static int ParseHue(string hueStr)
		{
			if (string.IsNullOrWhiteSpace(hueStr))
				return 0x481;

			hueStr = hueStr.Trim();

			if (hueStr.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
			{
				int hexVal;

				if (int.TryParse(hueStr.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out hexVal))
					return hexVal;
			}
			else
			{
				int decVal;

				if (int.TryParse(hueStr, out decVal))
					return decVal;
			}

			return 0x481;
		}

		public static void HandleCreatureDeath(BaseCreature bc, Container corpse)
		{
			// В T2A нет EventSink.CreatureDeath, поэтому хук вызывается из BaseCreature.OnDeath.
			if (bc == null || corpse == null || corpse.Deleted || bc.Controlled || bc.Summoned || bc.NoKillAwards)
				return;

			double chance = 0.0;

			// BasePeerless в T2A отсутствует, поэтому учитываем чемпионов и очень сильных монстров.
			if (bc is BaseChampion || bc.Fame >= 24000)
				chance = 0.25;
			else if (bc.Fame >= 15000)
				chance = 0.08;
			else if (bc.Fame >= 7000)
				chance = 0.025;

			if (bc.IsParagon)
				chance += 0.05;

			if (chance > 0 && Utility.RandomDouble() < chance)
			{
				corpse.DropItem(CreateRandomMarkedRune());
			}
		}

		public static RecallRune CreateRandomMarkedRune()
		{
			// 30% шанс выбрать случайную точку из XML
			if (XmlTreasureSpots.Count > 0 && Utility.RandomDouble() < 0.30)
			{
				RecallRune fromXml = CreateFromXmlSpot();

				if (fromXml != null)
					return fromXml;
			}

			// 70% шанс сгенерировать полностью случайную точку в диких землях
			return CreateProceduralWorldRune();
		}

		private static RecallRune CreateFromXmlSpot()
		{
			CustomTreasureSpot spot = XmlTreasureSpots[Utility.Random(XmlTreasureSpots.Count)];
			Map map = spot.Map == null || spot.Map == Map.Internal ? Map.Felucca : spot.Map;
			Point3D finalLoc = Point3D.Zero;

			int r = Math.Max(0, spot.Radius);

			if (r > 0)
			{
				for (int i = 0; i < 40; i++)
				{
					int x = spot.Location.X + Utility.RandomMinMax(-r, r);
					int y = spot.Location.Y + Utility.RandomMinMax(-r, r);
					int z = map.GetAverageZ(x, y);

					if (map.CanSpawnMobile(x, y, z))
					{
						finalLoc = new Point3D(x, y, z);
						break;
					}
				}
			}
			else
			{
				int z = map.GetAverageZ(spot.Location.X, spot.Location.Y);

				if (map.CanSpawnMobile(spot.Location.X, spot.Location.Y, z))
					finalLoc = new Point3D(spot.Location.X, spot.Location.Y, z);
			}

			// Если точка из XML оказалась недоступной (например, старые координаты другой карты),
			// не создаём тайник в воде/стене — уходим в процедурную генерацию.
			if (finalLoc == Point3D.Zero)
			{
				finalLoc = FindValidSurfacePoint(Map.Felucca);

				if (finalLoc == Point3D.Zero)
					return null;
			}

			string desc = $"Загадочная руна: {spot.Title} ({finalLoc.X}, {finalLoc.Y}) [{map.Name}]";
			int hue = spot.Hue > 0 ? spot.Hue : 0x490;

			return new SecretStashRune(finalLoc, map, desc, hue);
		}

		private static RecallRune CreateProceduralWorldRune()
		{
			// В T2A доступна только Felucca.
			Map map = Map.Felucca;
			Point3D loc = FindValidSurfacePoint(map);

			if (loc == Point3D.Zero)
			{
				loc = FindValidSurfacePointFallback(map);
			}

			string areaName = "Неизведанные земли";

			if (loc != Point3D.Zero)
			{
				Region reg = Region.Find(loc, map);

				if (reg != null && !string.IsNullOrWhiteSpace(reg.Name))
					areaName = reg.Name;
			}

			string desc = $"Загадочная руна: Тайник — {areaName} ({loc.X}, {loc.Y}) [{map.Name}]";
			int hue = 0x489;

			return new SecretStashRune(loc, map, desc, hue);
		}

		private static Point3D FindValidSurfacePoint(Map map)
		{
			if (map == null || map == Map.Internal || map != Map.Felucca)
				map = Map.Felucca;

			int minX = 200, maxX = 4800, minY = 200, maxY = 3900;

			for (int attempt = 0; attempt < 120; attempt++)
			{
				int x = Utility.RandomMinMax(minX, maxX);
				int y = Utility.RandomMinMax(minY, maxY);
				int z = map.GetAverageZ(x, y);

				if (!map.CanSpawnMobile(x, y, z))
					continue;

				Region reg = Region.Find(new Point3D(x, y, z), map);
				if (reg != null && (reg.IsPartOf(typeof(TownRegion)) || reg.IsPartOf(typeof(HouseRegion)) ||
				                    reg.IsPartOf(typeof(GuardedRegion))))
					continue;

				return new Point3D(x, y, z);
			}

			return Point3D.Zero;
		}

		private static Point3D FindValidSurfacePointFallback(Map map)
		{
			// Резервная точка в районе Британии, если случайный поиск не дал результата.
			for (int attempt = 0; attempt < 40; attempt++)
			{
				int x = Utility.RandomMinMax(1200, 2000);
				int y = Utility.RandomMinMax(1200, 2000);
				int z = map.GetAverageZ(x, y);

				if (map.CanSpawnMobile(x, y, z))
					return new Point3D(x, y, z);
			}

			return new Point3D(1500, 1500, map.GetAverageZ(1500, 1500));
		}

		public static void SpawnSecretStashAt(Point3D loc, Map map)
		{
			if (map == null || map == Map.Internal)
				map = Map.Felucca;

			WoodenChest chest = new WoodenChest
			{
				Name = map == Map.Felucca ? "Древний тайник контрабандистов [Felucca]" : "Забытый тайник странника",
				Hue = 0x481,
				Movable = false
			};
			int mult = map == Map.Felucca ? 2 : 1;
			chest.DropItem(new Gold(Utility.RandomMinMax(3000, 7000) * mult));
			for (int i = 0; i < 3 * mult; i++)
				chest.DropItem(Loot.RandomGem());
			if (Utility.RandomDouble() < 0.25)
			{
				// В T2A нет SkillCapScroll; редкой наградой служит карта сокровищ высокого уровня.
				chest.DropItem(new TreasureMap(Utility.RandomMinMax(4, 6), Map.Felucca));
			}
			chest.MoveToWorld(loc, map);
			int guardCount = map == Map.Felucca ? 3 : 2;
			for (int i = 0; i < guardCount; i++)
			{
				BaseCreature guard;
				switch (Utility.Random(4))
				{
					case 0: guard = new Lich(); break;
					case 1: guard = new OgreLord(); break;
					case 2: guard = new Gargoyle(); break;
					default: guard = new DreadSpider(); break;
				}

				if (map == Map.Felucca && Utility.RandomDouble() < 0.3)
					guard.IsParagon = true;
				Point3D gLoc = loc;
				for (int attempt = 0; attempt < 12; attempt++)
				{
					int gx = loc.X + Utility.RandomMinMax(-2, 2);
					int gy = loc.Y + Utility.RandomMinMax(-2, 2);
					int gz = map.GetAverageZ(gx, gy);
					if (map.CanSpawnMobile(gx, gy, gz))
					{
						gLoc = new Point3D(gx, gy, gz);
						break;
					}
				}
				guard.MoveToWorld(gLoc, map);
			}

			Timer.DelayCall(TimeSpan.FromHours(3.0), () =>
			{
				if (chest != null && !chest.Deleted)
					chest.Delete();
			});
		}
	}

	public class SecretStashRune : RecallRune
	{
		private bool m_Claimed;

		[CommandProperty(AccessLevel.GameMaster)]
		public bool Claimed
		{
			get { return m_Claimed; }
			set
			{
				m_Claimed = value;
				InvalidateProperties();
			}
		}

		[Constructable]
		public SecretStashRune(Point3D target, Map map, string desc, int hue) : base()
		{
			Target = target;
			TargetMap = map;
			Description = desc;
			Marked = true;
			Hue = hue;
			m_Claimed = false;
		}

		public override void GetProperties(ObjectPropertyList list)
		{
			base.GetProperties(list);
			if (m_Claimed)
				list.Add(1060658, "Состояние\tМагия рассеялась (Тайник найден)");
			else
				list.Add(1060658, "Состояние\tАктивна (Тайник ждёт первооткрывателя)");
		}

		public override void OnDoubleClick(Mobile from)
		{
			if (!m_Claimed && from.Map == TargetMap && from.InRange(Target, 8))
			{
				ActivateStash(from);
				return;
			}

			base.OnDoubleClick(from);
		}

		public void TryTriggerAtLocation(Mobile from)
		{
			if (m_Claimed || from == null || from.Map != TargetMap)
				return;
			if (from.InRange(Target, 8))
			{
				ActivateStash(from);
			}
		}

		private void ActivateStash(Mobile from)
		{
			if (m_Claimed || from == null || TargetMap == null || TargetMap == Map.Internal)
				return;

			m_Claimed = true;
			Hue = 0x3B2;
			Description = $"[Опустошена] {Description}";
			InvalidateProperties();
			RandomMarkedRuneSystem.SpawnSecretStashAt(Target, TargetMap);
			from.SendMessage(0x35, "Древняя магия руны рассеялась, явив спрятанный тайник и его стражей!");
			from.PlaySound(0x1F7);
		}

		public SecretStashRune(Serial serial) : base(serial) { }

		public override void Serialize(GenericWriter writer)
		{
			base.Serialize(writer);
			writer.Write(0);
			writer.Write(m_Claimed);
		}

		public override void Deserialize(GenericReader reader)
		{
			base.Deserialize(reader);
			int version = reader.ReadInt();
			m_Claimed = reader.ReadBool();
		}
	}
}
