using System;
using System.Collections.Generic;
using System.Linq;
using Server;
using Server.Custom.KarmaVirtueSystem;
using Server.Mobiles;
using Server.Items;
using Server.Regions;
using Server.Network;

namespace Server.Custom.SmartNPCs
{
	public static class SmartNpcSystem
	{
		private static readonly Dictionary<Mobile, DateTime> m_Cooldowns = new Dictionary<Mobile, DateTime>();

		private static readonly string[] DynamicGreetings_Normal = new string[]
		{
			"Приветствую тебя, благородный путник!", "Хороший день для приключений, не так ли?",
			"Добро пожаловать! Если ищешь кров или товары — ты в правильном месте."
		};

		private static readonly string[] DynamicGreetings_Rain = new string[]
		{
			"Ну и погодка... Промок до нитки! Хоть бы плащ от этой сырости спасал.",
			"Этот ледяной дождь погубит весь урожай! Заходи скорее под крышу.",
			"Путник, под таким ливнем только простуду ловить! Рад видеть тебя в сухом месте."
		};

		private static readonly string[] DynamicGreetings_SummerHeat = new string[]
		{
			"Какая невыносимая жара! Мозги буквально плавятся на этом солнце.",
			"В такую сушь только и думаешь, как бы сделать глоток ледяной воды...",
			"Жара душит... Даже у фонтана дышать нечем. Сними тяжелый плащ, путник!"
		};

		private static readonly string[] DynamicGreetings_Night = new string[]
		{
			"Тссс... Не шуми, путник. Ночью за стенами города бродят жуткие твари.",
			"Уже поздно, порядочные горожане давно спят. Стража настороже.",
			"Ночной воздух так холоден... Тебе лучше переждать темноту в таверне."
		};

		private static readonly string[] DynamicGreetings_BloodMoon = new string[]
		{
			"Спаси нас Лорд Бритиш... Всходит Кровавая Луна! Мы все обречены!",
			"Нечисть уже прорывается к центру города! Оружие к бою, если хочешь выжить!",
			"Проклятие... Луна окрасилась кровью! Древнее зло восстало в эту ночь!"
		};

		private static readonly string[] DynamicGoodbyes = new string[]
		{
			"Всего доброго! Береги себя на дорогах.", "Хорошего дня и удачной охоты!",
			"Рад был помочь, путник! Заходи еще.", "Да хранят тебя боги! Доброго пути."
		};

		private static readonly Dictionary<string, Tuple<string, string>> VirtueMap =
			new Dictionary<string, Tuple<string, string>>(StringComparer.OrdinalIgnoreCase)
			{
				{ "Britain", new Tuple<string, string>("Compassion (Сострадание)", "MU") },
				{ "Yew", new Tuple<string, string>("Justice (Справедливость)", "BEH") },
				{ "Minoc", new Tuple<string, string>("Sacrifice (Жертвенность)", "CAH") },
				{ "Moonglow", new Tuple<string, string>("Honesty (Честность)", "AHM") },
				{ "Trinsic", new Tuple<string, string>("Honor (Честь)", "SUMM") },
				{ "Skara Brae", new Tuple<string, string>("Spirituality (Духовность)", "OM") },
				{ "Jhelom", new Tuple<string, string>("Valor (Доблесть)", "RA") },
				{ "Magincia", new Tuple<string, string>("Humility (Смирение)", "LUM") }
			};

		private static readonly Dictionary<string, Point3D> m_StaticCities =
			new Dictionary<string, Point3D>(StringComparer.OrdinalIgnoreCase)
			{
				{ "Britain", new Point3D(1495, 1629, 10) },
				{ "Minoc", new Point3D(2466, 544, 0) },
				{ "Yew", new Point3D(546, 992, 0) },
				{ "Moonglow", new Point3D(4442, 1172, 0) },
				{ "Magincia", new Point3D(3714, 2220, 20) },
				{ "Trinsic", new Point3D(1867, 2780, 0) },
				{ "Skara Brae", new Point3D(632, 2233, 0) },
				{ "Jhelom", new Point3D(1383, 3815, 0) },
				{ "Vesper", new Point3D(2899, 676, 0) },
				{ "Cove", new Point3D(2275, 1210, 0) },
				{ "Wind", new Point3D(5223, 190, 5) },
				{ "Serpent's Hold", new Point3D(3010, 3371, 15) },
				{ "Nujel'm", new Point3D(3732, 1279, 0) },
				{ "Buccaneer's Den", new Point3D(2706, 2163, 0) },
				{ "Delucia", new Point3D(5228, 3978, 37) },
				{ "Papua", new Point3D(5769, 3176, 0) },
				{ "Ocllo", new Point3D(3649, 2682, 0) }
			};

