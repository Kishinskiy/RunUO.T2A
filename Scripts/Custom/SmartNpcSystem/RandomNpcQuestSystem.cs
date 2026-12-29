using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using Server;
using Server.Commands;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.SmartNPCs
{
	public enum RandomQuestType
	{
		Slay,
		SlayBoss,
		Gather,
		Craft,
		FindItem,
		Deliver
	}

	public class RandomQuestTemplate
	{
		public string Id { get; set; }
		public RandomQuestType Type { get; set; }
		public int MinRank { get; set; } // Высший допустимый ранг (например, 1)
		public int MaxRank { get; set; } // Низший допустимый ранг (например, 11)
		public string Title { get; set; }
		public string Description { get; set; }
		public Type TargetType { get; set; }
		public string TargetName { get; set; }
		public int MinAmount { get; set; }
		public int MaxAmount { get; set; }
		public int BaseGold { get; set; }
		public Type RewardItem { get; set; }
	}

	public class ActiveRandomQuest
	{
		public string TemplateId { get; set; }
		public RandomQuestType Type { get; set; }
		public string Title { get; set; }
		public string Description { get; set; }
		public Type TargetType { get; set; }
		public string TargetName { get; set; }
		public int RequiredAmount { get; set; }
		public int CurrentProgress { get; set; }
		public int RewardGold { get; set; }
		public Type RewardItem { get; set; }
		public Serial GiverSerial { get; set; }
		public string DeliveryTargetCity { get; set; }
		public bool IsDelivered { get; set; }

		public bool IsCompleted
		{
			get
			{
				if (Type == RandomQuestType.Deliver)
					return IsDelivered;
				return CurrentProgress >= RequiredAmount;
			}
		}
	}

	public static class RandomNpcQuestSystem
	{
		private static readonly string XmlPath = Path.Combine(Core.BaseDirectory, "Data", "RandomNpcQuests.xml");
		private static readonly string SavePath = Path.Combine(Core.BaseDirectory, "Saves/Custom/RandomNpcQuests.bin");

		public static List<RandomQuestTemplate> Templates { get; private set; } = new List<RandomQuestTemplate>();

		public static Dictionary<Serial, ActiveRandomQuest> ActiveQuests { get; private set; } =
			new Dictionary<Serial, ActiveRandomQuest>();

		// Кэш предложенных квестов: игрок + конкретный NPC -> сгенерированный квест и время его истечения (ротация раз в 30 мин)
		private static Dictionary<string, Tuple<ActiveRandomQuest, DateTime>> _NpcOffers =
			new Dictionary<string, Tuple<ActiveRandomQuest, DateTime>>();

		public static void Configure()
		{
			EventSink.WorldSave += OnSave;
			EventSink.WorldLoad += OnLoad;
		}

		public static void Initialize()
		{
			LoadXml();

			CommandSystem.Register("ReloadRandomQuests", AccessLevel.Administrator, Reload_OnCommand);
			CommandSystem.Register("MyTask", AccessLevel.Player, MyTask_OnCommand);
		}

		private static void Reload_OnCommand(CommandEventArgs e)
		{
			LoadXml();
			e.Mobile.SendMessage(0x35, $"Загружено шаблонов случайных квестов: {Templates.Count}");
		}

		private static void MyTask_OnCommand(CommandEventArgs e)
		{
			PlayerMobile pm = e.Mobile as PlayerMobile;
			if (pm == null)
				return;

			ActiveRandomQuest quest;
			if (ActiveQuests.TryGetValue(pm.Serial, out quest))
			{
				pm.CloseGump(typeof(RandomNpcQuestGump));
				pm.SendGump(new RandomNpcQuestGump(pm, null, quest, false));
			}
			else
			{
				pm.SendMessage(0x3B2, "У вас нет активного поручения от жителей. Скажите 'работа' любому торговцу или горожанину.");
			}
		}

		public static void LoadXml()
		{
			Templates.Clear();
			if (!File.Exists(XmlPath))
			{
				Console.WriteLine($"[SmartNPCs] Файл {XmlPath} не найден.");
				return;
			}

			try
			{
				XmlDocument doc = new XmlDocument();
				doc.Load(XmlPath);

				XmlNodeList nodes = doc.SelectNodes("/RandomNpcQuests/Quest");
				if (nodes != null)
				{
					foreach (XmlNode node in nodes)
					{
						XmlElement el = node as XmlElement;
						if (el == null)
							continue;

						string id = el.GetAttribute("id");
						if (string.IsNullOrEmpty(id))
							id = Guid.NewGuid().ToString();

						string typeStr = el.GetAttribute("type");
						if (string.IsNullOrEmpty(typeStr))
							typeStr = "Slay";

						RandomQuestType qType;
						if (!Enum.TryParse(typeStr, true, out qType))
							qType = RandomQuestType.Slay;

						string targetStr = GetChildText(el, "Target");
						Type targetType = FindTypeSafe(targetStr);

						if (targetType == null && qType != RandomQuestType.Deliver)
						{
							Console.WriteLine($"[SmartNPCs] Ошибка в {id}: тип цели '{targetStr}' не найден.");
							continue;
						}

						string rewardStr = GetChildText(el, "RewardItem");
						Type rewardType = FindTypeSafe(rewardStr);

						string targetName = GetChildText(el, "TargetName");
						if (string.IsNullOrEmpty(targetName))
							targetName = targetStr;

						Templates.Add(new RandomQuestTemplate
						{
							Id = id,
							Type = qType,
							MinRank = ParseInt(el.GetAttribute("minRank"), 1),
							MaxRank = ParseInt(el.GetAttribute("maxRank"), 11),
							Title = GetChildText(el, "Title") ?? "Поручение жителя",
							Description = GetChildText(el, "Description") ?? "Выполните просьбу горожанина.",
							TargetType = targetType,
							TargetName = targetName,
							MinAmount = ParseInt(GetChildText(el, "MinAmount"), 1),
							MaxAmount = ParseInt(GetChildText(el, "MaxAmount"), 1),
							BaseGold = ParseInt(GetChildText(el, "BaseGold"), 1000),
							RewardItem = rewardType
						});
					}
				}

				Console.WriteLine($"[SmartNPCs] Загружено шаблонов случайных квестов: {Templates.Count}");
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[SmartNPCs] Ошибка загрузки RandomNpcQuests.xml: {ex.Message}");
			}
		}

		private static string GetChildText(XmlElement parent, string name)
		{
			XmlNode node = parent.SelectSingleNode(name);
			return node != null ? node.InnerText.Trim() : null;
		}

		private static int ParseInt(string value, int defaultValue)
		{
			int parsed;
			return int.TryParse(value, out parsed) ? parsed : defaultValue;
		}

		private static Type FindTypeSafe(string name)
		{
			if (string.IsNullOrEmpty(name))
				return null;

			Type type = ScriptCompiler.FindTypeByFullName(name);
			if (type == null)
				type = ScriptCompiler.FindTypeByName(name);
			return type;
		}

		// Вызывается из SmartNpcSystem при фразе "работа" / "квест"
		public static void OpenQuestDialog(Mobile npc, PlayerMobile pm)
		{
			// 1. Если у игрока уже есть активный квест
			if (ActiveQuests.TryGetValue(pm.Serial, out ActiveRandomQuest currentQuest))
			{
				// Если это квест на доставку и игрок пришел в нужный город — засчитываем доставку!
				if (currentQuest.Type == RandomQuestType.Deliver && !currentQuest.IsDelivered &&
				    npc.Serial != currentQuest.GiverSerial)
				{
					string npcRegion = npc.Region != null ? npc.Region.Name : "";
					if (!string.IsNullOrEmpty(currentQuest.DeliveryTargetCity) &&
					    npcRegion.IndexOf(currentQuest.DeliveryTargetCity, StringComparison.OrdinalIgnoreCase) >= 0)
					{
						Item parcel = pm.Backpack != null ? pm.Backpack.FindItemByType(typeof(CityCourierParcel)) : null;
						if (parcel != null)
						{
							parcel.Delete();
							currentQuest.IsDelivered = true;
							pm.SendMessage(0x44,
								$"Вы успешно доставили посылку в город {currentQuest.DeliveryTargetCity}! Награда получена.");
							CompleteQuest(pm, currentQuest);
							return;
						}
					}
				}

				// Обновляем прогресс для квестов на сбор предметов (Gather / FindItem)
				if (currentQuest.Type == RandomQuestType.Gather || currentQuest.Type == RandomQuestType.FindItem)
				{
					if (pm.Backpack != null && currentQuest.TargetType != null)
					{
						currentQuest.CurrentProgress = pm.Backpack.GetAmount(currentQuest.TargetType);
					}
				}

				pm.CloseGump(typeof(RandomNpcQuestGump));
				pm.SendGump(new RandomNpcQuestGump(pm, npc, currentQuest, isOffer: false));
				return;
			}

			// 2. Генерируем или берем из кэша предложение от этого NPC (ротация раз в 30 минут)
			string offerKey = $"{pm.Serial.Value}_{npc.Serial.Value}";
			ActiveRandomQuest offered = null;

			if (_NpcOffers.TryGetValue(offerKey, out var cached) && DateTime.UtcNow < cached.Item2)
			{
				offered = cached.Item1;
			}
			else
			{
				offered = GenerateQuestForPlayer(pm, npc);
				if (offered != null)
				{
					_NpcOffers[offerKey] =
						new Tuple<ActiveRandomQuest, DateTime>(offered, DateTime.UtcNow.AddMinutes(30));
				}
			}

			if (offered == null)
			{
				npc.SayTo(pm, "Прости, путник, сейчас у меня нет для тебя подходящих поручений.");
				return;
			}

			pm.CloseGump(typeof(RandomNpcQuestGump));
			pm.SendGump(new RandomNpcQuestGump(pm, npc, offered, isOffer: true));
		}

		private static int GetQuestRank(PlayerMobile pm)
		{
			if (pm == null)
				return 11;

			// В T2A нет GuildRankSystem: ранг растёт вместе с суммой навыков (11 — новичок, 1 — мастер).
			int totalSkill = pm.SkillsTotal / 10;
			int rank = 11 - ((totalSkill - 200) / 50);

			if (rank < 1)
				rank = 1;
			if (rank > 11)
				rank = 11;

			return rank;
		}

		private static ActiveRandomQuest GenerateQuestForPlayer(PlayerMobile pm, Mobile npc)
		{
			int rank = GetQuestRank(pm); // 11 (новичок) .. 1 (высший ранг)
// Фильтруем шаблоны, подходящие под текущий ранг игрока
			var suitable = Templates.Where(t => rank >= t.MinRank && rank <= t.MaxRank).ToList();
			if (suitable.Count == 0)
				return null;
			RandomQuestTemplate tpl = suitable[Utility.Random(suitable.Count)];
// Коэффициент сложности зависит от ранга игрока: 11 ранг = 1.0x, 1 ранг = 3.0x
			double rankScale = 1.0 + ((11 - rank) * 0.20);
			int amount = Utility.RandomMinMax(tpl.MinAmount, tpl.MaxAmount);
			if (tpl.Type != RandomQuestType.SlayBoss && tpl.Type != RandomQuestType.Deliver)
			{
				amount = Math.Max(1, (int)Math.Round(amount * (1.0 + (11 - rank) * 0.1)));
			}

// Награда пропорциональна объему и сложности ранга
			double amountRatio = tpl.MaxAmount > tpl.MinAmount
				? 0.8 + (0.4 * (amount - tpl.MinAmount) / Math.Max(1, tpl.MaxAmount - tpl.MinAmount))
				: 1.0;
			int finalGold = (int)(tpl.BaseGold * rankScale * amountRatio);
			string targetCity = "";
			if (tpl.Type == RandomQuestType.Deliver)
			{
				string[] cities =
				{
					"Britain", "Minoc", "Yew", "Moonglow", "Trinsic", "Skara Brae", "Jhelom", "Vesper"
				};
				string currentReg = npc.Region != null ? npc.Region.Name : "";
				var otherCities = cities.Where(c => currentReg.IndexOf(c, StringComparison.OrdinalIgnoreCase) < 0)
					.ToArray();
				targetCity = otherCities[Utility.Random(otherCities.Length)];
			}

			return new ActiveRandomQuest
			{
				TemplateId = tpl.Id,
				Type = tpl.Type,
				Title = tpl.Title,
				Description = tpl.Type == RandomQuestType.Deliver
					? $"{tpl.Description} Пункт назначения: город {targetCity} (передайте любому жителю)."
					: tpl.Description,
				TargetType = tpl.TargetType,
				TargetName = tpl.Type == RandomQuestType.Deliver ? $"Посылка в {targetCity}" : tpl.TargetName,
				RequiredAmount = amount,
				CurrentProgress = 0,
				RewardGold = finalGold,
				RewardItem = tpl.RewardItem,
				GiverSerial = npc.Serial,
				DeliveryTargetCity = targetCity
			};
		}

		public static void AcceptQuest(PlayerMobile pm, Mobile npc, ActiveRandomQuest quest)
		{
			if (ActiveQuests.ContainsKey(pm.Serial))
			{
				pm.SendMessage(0x22, "Сначала завершите или отмените текущее поручение ([MyTask).");
				return;
			}

			if (quest.Type == RandomQuestType.Deliver)
			{
				var parcel = new CityCourierParcel(quest.DeliveryTargetCity);
				pm.AddToBackpack(parcel);
			}

			ActiveQuests[pm.Serial] = quest;
			if (npc != null)
				_NpcOffers.Remove($"{pm.Serial.Value}_{npc.Serial.Value}");
			pm.PlaySound(0x5B4);
			pm.SendMessage(0x59,
				$"Вы приняли поручение: «{quest.Title}». Используйте команду [MyTask для отслеживания.");
		}

		public static void CompleteQuest(PlayerMobile pm, ActiveRandomQuest quest)
		{
// Для квестов на сбор/крафт/поиск изымаем предметы из рюкзака
			if (quest.Type == RandomQuestType.Gather || quest.Type == RandomQuestType.Craft ||
			    quest.Type == RandomQuestType.FindItem)
			{
				if (pm.Backpack == null || pm.Backpack.GetAmount(quest.TargetType) < quest.RequiredAmount)
				{
					pm.SendMessage(0x22,
						$"У вас в рюкзаке недостаточно предметов ({quest.TargetName}: нужно {quest.RequiredAmount}).");
					return;
				}

				pm.Backpack.ConsumeTotal(quest.TargetType, quest.RequiredAmount);
			}

			ActiveQuests.Remove(pm.Serial);
// Выдача золота
			if (quest.RewardGold > 0)
			{
				if (quest.RewardGold <= 60000)
					pm.AddToBackpack(new Gold(quest.RewardGold));
				else
					Banker.Deposit(pm, quest.RewardGold);
			}

// Выдача редкого предмета (если указан в шаблоне)
			if (quest.RewardItem != null)
			{
				try
				{
					if (Activator.CreateInstance(quest.RewardItem) is Item bonusItem)
						pm.AddToBackpack(bonusItem);
				}
				catch { }
			}

			pm.PlaySound(0x5B5);
			pm.SendMessage(0x44, $"Поручение «{quest.Title}» выполнено! Получено золота: {quest.RewardGold:N0} gp.");
		}

		public static void AbandonQuest(PlayerMobile pm)
		{
			if (ActiveQuests.TryGetValue(pm.Serial, out var quest))
			{
				if (quest.Type == RandomQuestType.Deliver && pm.Backpack != null)
				{
					Item parcel = pm.Backpack.FindItemByType(typeof(CityCourierParcel));
					if (parcel != null)
						parcel.Delete();
				}

				ActiveQuests.Remove(pm.Serial);
				pm.SendMessage(0x22, $"Вы отказались от поручения «{quest.Title}».");
			}
		}

// Отслеживание убийств монстров и боссов (вызывается из BaseCreature.OnDeath)
		public static void HandleCreatureDeath(BaseCreature victim, Mobile killer)
		{
			if (victim == null || killer == null)
				return;

			if (killer is BaseCreature)
				killer = ((BaseCreature)killer).GetMaster();

			PlayerMobile pm = killer as PlayerMobile;
			if (pm == null)
				return;

			ActiveRandomQuest quest;
			if (!ActiveQuests.TryGetValue(pm.Serial, out quest) || quest.IsCompleted)
				return;

			if ((quest.Type == RandomQuestType.Slay || quest.Type == RandomQuestType.SlayBoss) &&
			    quest.TargetType != null)
			{
				if (victim.GetType() == quest.TargetType || victim.GetType().IsSubclassOf(quest.TargetType))
				{
					quest.CurrentProgress++;
					pm.SendMessage(0x59,
						$"[{quest.Title}] Прогресс: {quest.CurrentProgress}/{quest.RequiredAmount}");
					if (quest.IsCompleted)
						pm.SendMessage(0x44,
							$"Цель поручения «{quest.Title}» выполнена! Вернитесь к заказчику за наградой.");
				}
			}
		}

// Отслеживание крафта (вызывается из CraftItem.CompleteCraft)
		public static void HandleCraftSuccess(Mobile crafter, Item item)
		{
			PlayerMobile pm = crafter as PlayerMobile;
			if (pm == null || item == null)
				return;

			ActiveRandomQuest quest;
			if (!ActiveQuests.TryGetValue(pm.Serial, out quest) || quest.Type != RandomQuestType.Craft ||
			    quest.IsCompleted)
				return;

			if (quest.TargetType != null && (item.GetType() == quest.TargetType ||
			                                 item.GetType().IsSubclassOf(quest.TargetType)))
			{
				quest.CurrentProgress += item.Amount;
				pm.SendMessage(0x59,
					$"[{quest.Title}] Скрафчено: {Math.Min(quest.CurrentProgress, quest.RequiredAmount)}/{quest.RequiredAmount}");
				if (quest.IsCompleted)
					pm.SendMessage(0x44,
						$"Заказ на крафт «{quest.Title}» готов! Передайте предметы заказчику.");
			}
		}

		private static void OnSave(WorldSaveEventArgs e)
		{
			BinaryFileWriter writer = null;
			try
			{
				string folder = Path.GetDirectoryName(SavePath);
				if (!Directory.Exists(folder))
					Directory.CreateDirectory(folder);

				writer = new BinaryFileWriter(SavePath, true);
				writer.Write(0);
				writer.Write(ActiveQuests.Count);
				foreach (var kvp in ActiveQuests)
				{
					writer.Write((int)kvp.Key);
					var q = kvp.Value;
					writer.Write(q.TemplateId ?? "");
					writer.Write((int)q.Type);
					writer.Write(q.Title ?? "");
					writer.Write(q.Description ?? "");
					writer.Write(q.TargetType != null ? q.TargetType.FullName : "");
					writer.Write(q.TargetName ?? "");
					writer.Write(q.RequiredAmount);
					writer.Write(q.CurrentProgress);
					writer.Write(q.RewardGold);
					writer.Write(q.RewardItem != null ? q.RewardItem.FullName : "");
					writer.Write((int)q.GiverSerial);
					writer.Write(q.DeliveryTargetCity ?? "");
					writer.Write(q.IsDelivered);
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine("[SmartNPCs] Save error: " + ex);
			}
			finally
			{
				if (writer != null)
					writer.Close();
			}
		}

		private static void OnLoad()
		{
			if (!File.Exists(SavePath) || new FileInfo(SavePath).Length == 0)
				return;

			try
			{
				using (FileStream stream = new FileStream(SavePath, FileMode.Open, FileAccess.Read, FileShare.Read))
				using (BinaryReader binReader = new BinaryReader(stream))
				{
					GenericReader reader = new BinaryFileReader(binReader);
					int version = reader.ReadInt();
					int count = reader.ReadInt();
					ActiveQuests.Clear();
					for (int i = 0; i < count; i++)
					{
						Serial playerSerial = (Serial)reader.ReadInt();
						string tplId = reader.ReadString();
						RandomQuestType qType = (RandomQuestType)reader.ReadInt();
						string title = reader.ReadString();
						string desc = reader.ReadString();
						string targetTypeName = reader.ReadString();
						string targetName = reader.ReadString();
						int reqAmt = reader.ReadInt();
						int curProg = reader.ReadInt();
						int gold = reader.ReadInt();
						string rewardTypeName = reader.ReadString();
						Serial giver = (Serial)reader.ReadInt();
						string city = reader.ReadString();
						bool delivered = reader.ReadBool();
						ActiveQuests[playerSerial] = new ActiveRandomQuest
						{
							TemplateId = tplId,
							Type = qType,
							Title = title,
							Description = desc,
							TargetType = FindTypeSafe(targetTypeName),
							TargetName = targetName,
							RequiredAmount = reqAmt,
							CurrentProgress = curProg,
							RewardGold = gold,
							RewardItem = FindTypeSafe(rewardTypeName),
							GiverSerial = giver,
							DeliveryTargetCity = city,
							IsDelivered = delivered
						};
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine("[SmartNPCs] Load error: " + ex);
			}
		}
	}

// Предмет посылки для квестов доставки
	public class CityCourierParcel : Item
	{
		private string m_DestinationCity;

		[Constructable]
		public CityCourierParcel(string city) : base(0xE3C)
		{
			m_DestinationCity = city;
			Name = $"Запечатанная посылка (в город {city})";
			Hue = 0x59B;
			Weight = 2.0;
			LootType = LootType.Blessed;
		}

		public CityCourierParcel(Serial serial) : base(serial) { }

		public override void Serialize(GenericWriter writer)
		{
			base.Serialize(writer);
			writer.Write(0);
			writer.Write(m_DestinationCity);
		}

		public override void Deserialize(GenericReader reader)
		{
			base.Deserialize(reader);
			int version = reader.ReadInt();
			m_DestinationCity = reader.ReadString();
		}
	}

// Окно диалога (Gump) для случайного квеста
	public class RandomNpcQuestGump : Gump
	{
		private readonly PlayerMobile m_Player;
		private readonly Mobile m_Npc;
		private readonly ActiveRandomQuest m_Quest;
		private readonly bool m_IsOffer;

		public RandomNpcQuestGump(PlayerMobile player, Mobile npc, ActiveRandomQuest quest, bool isOffer) : base(120,
			120)
		{
			m_Player = player;
			m_Npc = npc;
			m_Quest = quest;
			m_IsOffer = isOffer;
			AddPage(0);
			AddBackground(0, 0, 440, 310, 9270);
			AddAlphaRegion(12, 12, 416, 286);
			AddHtml(20, 20, 400, 25, $"{quest.Title}", false, false);
			AddHtml(25, 55, 390, 85, $"{quest.Description}", true, true);
			AddLabel(25, 150, 0x480, $"Цель: {quest.TargetName}");
			AddLabel(25, 175, 0x59, $"Прогресс: {quest.CurrentProgress} / {quest.RequiredAmount}");
			AddLabel(25, 200, 0x35,
				$"Награда: {quest.RewardGold:N0} золота" +
				(quest.RewardItem != null ? $" + {quest.RewardItem.Name}" : ""));
			if (isOffer)
			{
				AddButton(40, 250, 4005, 4007, 1, GumpButtonType.Reply, 0);
				AddLabel(75, 252, 0x44, "Взяться за работу");
				AddButton(250, 250, 4017, 4019, 0, GumpButtonType.Reply, 0);
				AddLabel(285, 252, 0x22, "Отказаться");
			}
			else
			{
				if (quest.IsCompleted && npc != null)
				{
					AddButton(40, 250, 4005, 4007, 2, GumpButtonType.Reply, 0);
					AddLabel(75, 252, 0x44, "Сдать и получить награду");
				}

				AddButton(250, 250, 4017, 4019, 3, GumpButtonType.Reply, 0);
				AddLabel(285, 252, 0x22, "Отменить задание");
			}
		}

		public override void OnResponse(NetState sender, RelayInfo info)
		{
			if (info.ButtonID == 1 && m_IsOffer)
			{
				RandomNpcQuestSystem.AcceptQuest(m_Player, m_Npc, m_Quest);
			}
			else if (info.ButtonID == 2 && !m_IsOffer && m_Quest.IsCompleted)
			{
				RandomNpcQuestSystem.CompleteQuest(m_Player, m_Quest);
			}
			else if (info.ButtonID == 3 && !m_IsOffer)
			{
				RandomNpcQuestSystem.AbandonQuest(m_Player);
			}
		}
	}
}
