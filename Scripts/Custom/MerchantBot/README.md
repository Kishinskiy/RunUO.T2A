# Система торговцев (MerchantBot)

Перенесена из ServUO (`Scripts/Custom/MerchantBot`) и адаптирована под T2A/Felucca.

## Установка спавнов

В T2A используется Nerun's Distro. Карта `Data/Monsters/felucca/MerchantBots.map` (SpawnID `230`) создаёт 28 `PremiumSpawner` с торговцами в городах Felucca:

- Britain (T1: Blacksmith, Tailor, Mage, Healer; T3: Warrior, Blacksmith, Fisherman);
- Minoc (T1–T2: Blacksmith T2, Miner T1, Tinker T1; T3: Carpenter, Miner, Tinker);
- Vesper (Tailor T2, Bard T1, Fisherman T1);
- Yew (Carpenter T1, Ranger T1/T2);
- Trinsic (Warrior T1/T2, Healer T2);
- Buccaneer's Den (Thief T1/T2/T3);
- Skara Brae (T3: Ranger, Bard, Healer — адаптация Ilshenar-точек Mistas под Felucca).

Способы установки:

- в меню `[SpawnFelucca` отметить «Merchant Bots» (или в `[PremiumSpawner` выбрать спавн Felucca);
- выполнить `[SpawnGen felucca/MerchantBots.map`;
- выгрузить спавны можно в `[UnloadFelucca` (ID `230`) или командой `[SpawnGen unload 230`.

В меню `[Createworld` торговцы не добавляются.

## Профессии и уровни

Доступны 12 профессий, у каждой по 4 уровня (T1–T4):

| Профессия | Гильдия для T3/T4 | Ассортимент |
| --- | --- | --- |
| `Tailor` | `TailorsGuild` | одежда, кожаная и усиленная кожаная броня |
| `Carpenter` | `TinkersGuild` | контейнеры, мебель, посохи, луки и арбалеты |
| `Mage` | `MagesGuild` | посохи, шляпы, робы, книги заклинаний |
| `Warrior` | `WarriorsGuild` | щиты, древковое оружие, топоры, мечи |
| `Ranger` | `RangersGuild` | луки, арбалеты, стрелы и болты |
| `Thief` | `ThievesGuild` | кинжалы, криссы, плащи, банданы, перчатки |
| `Tinker` | `TinkersGuild` | инструменты и украшения |
| `Healer` | `HealersGuild` | зелья и бинты |
| `Bard` | `BardsGuild` | музыкальные инструменты |
| `Miner` | `MinersGuild` | слитки, руда, кирки |
| `Fisherman` | `FishermensGuild` | рыба, сети, бутылки с посланием, удочки |
| `Blacksmith` | `BlacksmithsGuild` | оружие, броня, щиты, слитки, руда, кирки |

Стартовый капитал торговца — `500 000 * Tier` золотых. Цены на товары умножаются на `1/3/8/20` для T1/T2/T3/T4.

## Доступ игроков

- T1 и T2 доступны всем.
- T3 и T4 требуют членства в NPC-гильдии профессии и достаточного ранга: T3 — минимум 5-й ранг, T4 — 2-й.
- В T2A нет `GuildRankSystem`/`QuestGuildRank`, поэтому ранг рассчитывается по сумме навыков персонажа: `11` — новичок (до 250 суммарных навыков), `1` — мастер (от 700). Администраторы имеют доступ всегда.
- Проверка доступа выполняется при двойном клике, перетаскивании предметов, покупке через контекстное меню/gump и голосовых командах `vendor buy`/`vendor browse`.

## Торговый цикл

- Ассортимент обновляется каждые 4 часа (первый запуск через 5 секунд после спавна/загрузки).
- До 30% позиций распродаётся и удаляется.
- С шансом 45% торговец пытается выкупить подходящий товар у случайного `PlayerVendor` на той же карте, если цена не выше 2.5× оценки стоимости и у торговца хватает золота.
- Если позиций меньше 15, добавляется 1–3 новых предмета по профессии.
- Игрок может продать подходящий профессии предмет, перетащив его в рюкзак торговца: выплачивается оценка стоимости, а предмет появляется в лавке с наценкой ×3.
- Для T2+ генерируемые оружие и броня получают исключительное качество и усиленные свойства (`DamageLevel`/`AccuracyLevel`/`DurabilityLevel`/`Slayer` для оружия, `ProtectionLevel`/`Durability` для брони); одежда получает исключительное качество.

## Адаптация под T2A

- Вместо отсутствующих `ItemQuality` используются `WeaponQuality`/`ArmorQuality`/`ClothingQuality`.
- `BaseRunicTool.ApplyAttributesTo` вызывается с доступными в T2A перегрузками; отсутствующие AOS-свойства и предметы (`BaseQuiver`, `SmokeBomb`, `HoodedShroudOfShadows`) не используются.
- `WoodenBookcase` заменён на существующий `FullBookcase`.
- В базовый `PlayerVendor` добавлен виртуальный хук `CanBuyFrom(Mobile)` (по умолчанию `true`), чтобы торговцы могли запрещать покупку через контекстное меню/gump для игроков без доступа.