		private static readonly Dictionary<string, string> m_CityTravelHints =
			new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
			{
				{ "Nujel'm", "Нужельм — город-остров, окружённый водой, поэтому общественные лунные врата туда не ведут. Найми корабль в порту, используй руну с реколлом или попроси мага открыть гейт. Одда ждёт у доков в точке 3795, 1279." }
			};

		private static readonly Dictionary<string, string> m_CityAliases =
			new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
			{
				{ "нужельм", "Nujel'm" },
				{ "нуджельм", "Nujel'm" },
				{ "нуджелм", "Nujel'm" },
				{ "nujelm", "Nujel'm" },
				{ "nujel'm", "Nujel'm" }
			};

		public static void Initialize()
		{
			EventSink.Movement += OnPlayerMovement;
			EventSink.Speech += OnPlayerSpeech;
		}

		private static void OnPlayerMovement(MovementEventArgs e)
		{
			Mobile player = e.Mobile;
			if (player == null || !player.Player || !player.Alive)
				return;

			if (player.Map == null || player.Map == Map.Internal)
				return;

			IPooledEnumerable eable = player.Map.GetMobilesInRange(player.Location, 3);
			foreach (Mobile m in eable)
			{
				if (m is BaseVendor && m.Alive && m.Combatant == null)
				{
					if (m_Cooldowns.TryGetValue(m, out DateTime lastSpoken) &&
					    DateTime.UtcNow - lastSpoken < TimeSpan.FromSeconds(30.0))
						continue;

					if (Utility.RandomDouble() < 0.15)
					{
						m_Cooldowns[m] = DateTime.UtcNow;
						m.Direction = m.GetDirectionTo(player);

						string speech = GetContextualSpeech(m);
						m.PublicOverheadMessage(MessageType.Regular, 0x3B2, false, speech);
						break;
					}
				}
			}

			eable.Free();
		}

		private static void OnPlayerSpeech(SpeechEventArgs e)
		{
			Mobile player = e.Mobile;
			if (player == null || !player.Player || !player.Alive || string.IsNullOrEmpty(e.Speech))
				return;

			if (player.Map == null || player.Map == Map.Internal)
				return;

			List<Mobile> nearbyNpcs = new List<Mobile>();
			IPooledEnumerable eable = player.Map.GetMobilesInRange(player.Location, 3);
			foreach (Mobile m in eable)
			{
				if (m != player && !m.Player && m.Alive &&
				    (m is BaseVendor || m is BaseEscortable || (m is BaseCreature bc &&
					    !bc.Body.IsMonster && bc.Body.IsHuman && !bc.Controlled)))
				{
					nearbyNpcs.Add(m);
				}
			}

			eable.Free();

			if (nearbyNpcs.Count == 0)
				return;

			Mobile namedNpc = nearbyNpcs.FirstOrDefault(n =>
				!string.IsNullOrEmpty(n.Name) &&
				e.Speech.IndexOf(n.Name, StringComparison.OrdinalIgnoreCase) >= 0);

			if (namedNpc != null && HandleNpcSpeech(namedNpc, player, e.Speech))
			{
				e.Handled = true;
				return;
			}

			foreach (Mobile npc in nearbyNpcs)
			{
				if (HandleNpcSpeech(npc, player, e.Speech))
				{
					e.Handled = true;
					break;
				}
			}
		}

		public static bool HandleNpcSpeech(Mobile npc, Mobile player, string speechText)
		{
			if (npc == null || player == null || string.IsNullOrEmpty(speechText))
				return false;

			if (!player.InRange(npc.Location, 3))
				return false;

			string text = speechText.ToLower().Trim();
			string reply = "";

			int uoHours, uoMinutes;
			Clock.GetTime(npc.Map, npc.X, out uoHours, out uoMinutes);
			MoonPhase currentMoonPhase = Clock.GetMoonPhase(npc.Map, npc.X);
			bool isNight = (uoHours >= 20 || uoHours < 4);

			string currentTownName = "";
			Region r = npc.Region;
			if (r != null && !string.IsNullOrEmpty(r.Name) &&
			    !r.Name.Equals(npc.Map.Name, StringComparison.OrdinalIgnoreCase) &&
			    !r.Name.Equals("Default", StringComparison.OrdinalIgnoreCase))
			{
				currentTownName = r.Name;
			}

			if (text.Contains("спасибо") || text.Contains("благодарю") || text.Contains("thanks") ||
			    text.Contains("ty"))
			{
				reply = DynamicGoodbyes[Utility.Random(DynamicGoodbyes.Length)];
			}
			// 1. ТОРГОВЛЯ
			else if (text.Contains("фрахт") || text.Contains("груз") || text.Contains("море") || text.Contains("cargo"))
			{
				reply = "Морскими перевозками и фрахтом ведают капитаны кораблей в портах.";
			}
			else if (text.Contains("торговать") || text.Contains("торговля") || text.Contains("trade"))
			{
				if (npc is BaseVendor)
					reply = "Ты хочешь что-то 'купить' или 'продать'? Просто скажи мне об этом.";
				else
					reply = "Я не торговец. Поищи лавку на городской площади.";
			}
			else if (text.Equals("купить") || text.Contains("хочу купить") || text.Contains("buy"))
			{
				if (npc is BaseVendor vendor)
				{
					vendor.Direction = vendor.GetDirectionTo(player);
					vendor.VendorBuy(player);
					return true;
				}
			}
			else if (text.Equals("продать") || text.Contains("хочу продать") || text.Contains("sell"))
			{
				if (npc is BaseVendor vendor)
				{
					vendor.Direction = vendor.GetDirectionTo(player);
					vendor.VendorSell(player);
					return true;
				}
			}
// КОМАНДА «НАНЯТЬ»
			else if (text.Contains("нанять") || text.Contains("hire") || text.Contains("наемник") || text.Contains("наёмник"))
			{
				if (npc is MercenaryCaptain mercVendor)
				{
					npc.Direction = npc.GetDirectionTo(player);
					mercVendor.VendorBuy(player);
					return true;
				}
				else
				{
					reply = "Я честный горожанин, путник, а не наёмный убийца. Ступай в таверну к Капитану Наёмников, он продаст тебе военные контракты.";
				}
			}
// КОМАНДА «РАБОТА» / «КВЕСТ»
			else if (text.Contains("работа") || text.Contains("квест") || text.Contains("quest") ||
			         text.Contains("задание"))
			{
				if (npc is BaseEscortable escortNpc)
				{
					npc.Direction = npc.GetDirectionTo(player);
					escortNpc.AcceptEscorter(player);
					return true;
				}
				else if (player is PlayerMobile pm)
				{
					npc.Direction = npc.GetDirectionTo(player);
					RandomNpcQuestSystem.OpenQuestDialog(npc, pm);
					return true;
				}
			}
// КОМАНДА «ПРОФЕССИЯ»
			else if (text.Contains("профессия") || text.Contains("кто ты") || text.Contains("проф"))
			{
				if (npc is BaseVendor vendorNpc)
				{
					reply =
						$"Я — местный {vendorNpc.Name}. Занимаюсь торговлей и обучаю путников мастерству. Напиши мне слово 'тренировать', чтобы увидеть мои уроки!";
				}
				else
				{
					reply = $"Моё имя {npc.Name}. Я простой житель этого прекрасного региона.";
				}
			}
// КОМАНДА «ТРЕНИРОВАТЬ»
			else if (text.StartsWith("тренировать") || text.StartsWith("train"))
			{
				if (npc is BaseVendor trainer)
				{
					npc.Direction = npc.GetDirectionTo(player);
					if (text.Equals("тренировать") || text.Equals("train"))
					{
						List<String> teachableSkills = new List<String>();
						foreach (SkillName skName in Enum.GetValues(typeof(SkillName)))
						{
							if (trainer.Skills[skName] != null && trainer.Skills[skName].Base > 0)
								teachableSkills.Add(skName.ToString());
						}

						if (teachableSkills.Count > 0)
							reply = "Я могу обучить тебя следующим навыкам за золото: " +
							        string.Join(", ", teachableSkills.ToArray()) + ". Напиши, например: 'тренировать " +
							        teachableSkills[0] + "'";
						else
							reply = "Увы, мне нечему тебя научить, путник.";
					}
					else
					{
						string skillToTrain = text.Replace("тренировать", "").Replace("train", "").Trim().ToLower();
						bool foundSkill = false;
						foreach (SkillName skName in Enum.GetValues(typeof(SkillName)))
						{
							if (skName.ToString().ToLower().Contains(skillToTrain) && trainer.Skills[skName] != null &&
							    trainer.Skills[skName].Base > 0)
							{
								foundSkill = true;
								trainer.Teach(skName, player, 0, false);
								break;
							}
						}

						if (!foundSkill)
							reply =
								"Я не обучаю такому навыку. Напиши просто 'тренировать', чтобы увидеть список моих умений.";
						return true;
					}
				}
			}
// ДИНАМИЧЕСКИЕ СЛУХИ
			else if (text.Contains("слухи") || text.Contains("новости") || text.Contains("аватар") ||
			         text.Contains("зло") || text.Contains("мондейн") || text.Contains("полубог") ||
			         text.Contains("сплетни"))
			{
				string[] staticRumors = new string[]
				{
					"О, нынче на дорогах затишье. Но поговаривают, что алтари добродетелей в Felucca дают благословение тем, чья карма крепка!",
					"Старейшины шепчут, что Алтари Honor и Justice сокрыты в дальних уголках Felucca. Без верных наёмников туда соваться — верная смерть.",
					"Охотники поговаривают, что в глубинах лесов Yew спрятан древний сундук с сокровищами пиратов... Но точные координаты знают лишь звёзды.",
					"В тавернах говорят, что жители городов помнят древние мантры Добродетелей и могут подсказать их достойному путнику.",
					"Контрабандисты шепчутся, что Алтарь Хаоса в Felucca способен перевернуть путь полностью заряженного Кулона Анкха!"
				};
				reply = staticRumors[Utility.Random(staticRumors.Length)];
			}
// МАНТРЫ ДОБРОДЕТЕЛЕЙ ОТ ЖИВЫХ NPC
			else if (text.Contains("мантра") || text.Contains("mantra"))
			{
				Tuple<string, string> virtueInfo = null;

				if (!string.IsNullOrEmpty(currentTownName))
				{
					foreach (var pair in VirtueMap)
					{
						if (currentTownName.IndexOf(pair.Key, StringComparison.OrdinalIgnoreCase) >= 0)
						{
							virtueInfo = pair.Value;
							break;
						}
					}
				}

				if (virtueInfo == null)
				{
					reply = "Дивные слова ты шепчешь, путник... Мантры Добродетелей ведомы лишь жителям Великих Городов. Ступай в Британию, Минок или Тринсик.";
				}
				else if (Math.Abs(player.Karma) < KarmaVirtueManager.MinAbsKarmaForShrine)
				{
					reply = $"Я открою тебе мантру {virtueInfo.Item1}, когда твоя карма достигнет {KarmaVirtueManager.MinAbsKarmaForShrine} по модулю. Сейчас твоя карма — {player.Karma}.";
				}
				else
				{
					reply = $"Слушай внимательно, путник! Твоя карма крепка ({player.Karma}). Древнее слово силы для Алтаря {virtueInfo.Item1} — {virtueInfo.Item2}. Произнеси его у святыни!";
				}
			}

// 2. ДИНАМИЧЕСКИЙ ПОИСК КОНКРЕТНОГО ГОРОДА
			if (string.IsNullOrEmpty(reply))
			{
				string cityName = null;

				foreach (var pair in m_StaticCities)
				{
					if (text.Contains(pair.Key.ToLower()))
					{
						cityName = pair.Key;
						break;
					}
				}

				if (cityName == null)
				{
					foreach (var alias in m_CityAliases)
					{
						if (text.Contains(alias.Key))
						{
							cityName = alias.Value;
							break;
						}
					}
				}

				if (cityName != null)
				{
					Point3D targetLoc = m_StaticCities[cityName];

					if (!string.IsNullOrEmpty(currentTownName) &&
					    currentTownName.IndexOf(cityName, StringComparison.OrdinalIgnoreCase) >= 0)
					{
						reply = $"Ты уже в городе {cityName}. Координаты центра: {targetLoc.X}, {targetLoc.Y}.";
					}
					else
					{
						Direction dir = npc.GetDirectionTo(targetLoc);
						reply =
							$"Путь к городу {cityName} лежит на {GetDirectionName(dir)} отсюда. Координаты центра: {targetLoc.X}, {targetLoc.Y}.";
					}

					string travelHint;
					if (m_CityTravelHints.TryGetValue(cityName, out travelHint))
						reply = string.Concat(reply, " ", travelHint);
				}
			}

// 3. ПОИСК МИНИСТРА
			if (string.IsNullOrEmpty(reply) && (text.Equals("министр") || text.Contains("министр торговли") ||
			                                    text.Contains("minister")))
			{
				reply = "В этих землях нет Торговых Министров — торговлей занимаются купцы и владельцы лавок.";
			}

// 4. ПОИСК ГУБЕРНАТОРА
			if (string.IsNullOrEmpty(reply) &&
			    (text.Contains("губернатор") || text.Contains("мэр") || text.Contains("governor")))
			{
				reply = "В этих землях нет губернаторов и мэров — городами правят по старым законам.";
			}

// 5. РЕАКЦИЯ НА ПОГОДУ
			if (string.IsNullOrEmpty(reply) && (text.Contains("погода") || text.Contains("дождь") ||
			                                    text.Contains("weather") || text.Contains("rain")))
			{
				if (IsRainingOverNpc(npc))
					reply =
						"Льет как из ведра! Пронизывающий холод. Промокнешь до нитки, если не найти крышу или костер.";
				else if (npc.Map.Season == 1)
					reply =
						"Погода нынче жаркая, настоящее лето! Главное — не перегреваться в тяжелых доспехах под палящим солнцем.";
				else
					reply = "Погода нынче благосклонна к путешественникам, небосвод чист.";
			}

// 6. РЕАКЦИЯ НА НОЧЬ
			if (string.IsNullOrEmpty(reply) && (text.Contains("ночь") || text.Contains("осада") ||
			                                    text.Contains("штурм") || text.Contains("ночные монстры")))
			{
				if (isNight)
					reply =
						"На дворе ночь! За стенами городов бродят злые твари — держи оружие наготове.";
				else
					reply = string.Format(
						"Сейчас на часах {0}:{1:D2}. Всё спокойно, но с наступлением темноты монстры становятся смелее.",
						uoHours, uoMinutes);
			}

// 7. РЕАКЦИЯ НА ЛУНУ
			if (string.IsNullOrEmpty(reply) &&
			    (text.Contains("луна") || text.Contains("полнолуние") || text.Contains("moon")))
			{
				if (currentMoonPhase == MoonPhase.FullMoon)
					reply =
						"Посмотри на небо... Луна в фазе Полнолуния. В такую ночь нечисть особенно зла, а по фазам лун открываются древние moongates!";
				else
					reply = string.Format(
						"Небосвод чист. Фаза луны сейчас — {0}. По фазам лун открываются древние moongates, а до Полнолуния ещё есть время.",
						currentMoonPhase);
			}

// 8. ТЕКУЩЕЕ МЕСТОПОЛОЖЕНИЕ
			if (string.IsNullOrEmpty(reply) && (text.Contains("где я") || text.Contains("какой город") ||
			                                    text.Contains("город") || text.Contains("где мы")))
			{
				string locationCoords = $"[Координаты: {player.X}, {player.Y}]";
				if (!string.IsNullOrEmpty(currentTownName))
					reply = $"Мы находимся в поселении {currentTownName}. {locationCoords}";
				else
					reply = $"Мы сейчас на диких землях мира {npc.Map.Name}. {locationCoords}";
			}

// 9. АБСТРАКТНЫЙ ЗАПРОС ДОРОГИ
			if (string.IsNullOrEmpty(reply) &&
			    (text.Contains("дорога") || text.Contains("куда идти") || text.Contains("где")))
			{
				if (!string.IsNullOrEmpty(currentTownName))
					reply =
						$"Ты уже находишься в черте города {currentTownName}. Банк и лавки торговцев прямо в центре поселения.";
				else
				{
					Point3D britainLoc = m_StaticCities["Britain"];
					Direction dir = npc.GetDirectionTo(britainLoc);
					reply =
						$"Ты заплутал в диких землях. Столица Britain находится на {GetDirectionName(dir)} отсюда. Координаты ворот: {britainLoc.X}, {britainLoc.Y}.";
				}
			}

// 10. БАЗОВОЕ ПРИВЕТСТВИЕ
			if (string.IsNullOrEmpty(reply) && (text.Contains("привет") || text.Contains("здравствуй") ||
			                                    text.Contains("хай") || text.Contains("hello") || text.Contains("hi")))
			{
				reply = string.Format("Здравствуй, {0}. Чем я могу помочь?", player.Name);
			}

			if (!string.IsNullOrEmpty(reply))
			{
				npc.Direction = npc.GetDirectionTo(player);
				npc.PublicOverheadMessage(MessageType.Regular, 0x3B2, false, reply);
				player.SendMessage(0x5D, $"{npc.Name}: {reply}");
				return true;
			}

			return false;
		}

		private static string GetContextualSpeech(Mobile npc)
		{
			Map map = npc.Map;
			if (map == null || map == Map.Internal)
				return DynamicGreetings_Normal[Utility.Random(DynamicGreetings_Normal.Length)];
			int uoHours, uoMinutes;
			Clock.GetTime(map, npc.X, out uoHours, out uoMinutes);
			MoonPhase currentMoonPhase = Clock.GetMoonPhase(map, npc.X);
			bool isNight = (uoHours >= 20 || uoHours < 4);
			bool isNpcInDoors = IsNpcInDoors(npc);
			if (isNight && currentMoonPhase == MoonPhase.FullMoon)
				return DynamicGreetings_BloodMoon[Utility.Random(DynamicGreetings_BloodMoon.Length)];
			if (isNight)
				return DynamicGreetings_Night[Utility.Random(DynamicGreetings_Night.Length)];
			if (!isNpcInDoors && IsRainingOverNpc(npc))
				return DynamicGreetings_Rain[Utility.Random(DynamicGreetings_Rain.Length)];
			if (!isNpcInDoors && map.Season == 1)
				return DynamicGreetings_SummerHeat[Utility.Random(DynamicGreetings_SummerHeat.Length)];
			return DynamicGreetings_Normal[Utility.Random(DynamicGreetings_Normal.Length)];
		}

		private static bool IsRainingOverNpc(Mobile npc)
		{
			var weatherList = Server.Misc.Weather.GetWeatherList(npc.Map);
			if (weatherList != null)
			{
				for (int j = 0; j < weatherList.Count; ++j)
				{
					Server.Misc.Weather w = weatherList[j];
					bool isActive = false;
					var activeField = typeof(Server.Misc.Weather).GetField("m_Active",
						System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
					if (activeField != null)
						isActive = (bool)activeField.GetValue(w);
					if (isActive && w.Temperature > 0 && w.IntersectsWith(new Rectangle2D(npc.X, npc.Y, 1, 1)))
						return true;
				}
			}

			return false;
		}

		private static bool IsNpcInDoors(Mobile npc)
		{
			Region reg = npc.Region;
			if (reg == null)
				return false;
			if (reg.IsPartOf(typeof(HouseRegion)) || reg.Name == "Inns" || reg.Name == "Taverns")
				return true;
			return false;
		}

		private static string GetDirectionName(Direction dir)
		{
			int value = (int)(dir & Direction.Mask);
			switch (value)
			{
				case 0: return "Север";
				case 1: return "Северо-Восток";
				case 2: return "Восток";
				case 3: return "Юго-Восток";
				case 4: return "Юг";
				case 5: return "Юго-Запад";
				case 6: return "Запад";
				case 7: return "Северо-Запад";
				default: return "прямо";
			}
		}
	}
}
