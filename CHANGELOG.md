# Changelog

Все заметные изменения проекта фиксируются в этом файле.

## [2026-12-30] — Кислотный алтарь чемпиона в большом подземелье

### Добавлено

- В большом подземелье на каменном подиуме установлен алтарь чемпиона `Acid Cavern` (`6284, 434, -5`): при старте сервера он автоматически создаётся и регистрируется в существующем `ChampionSpawnController`, поэтому появляется и в уже сохранённых мирах без пересоздания алтарей.
- Новый тип алтаря `Acid` с волнами `Slime`/`SwampTentacle`, `SwampTentacle`/`Quagmire`, `Quagmire`/`AcidElemental` и `AcidElemental`/`PoisonElemental`.
- Новый босс `AcidChampion` — `Vitriol the Corrosive`: разливает кислотные лужи при получении урона, в ближнем бою и при смерти, наносит смертельный яд и оставляет `ChampionSkull` типа `Venom`.
- Для алтаря `Acid` добавлена мантра `in vas por`; `GenChampions` теперь создаёт кислотный алтарь вместе с остальными.

## [2026-12-30] — Возврат к большому подземелью по паролю Charvory

### Изменено

- Удалена сгенерированная мини-карта Deep Sewers: `charvory` у знака в канализации Британии снова телепортирует в существующее большое подземелье на Felucca (`6519, 479, -40`), а повторное `charvory` там возвращает к знаку (`6050, 1430, 5`).
- Добавлена автоматическая очистка сохранённых объектов и мобов удалённой сгенерированной карты (`DeepSewersSystem`): комнаты, телепорты, маркер и мобы в диапазоне `6770..7030 / 2370..2415` удаляются при старте, чтобы не оставалось мусора в существующих сохранениях.
- Обновлены `Data/Decoration/Britannia/NERUN-BritainSewers.cfg`, `README.md` и `CHANGELOG.md`.

## [2026-12-30] — Исправлена геометрия первого уровня Deep Sewers

### Исправлено

- Заменены некорректные тайлы `cave floor`/`cave wall` на цельные каменные полы и каменные стены (`stone`/`stone wall`) для всех уровней Deep Sewers — первый уровень больше не выглядит как чёрно-зелёная шахматная сетка с гигантскими рёбристыми стенами.
- Поднят уровень пола до `Z=5` под каменные плиты; маркер подземелья получил версию постройки (`BuildVersion = 2`), поэтому при следующем запуске старая сломанная геометрия автоматически удаляется и пересоздаётся без дублей, а сохранённые старые мобы этих комнат вычищаются.

## [2026-12-30] — Полная реализация подземелья Deep Sewers

### Добавлено

- В `Scripts/Custom/BritainSewer/DeepSewersSystem.cs` построены 5 отдельных уровней Deep Sewers на Felucca с сохранением геометрии в мире (маркер `DeepSewersSentinel`): газовый лабиринт с невидимыми стенами, кислотный зал, орочий лабиринт, кристаллическая пещера с остатками мунгейта и запечатанная комната выхода.
- Реализована система опасностей: газ наносит периодический урон и отравляет (`Poison.Lesser`), кислота — более сильный урон и `Poison.Regular`; `AcidProofRobe` уменьшает урон вдвое и защищает от отравления. Опасные клетки визуально выделены зелёным полом.
- Добавлены T2A-совместимые мобы `AcidElemental`, `CrystalElemental`, `Quagmire`, `OrcBrute` (`DeepSewersMobiles.cs`) и автоматический респавн по группам: кислотный/отравленный элементали, орки всех типов, кристаллические элементали и quagmire.
- Настроены переходы между всеми уровнями: `charvory` у знака → уровень 1; лестницы-телепорты 1→2→3→4; валун в кристаллической пещере → запечатанная комната; выход из неё → `6050, 1430, 5` в канализации Британии. Старый возвратный телепорт из прошлой версии автоматически удаляется, а существующий телепорт у знака обновляется на новую точку входа.
- Обновлена декорация `NERUN-BritainSewers.cfg`, `Scripts.csproj`, `README.md` и `CHANGELOG.md`.

## [2026-12-30] — Рабочий пароль Charvory в канализации Британии

### Добавлено

- В `Scripts/Custom/BritainSewer/BritainSewerSecret.cs` добавлен автоматический установщик скрытого `KeywordTeleporter` у знака в комнате с рычагами в канализации Британии (`6049, 1430`). Фраза `charvory` в радиусе 3 клеток телепортирует в Deep Sewers на Felucca (`6518, 466, -45`), а повторное произнесение `charvory` там возвращает к знаку (`6050, 1430, 5`).
- Телепорт также добавлен в `Data/Decoration/Britannia/NERUN-BritainSewers.cfg`, а при старте сервера проверяется и при необходимости создаётся в существующем мире без пересоздания декораций.
- Обновлены `README.md`, `CHANGELOG.md` и `Scripts/Scripts.csproj`.

## [2026-12-30] — Автоматический запуск сезонных событий Holiday Stuff

### Добавлено

- Новый `HolidayEventScheduler` (`Scripts/Holiday Stuff/HolidayEventScheduler.cs`) проверяет текущую дату раз в минуту и самостоятельно запускает/останавливает сезонные события без ручного вмешательства и перезапуска сервера. Даты и переключатели вынесены в `Config/HolidayEvents.cfg` (`HolidayEvents.Enabled`, `Halloween`/`Christmas`/`Valentine` с `Start`/`End` в формате `MM-DD`, конечный день включён, поддерживается переход через Новый год).
- Для Halloween автоматически активируются `TrickOrTreat` (подписка на речь и отписка по окончании), `PumpkinPatchSpawner` (спавн тыкв и очистка полей при остановке) и `HalloweenHauntings` (таймеры и обработчик смерти игрока с корректным включением/выключением).
- Для Christmas `WinterGiftGiver2004` переведён на повторяющееся окно 24 декабря — 1 января; `GiftGiving` получил виртуальные `IsActive(DateTime)` и `GetWindowStart(DateTime)`, чтобы праздничные подарки выдавались автоматически каждый сезон.
- Для Valentine `CupidsArrow.CheckSeason` использует общий планировщик с настраиваемым февральским окном (включая 29 февраля в високосные годы).
- Устранены жёстко заданные даты 2004/2012 в `HolidaySettings`, `WinterGiftGiver2004` и движках Хэллоуина; обновлены `README.md`, `CHANGELOG.md`, `Scripts/Scripts.csproj` и добавлен `Config/HolidayEvents.cfg`.

## [2026-12-30] — Исправлено размещение заказов MonsterBounty на досках объявлений

### Исправлено

- `MonsterBountyMessage` больше не падает с `NullReferenceException` при создании системного объявления без игрока-автора: `BulletinMessage` теперь безопасно обрабатывает `poster == null`, подставляя автора «Town Crier».
- `MonsterBountyManager.PostToAllBoards` теперь собирает список существующих `BaseBulletinBoard` перед добавлением сообщений (чтобы не изменять `World.Items` во время обхода) и публикует заказы на всех обычных досках объявлений в мире, включая доски таверн и гостиниц; добавлена защита от дублей по `ContractId`.
- При старте сервера сообщения заказов синхронизируются для уже активных контрактов; трофей MonsterBounty теперь можно сдать перетаскиванием на доску объявлений, как и указано в описании трофея.

## [2026-12-30] — Система торговцев MerchantBot и спавны в SpawnFelucca

### Добавлено

- В `Scripts/Custom/MerchantBot/` перенесены `BaseMerchantBot` и `GuildMerchants` из ServUO, адаптированные под T2A/Felucca. Доступны 12 профессий (`Tailor`, `Carpenter`, `Mage`, `Warrior`, `Ranger`, `Thief`, `Tinker`, `Healer`, `Bard`, `Miner`, `Fisherman`, `Blacksmith`) по 4 уровня (T1–T4).
- Торговцы используют `PlayerVendor`: динамически обновляют ассортимент каждые 4 часа (до 15 позиций), скупают подходящие предметы у игроков перетаскиванием в рюкзак и с шансом выкупают товары у других `PlayerVendor` на той же карте. T2+ получают исключительное качество, усиленные свойства оружия/брони и множитель цены `1/3/8/20`.
- Доступ к T3/T4 ограничен NPC-гильдией профессии и рангом по сумме навыков персонажа (замена отсутствующего в T2A `GuildRankSystem`/`QuestGuildRank`); T1/T2 доступны всем, администраторы имеют доступ всегда. Добавлен хук `PlayerVendor.CanBuyFrom(Mobile)` и проверки в `PlayerVendor.TryToBuy`/`PlayerVendorBuyGump`, чтобы запрет действовал также для контекстного меню и gump покупки.
- Добавлена карта `Data/Monsters/felucca/MerchantBots.map` (SpawnID `230`) с 28 `PremiumSpawner` в городах Felucca и пункт «Merchant Bots» в `SpawnMapCatalog.Felucca` (меню `[SpawnFelucca`/`[UnloadFelucca`, `[SpawnGen felucca/MerchantBots.map`).

### Изменено

- Из меню `[Createworld` удалён пункт `GenMercenaryCaptains` («Mercenary captains (Felucca)»): капитаны наёмников и торговцы добавляются только через карты спавнов Nerun's Distro в `[SpawnFelucca`; команда `[GenMercenaryCaptains` и карта `MercenaryCaptains.map` (ID `229`) сохранены.
- Обновлены `Scripts/Scripts.csproj`, `README.md`, `CHANGELOG.md`, `Scripts/Custom/MercenarySystem/README.md` и добавлен `Scripts/Custom/MerchantBot/README.md`.

## [2026-12-30] — Все навыки наёмников стали прокачиваемыми

### Изменено

- Добавлен `MercenarySkillTemplate`: все классы начинают с низких стартовых навыков вместо прежних 50–85. `Knight` — Swords 35 / Tactics 30 / Anatomy 25 / Parry 25; `Mage` — Magery 35 / EvalInt 30 / Meditation 30 / Wrestling 20; `Ranger` — Archery 35 / Tactics 30 / Anatomy 25; `Bard` — Musicianship 30 / Discordance 30 / Provocation 25 / Peacemaking 25 / Magery 20; `Thief` — Fencing 35 / Tactics 30 / Stealth 25 / Lockpicking 30 / RemoveTrap 20 / DetectHidden 30; `Paladin` — Swords 35 / Tactics 30 / Healing 30 / Anatomy 25 / Parry 25 / MagicResist 20.
- Навыки растут при использовании в бою/командах (штатные `CheckSkill`/`CheckTargetSkill`) и на `+10` за каждый уровень наёмника до 10-го.
- `BaseMercenary` версия сериализации повышена до 3: старые сохранения (версия < 3) при загрузке ограничивают классовые навыки уровнем по новой шкале (`старт + (уровень - 1) * 10`), чтобы ранее созданные наёмники тоже стали прокачиваемыми. Новые сохранения версии 3 сохраняют полученные через использование значения без сброса.
- Обновлены `README.md`, `CHANGELOG.md` и `Scripts/Custom/MercenarySystem/README.md`.

## [2026-12-30] — Бард-наёмник использует бардские навыки в бою

### Добавлено

- Новый `MercenaryBardAI` (наследник `MercenaryMageAI`) подключён через `BaseMercenary.ForcedAI`: в бою бард автоматически применяет `Provocation` для стравливания двух врагов, `Discordance` для ослабления текущей цели и `Peacemaking` при здоровье ниже 60% для успокоения противника. При отсутствии инструмента, подходящей цели или на откате навыков AI переключается на обычную магию (`Magery`).
- `Bard` получил навыки `Provocation 70` и `Peacemaking 70` в дополнение к `Musicianship 80`, `Discordance 80` и `Magery 60`. Музыкальные инструменты теперь создаются в рюкзаке (`PackItem`) и расходуют заряды при использовании; старые сохранения `BaseMercenary` (версия < 2) получают недостающие навыки и инструмент в рюкзаке, а выкуп павшего барда восстанавливает инструмент при необходимости.
- Проверены механика `Provocation` (оба монстра начинают драться друг с другом), `Discordance` (эффект применяется), `Peacemaking` (цель успокоена) и наличие инструмента в рюкзаке при создании барда.
- Обновлены `README.md`, `CHANGELOG.md`, `Scripts/Custom/MercenarySystem/README.md` и `Scripts/Scripts.csproj`.

## [2026-12-30] — Навыки вора-наёмника стартуют с низких значений

### Изменено

- Стартовые навыки `Thief` снижены с `Lockpicking 85` / `RemoveTrap 80` / `DetectHidden 75` до `Lockpicking 30` / `RemoveTrap 20` / `DetectHidden 30`. Они прокачиваются при использовании команд взлома и обезвреживания и растут на +10 за каждый уровень наёмника вместе с остальными положительными навыками: на 3-м уровне — `50/40/50`, что открывает обезвреживание ловушек (`Lockpicking >= 50`, `DetectHidden >= 50`).
- Миграция старых сохранений `BaseMercenary` (версия < 1) теперь задаёт новые стартовые значения вместо прежних; уже сохранённые версии 1 с прокачанными навыками не понижаются.
- Обновлены `README.md`, `CHANGELOG.md` и `Scripts/Custom/MercenarySystem/README.md`.

## [2026-12-30] — Команды наёмников: взлом замков и обезвреживание ловушек

### Добавлено

- Новый `MercenaryCommands.cs`: владелец может отдавать наёмнику голосовые команды в радиусе 6 клеток. Для `Thief` доступны «вскрой замок» / «взломай» / `pick lock` / `unlock` (выбор запертого `ILockpickable`-контейнера в радиусе 2 клеток от наёмника) и «обезвредь ловушку» / `disarm trap` (выбор `TrapableContainer` в радиусе 2 клеток). Команда «команды» / `help` выводит справку.
- Взлом выполняется через `Lockpicking` и требует `Lockpick` в рюкзаке наёмника: успех открывает замок, при неудаче 25% шанс сломать отмычку. Обезвреживание требует `Lockpicking >= 50` и `DetectHidden >= 50`, затем проверяет `RemoveTrap` против `TrapPower`; успех очищает ловушку, неудача её не активирует. Обе операции занимают 3 секунды и блокируют повторные приказы до завершения.
- `Thief` при создании получает `Lockpicking 85`, `RemoveTrap 80`, `DetectHidden 75` и 50 отмычек. При загрузке старых сохранений (версия `BaseMercenary` 0 → 1) недостающие навыки и отмычки добавляются автоматически; при выкупе старого павшего вора отмычки также восстанавливаются.

### Изменено

- `BaseMercenary` перехватывает голосовые команды до стандартного `BaseAI`, сохраняя обычные приказы питомца. Добавлен файл в `Scripts/Scripts.csproj`; обновлены `README.md`, `CHANGELOG.md` и `Scripts/Custom/MercenarySystem/README.md`.

## [2026-12-30] — Случайное оружие у наёмников

### Добавлено

- В `BaseMercenary` стартовое вооружение теперь выбирается случайно из пула, подходящего навыку класса: `Knight` и `Paladin` получают мечи, топоры и древковое оружие (`Broadsword`, `Longsword`, `ThinLongsword`, `VikingSword`, `Cutlass`, `Scimitar`, `Katana`, `Axe`, `BattleAxe`, `DoubleAxe`, `ExecutionersAxe`, `LargeBattleAxe`, `TwoHandedAxe`, `Bardiche`, `Halberd`); `Thief` — `Dagger`, `Kryss`, `ShortSpear`, `Spear`, `WarFork` или `TribalSpear`; `Ranger` — `Bow`, `Crossbow` или `HeavyCrossbow`; `Mage` — `GnarledStaff`, `QuarterStaff` или `BlackStaff`; `Bard` — `Tambourine`, `TambourineTassel`, `Drums`, `Harp`, `Lute` или `LapHarp`.
- `Knight` добавляет `BronzeShield` только к одноручному оружию; при двуручном мече, топоре или древковом оружии щит не создаётся.
- `Ranger` получает 40 стрел для лука или 40 болтов для арбалета; выбранное оружие и боеприпасы входят в экипировку/рюкзак и сохраняются системой выкупа.

### Исправлено

- `ArcherAI` проверяет наличие боеприпасов по типу оружия (`BaseRanged.AmmoType`), а не только `Arrow`, поэтому NPC с арбалетом корректно используют болты и не убегают без стрел.
- Обновлены `README.md`, `CHANGELOG.md` и `Scripts/Custom/MercenarySystem/README.md`.

## [2026-12-30] — Спавны капитанов наёмников в Nerun's Distro

### Добавлено

- Добавлена карта спавнов `Data/Monsters/felucca/MercenaryCaptains.map` (SpawnID `229`): 14 `PremiumSpawner` с Капитаном Наёмников (`MercenaryCaptain`) у банков городов Felucca (Britain, Minoc, Trinsic, Magincia, Skara Brae, Jhelom, Vesper, Moonglow, Yew, Cove, Delucia, Papua, Nujel'm, Ocllo). Каждый спавнер содержит 1 капитана с домашним радиусом 4 и возрождает его после гибели.
- В `SpawnMapCatalog` для Felucca добавлен пункт «Mercenary Captains» (`MercenaryCaptains.map`, ID `229`), доступный в меню `[SpawnFelucca`, `[UnloadFelucca` и `[PremiumSpawner`; напрямую карта загружается командой `[SpawnGen felucca/MercenaryCaptains.map`.

### Изменено

- `[GenMercenaryCaptains` (Administrator) и пункт «Mercenary captains (Felucca)» в `[Createworld` теперь идемпотентно удаляют старые спавнеры с ID `229` и оставшихся капитанов, затем создают спавнеры из `felucca/MercenaryCaptains.map` вместо статичных NPC.
- Обновлены `README.md`, `CHANGELOG.md` и `Scripts/Custom/MercenarySystem/README.md`.

## [2026-12-30] — Убраны классы наёмников Necromancer и Samurai

### Исправлено

- Из системы наёмников удалены классы `Necromancer` и `Samurai` (отсутствуют в T2A): убраны из `MercenaryClass`, создания `BaseMercenary`, прогрессии, контрактов, ассортимента капитана и обёрток `MercenaryNecromancer`/`MercenarySamurai`. В магазине осталось 6 классов (18 контрактов вместо 24).
- Старые сериализованные значения классов `6`, `7`, `8`, `9` безопасно преобразуются в `Mage`/`Knight`, чтобы старые сохранения не падали при загрузке.

## [2026-12-30] — Перенос системы наёмников из ServUO

### Добавлено

- В `Scripts/Custom/MercenarySystem/` перенесены `BaseMercenary`, `MercenaryContract`, `MercenaryCaptain`/`SBMercenaryCaptain`, `MercenaryDatabase` (классы и прогрессия), `MercenaryBuybackGump` и `MercenaryRescueSystem`.
- Шесть классов наёмников (`Knight`, `Mage`, `Ranger`, `Bard`, `Thief`, `Paladin`), контракты уровней 1–3 у капитана (65 000 / 74 750 / 85 963 золотых), прокачка до 10 уровня, 2 слота контроля, экипировка владельцем и рюкзак наёмника.
- Сохранение павших наёмников в `Saves/Custom/MercenaryRescue.bin` с выкупом у капитана за половину цены контракта из банка и возвратом экипировки/рюкзака.
- Команда `[GenMercenaryCaptains` (Administrator) и пункт «Mercenary captains (Felucca)» в `[Createworld` — идемпотентно расставляют 14 капитанов у банков городов Felucca; `SmartNpcSystem` открывает магазин капитана по команде «нанять»/`hire`.

### Адаптация под T2A

- Убраны недоступные в T2A расы (только `Human`), Chivalry/Necromancy/Bushido и отсутствующие предметы: `Paladin` использует Swords/Tactics/Healing/Anatomy/Parry/MagicResist. Значения `SetHits` пересчитаны под T2A-масштабирование, статы классов соответствуют источнику.
- `EventSink.CreatureDeath` заменён ранним хуком `MercenaryRescueSystem.HandleCreatureDeath` в `BaseCreature.OnDeath` до удаления не-игрока; предметы павшего наёмника изымаются из мира в `Map.Internal` и очищаются с трупа, чтобы не было дублей.
- `MercenaryRescueSystem` сохраняет строки с префиксом (`BinaryFileWriter(..., true)`), совместимым с `BinaryFileReader.ReadString()`; `MageAI.RunTo` сделан `virtual` для `MercenaryMageAI`.
- `BaseHire` (и `BaseMercenary`) исключены из `SoloBalance.IsValidTarget`, чтобы дружественные наёмники не получали масштабирование монстров.
- `BaseHire.cs` и новые файлы добавлены в `Scripts/Scripts.csproj`; обновлены `README.md`.

## [2026-12-30] — Немного повышена опасность монстров без изменения чемпионов

### Изменено

- Добавлен параметр `SoloBalance.MonsterDangerMultiplier` в `Config/SoloBalance.cfg` (по умолчанию `1.10`): на 10% повышает здоровье, исходящий урон, регенерацию и пассивное лечение, запас и регенерацию маны монстров.
- Чемпионы (`BaseChampion`) и минионы алтарей чемпионов (`IsChampionSpawn`) исключены из действия множителя — их характеристики и текущие множители `Boss*`/`Regular*` остаются без изменений. При загрузке сохранения список минионов `ChampionSpawn` заново помечает их `IsChampionSpawn=true`, поэтому защита сохраняется между перезапусками.
- Новый множитель применяется к новым спавнам монстров и после их респавна; уже сохранённые в мире существа сохраняют прежнее масштабирование.

## [2026-12-30] — Исправлено бесплатное обучение навыкам через SmartNpcSystem

### Исправлено

- Команда `тренировать <навык>` / `train <skill>` в `SmartNpcSystem` вызывала `BaseCreature.Teach(..., doTeach: true)`, из-за чего NPC мгновенно повышал навык (включая `Lockpicking`) без оплаты. Теперь используется стандартный режим `doTeach: false`: NPC называет цену и ждёт золото, а навык повышается только через `OnGoldGiven` после оплаты.

## [2026-12-30] — AnkhPendant: настраиваемый дроп в Despise

### Добавлено

- С диких монстров (не `Controlled`/`Summoned`/`IsBonded`/`NoKillAwards`) в регионе `Despise` на Felucca появился шанс выпадения `AnkhPendant` в труп убитого монстра; требуется убийство игроком.
- Шанс задаётся параметром `KarmaVirtue.AnkhPendantDespiseDropChance` в `Config/KarmaVirtue.cfg` (по умолчанию `0.001` = 0.1%, `0` отключает дроп; значения ограничиваются диапазоном `0..1`).
- Обновлены `README.md` и пример конфигурации `Config/KarmaVirtue.cfg`.

## [2026-12-30] — Настраиваемая эпоха и возврат спавнеров Nerun's Distro

### Добавлено

- Добавлен `Config/Expansion.cfg` с параметром `Expansion=T2A|UOR|UOTD` (по умолчанию `UOTD`); `CurrentExpansion.Configure` читает файл, поддерживает названия эпох и их числовые значения, предупреждает о неизвестном значении и использует `UOTD` как запасной вариант.
- `MapDefinitions` регистрирует карты по выбранной эпохе: `Felucca` всегда, `Trammel` для UOR/UOTD, `Ilshenar` для UOTD, `Internal` всегда. Перед регистрацией проверяется наличие `mapN.mul`/`mapNLegacyMUL.uop`, `staidxN.mul` и `staticsN.mul`; неполный фасет пропускается с предупреждением.
- В `Server/Map.cs` восстановлены свойства `Map.Ilshenar`, `Map.Malas`, `Map.Tokuno` и `Map.TerMur`.
- В Nerun's Distro восстановлены команды и меню `[SpawnTrammel`, `[SpawnIlshenar`, `[SpawnMalas`, `[SpawnTokuno` и соответствующие `[Unload...`; меню `[PremiumSpawner` (`[Spawner`) динамически показывает только доступные фасеты.
- Шесть карт спавнов поздних дополнений (`BlightedGrove`, `PaintedCaves`, `PalaceOfParoxysmus`, `PrismOfLight`, `Sanctuary`, `SolenHive`) возвращены из `Disabled/Nerun's Distro/ML/Monsters/Felucca/` в `Data/Monsters/felucca/` и добавлены в меню `[SpawnFelucca`/`[UnloadFelucca`.

### Изменено

- `SpawnGen` выбирает карту по номеру из `.map` среди зарегистрированных карт текущей эпохи и пропускает спавнеры недоступных карт с однократным предупреждением; сообщения об эпохе обновлены.
- Задан порядок инициализации `CurrentExpansion` → `DataPath` → `MapDefinitions`, чтобы проверка клиентских файлов карт выполнялась после загрузки `Config/DataPath.cfg`.
- `[Createworld` показывает название выбранной эпохи в заголовке; `[SpawnFelucca` включает все 28 карт Felucca и пункт `Champion Lore & Dungeons`.
- Обновлена документация в `README.md` по настройке эпохи, регистрации карт и спавнерам Nerun's Distro.

## [2026-12-30] — ChampionLore: персональная видимость скрытого люка

### Исправлено

- Найденный скрытый люк `ChampionLoreTrapDoor` теперь виден только игрокам, у которых есть соответствующая подсказка в дневнике. `SendInfoTo` проверяет прогресс конкретного клиента (`IsVisibleTo`), поэтому находка одним игроком больше не проявляет люк для всех остальных.
- При повторном открытии подсказки предмет отправляется клиенту через `Delta(ItemDelta.Update)` с той же персональной проверкой.

## [2026-12-30] — Исправлен stack overflow в заклинаниях изменения характеристик

### Исправлено

- `SpellHelper.AddStatBonus` и `SpellHelper.AddStatCurse` больше не вызывают сами себя бесконечно: восстановлены вызовы перегрузок с `GetOffset(caster)` и `GetDuration(caster)`.
- Восстановлена перегрузка `AddStatOffset(mobile, type, offset, duration)`; `BaseStrengthPotion`, `BaseAgilityPotion` и `MagicFish` снова передают свою длительность эффекта.
- Исправляет падение сервера (`Stack overflow`) при `Feeblemind`, `Clumsy`, `Weaken`, `Curse`, `MassCurse`, `Bless`, `Strength`, `Agility`, `Cunning` и зельях/магической рыбе.

## [2026-12-30] — ChampionLore: поиск свитка у предметов и подбор в рюкзак

### Изменено

- `Detect Hidden` в хранилищах `KhaldunDecorationAddon` больше не выдаёт запись сразу в любой точке комнаты. Тайники перенесены к декоративным предметам (водяная бочка, груды ящиков, ящики и бочки); срабатывание требует, чтобы цель поиска была не дальше 2 клеток от тайника, а игрок — не дальше 3 клеток.
- `Detect Hidden` теперь проявляет физический свиток `ChampionLoreHiddenScroll` на полу. Свиток нужно поднять в рюкзак и дважды щёлкнуть по нему в инвентаре, после чего он добавляет соответствующую запись в дневник и исчезает. Повторное обнаружение не создаёт дубликаты.
- В журнале и сообщении после входа показывается подсказка, возле какого предмета искать свиток. У мини-подземелий блуждающих алтарей также добавлена бочка рядом с местом поиска.
- При сбросе прогресса/пересоздании мира проявившиеся свитки удаляются.

## [2026-12-30] — ChampionLore: скрытые люки снова скрываются со временем

### Изменено

- Найденный или осмотренный `ChampionLoreTrapDoor` автоматически скрывается через `ChampionLoreQuest.TrapDoorHideMinutes` минут (по умолчанию `20.0`), сбрасывая `HintRevealed`/`HasBeenExamined` и удаляя предмет у клиентов.
- Таймер скрытия теперь запускается уже при первом появлении люка после подсказки (и при поиске через `Detect Hidden`), а не только после осмотра `Forensics`.

## [2026-12-30] — Перенесён RandomMarkedRuneSystem (случайные руны тайников)

### Добавлено

- Портирован мод случайных размеченных рун из ServUO в `Scripts/Custom/RandomMarkedRuneSystem/RandomMarkedRuneSystem.cs`.
- Добавлена адаптированная под Felucca-only XML-таблица `Data/Custom/CustomRuneSpots.xml` (25 точек: входы в подземелья, алтари, опасные места и глубины подземелий).
- Добавлены команды `[ReloadRuneSpots` (Administrator) и `[GiveRandomRunes` (GameMaster).
- В `BaseCreature.OnDeath` добавлен хук `RandomMarkedRuneSystem.HandleCreatureDeath(this, c)` — в T2A нет `EventSink.CreatureDeath`.
- Вместо отсутствующего в T2A `SkillCapScroll` редкой наградой тайника служит `TreasureMap` 4–6 уровня; все карты и координаты сведены к Felucca.

## [2026-12-30] — ChampionLore: вид люка и верёвочной лестницы

### Исправлено

- Скрытый люк `ChampionLoreTrapDoor` теперь использует классическую графику деревянного люка с кольцом `0x3E65` вместо каменного блока `0x07A3`.
- Выход `ChampionLoreExit` теперь выглядит как верёвочная лестница `0x08A5`; при загрузке старых сохранений и в `[GenChampionLore` модель обновляется автоматически.

## [2026-12-30] — ChampionLore: подземелья вынесены на сушу, скрытые лазы не видны заранее

### Исправлено

- `KhaldunDecorationAddon` перенесён с океана `(6232, 2887, -1)` на сушу `(6648, 3516, -1)`; все координаты компонентов теперь X ≥ 6569 (≥ 6320). Точки прибытия, выходы, тайники, пыль и книги четырёх хранилищ сдвинуты на `+416, +629`.
- Одиннадцать мини-подземелий `WanderingAltarDungeonAddon` перенесены с океана вокруг `4800, 2800` на сушу вокруг `6744, 3504` (X ≥ 6738, все клетки `z = 0`).
- Скрытый лаз `ChampionLoreTrapDoor` больше не виден до найденной подсказки даже персонажам с правами администратора: скрытые предметы не отправляются клиенту, а `Detect Hidden`/`OnRevealed` не открывают лаз без соответствующей подсказки в прогрессе игрока.
- `ChampionLoreHiddenCache` также скрыт от клиентов до обнаружения.

## [2026-12-30] — Блуждающие алтари выделены в отдельную главу дневника

### Изменено

- У шести обликов чемпионов осталось по три части (`18` обычных мест-подсказок вместо `24`); повторяющийся список из 11 блуждающих алтарей убран из их свитков и полных записей.
- Добавлена отдельная глава «Блуждающие алтари Земель Потерянных»: `11` мест-подсказок, `11` свитков и `11` отдельных мини-подземелий `WanderingAltarDungeonAddon`. Каждый свиток раскрывает координаты и приметы только одного алтаря; после сбора всех 11 открывается общая полная запись.
- Для блуждающих подсказок добавлены собственные слова-ключи и отдельные скрытые тайники `ChampionLoreHiddenCache`; `[GenChampionLore` пересоздаёт их вместе с остальным контентом Nerun's Distro.
- Старые `_4` подсказки/свитки и объекты прежних 24 мест удаляются при миграции; прогресс по частям 1–3 сохраняется.

## [2026-12-30] — ChampionLore: полы и стены подвалов Going Gumshoe

### Исправлено

- `KhaldunDecorationAddon` теперь строит каменный пол по всей площади четырёх подвалов и замыкает каждый подвал ориентированными стенами (27 — вертикальные, 28 — горизонтальные), а не оставляет декор висеть над водой Фелукки. Точки прибытия, тайники, выходы и книги находятся на полу и достижимы.

## [2026-12-30] — ChampionLore перенесён в генерацию Nerun's Distro

### Изменено

- Убрана автоматическая генерация `ChampionLoreQuest` на `ServerStarted`; объекты и подземелья теперь создаются через Nerun's Distro.
- Добавлена команда `[GenChampionLore` (Administrator) и файл `Scripts/Customs/Nerun's Distro/New/Commands/GenChampionLore.cs`. Она идемпотентно удаляет старые объекты ChampionLore и `KhaldunDecorationAddon`, затем заново создаёт 24 места-подсказки, 24 лаза, 4 хранилища `KhaldunDecorationAddon`, 4 скрытых тайника, 4 выхода, пыль/книги и 2 хроники.
- `[GenChampionLore` добавлен в `[Createworld`, в меню `[SpawnFelucca` и в главное меню `[PremiumSpawner`.
- `[ChampionLoreStatus` больше не вызывает генерацию сам — до запуска генератора он показывает нули.

## [2026-12-30] — ChampionLoreQuest: один скрытый свиток на хранилище

### Исправлено

- Убраны 24 статических `ChampionLoreFragment` и 20 декоративных улик, которые визуально путались со свитками и лежали кучей в одном хранилище. При миграции они удаляются из мира.
- В каждом из четырёх хранилищ теперь один невидимый `ChampionLoreHiddenCache`. `Detect Hidden` в хранилище выдаёт ровно один свиток — для той подсказки (места), через которую игрок вошёл; остальные подсказки нужно искать в других местах Британии.
- Статус `[ChampionLoreStatus` показывает `тайники: 4/4` вместо количества мировых свитков; прогресс и уже полученные части сохраняются.

## [2026-12-29] — KarmaVirtueSystem: защита сохранения от обрезанного файла

### Исправлено

- `KarmaVirtueManager.Save` теперь пишет снимок состояния во временный файл и атомарно копирует его поверх `Saves/Custom/KarmaVirtueSystem.bin` под блокировкой; обрыв/исключение во время сохранения больше не оставляет файл из 8 байт.
- `KarmaVirtueManager.Load` корректно обрабатывает `EndOfStreamException`/повреждённый файл: сбрасывает состояние святилищ до пустого и пишет одно короткое предупреждение вместо трассировки.
- Восстановлен корректный формат версии 5 (снимок словарей + активные кулдауны Хаоса).

## [2026-12-29] — ChampionLoreQuest: возврат в дневник и сброс подсказок

### Исправлено

- Дневник больше не использует Gump-страницы (из-за них главный экран оставался виден поверх карточки облика). Теперь главный список и карточка облика — отдельные окна, переключаемые через `Reply`: кнопка облика (`100+index`) открывает карточку, «К списку записей» (`buttonID=1`) пересоздаёт главный экран.
- Добавлена команда `[ChampionLoreReset` (GameMaster): без аргументов сбрасывает прогресс вызывающего, с именем игрока — указанного игрока, `all` — всех игроков. Одновременно сбрасываются визуальные состояния лавов/свитков в мире (скрываются) для повторной проверки.

## [2026-12-29] — ChampionLoreQuest: 24 места-подсказки и один свиток за поход

### Изменено

- Для каждого из шести обликов чемпионов введено по **4 подсказки** (всего 24): «Где искать алтарь», «Слово пробуждения», «Печать и предостережение», «Блуждающие алтари». Полная запись открывается после сбора всех четырёх свитков.
- Вместо четырёх кладбищенских надгробий создаются **24 разных места-подсказки** по всей Британии (кладбища, города, входы в подземелья, руины, Земли Потерянные): надгробия, камни, книги, пни, ларцы и стеллажи. Часть мест проверяется `Forensics`, часть — `Evaluating Intelligence`.
- Каждая подсказка открывает локальный замаскированный лаз и даёт слово-ключ. Лаз ведёт в одно из четырёх общих хранилищ `KhaldunDecorationAddon`: часть I — Британия (`boreas`), II — Мунглоу (`carthax`), III — Веспер (`moriens`), IV — Йев (`tenebrae`).
- В каждом хранилище лежат 6 невидимых свитков (по одному на облик); `Detect Hidden` открывает только свиток найденной подсказки. Игрок получает один свиток за один визит и идёт искать следующее место; расшифровка — `Evaluating Intelligence`.
- Возвратная лестница переносит игрока к тому лазеру, через который он вошёл (последний вход сохраняется в прогрессе игрока, версия файла 2).
- Добавлена автоматическая миграция старых сохранений: старые 4 надгробия и люки удаляются, уже расшифрованные части 1–3 сохраняются, новые 24 места и 24 свитка расставляются автоматически.
- Обновлены дневник (`[ChampionLore`), команда `[ChampionLoreStatus`, тексты и документация.

## [2026-12-29] — Исправлена загрузка сохранений ChampionLoreQuest

### Исправлено

- Всем сохраняемым классам `ChampionLoreQuest` (`ChampionLoreHeadstone`, `ChampionLoreTrapDoor`, `ChampionLoreDustPile`, `ChampionLoreMysteriousBook`, `ChampionLoreParchment`, `ChampionLoreEvidenceItem`, `ChampionLoreFragment`, `ChampionLoreExit`) добавлены конструкторы `(Serial serial)`. Без них мир с уже созданными объектами падал при загрузке с ошибкой `does not have a serialization constructor`.
- Проверена загрузка копии рабочего сохранения: все 4 надгробия, 4 люка, 18 осколков, 4 выхода, 4 кучи пыли, 4 книги, 20 улик, 2 хроники и `KhaldunDecorationAddon` корректно восстанавливаются.

## [2026-12-29] — ChampionLoreQuest переведён на механику и подземелья Going Gumshoe

### Изменено

- Внешний поиск переделан по образцу Going Gumshoe (Treasures of Khaldun): остались четыре повреждённых надгробия на кладбищах Британии, Мунглоу, Веспера и Йева с кодовыми словами `boreas`, `carthax`, `moriens`, `tenebrae`, а вместо временных порталов и собственных комнат используются скрытые люки с вводом кодового слова через `Prompt`.
- Шесть обликов чемпионов распределены по четырём хранилищам Going Gumshoe: Британия (Нечестивый Ужас и Чумная Орда), Мунглоу (Холодная Кровь и Бездна), Веспер (Паук), Йев (Лесной Владыка).
- Перенесён `KhaldunDecorationAddon` из Treasures of Khaldun: те же четыре комнаты в точке `(6232, 2887, -1)` на Felucca, с удалением item ID выше `0x3FFF` и добавлением каменных полов; рядом с точкой прибытия каждой комнаты стоит обратная верёвочная лестница-телепортер (по принципу Going Gumshoe).
- Внутри хранилищ добавлены объекты в стиле Going Gumshoe: куча пыли (`Forensics`), старая книга (`Forensics`, копирование через `Inscription` в свиток-копию) и пять мелких улик (бутылки, расписка, верёвка, карта, инструменты). 18 осколков свитков и полевой дневник сохранены.
- Добавлены хуки в `Scripts/Skills/Inscribe.cs` и `Scripts/Skills/DetectHidden.cs`
- `Forensics` теперь корректно обрабатывает `StaticTarget`: если игрок нацелился на статическое надгробие/плиту в клетке, где стоит объект ChampionLoreQuest, вызов перенаправляется на ближайшее надгробие/люк/улику.; обновлены `ForensicEval.cs` и `EvalInt.cs`, журнал, команда `[ChampionLoreStatus` и документация. Прогресс и настройки остались в `Saves/Custom/ChampionLoreQuest.bin` и `Config/ChampionLoreQuest.cfg`.

## [2026-12-29] — Поиск слов пробуждения алтарей чемпионов (ChampionLoreQuest)

### Добавлено

- Добавлен `Scripts/Custom/ChampionLoreQuest/` — T2A-совместимая поисковая цепочка для подсказок об алтарях чемпионов и их мантрах:
  - шесть внешних улик в Felucca (кладбище Британии, вход в Despise, топи у Destard, горн Миноса, вход в Terathan Keep, Эмпат-Аббатство), осматриваемых навыком `Forensics`;
  - шесть скрытых хранилищ, построенных в пустой области Felucca, с временными порталами от улик и постоянными обратными порталами;
  - 18 осколков свитков (по три на каждый облик), расшифровываемых `Evaluating Intelligence` и содержащих точные координаты алтарей, перечень Lost Lands, мантры и правила перезарядки;
  - «Полевой дневник искателя алтарей» с постраничным просмотром улик, осколков и полных записей; два экземпляра «Хроники шести спящих алтарей» в Британии и Лицее выдают дневник и вводят в курс дела;
  - команды `[ChampionLore` (Player) и `[ChampionLoreStatus` (GameMaster).
- Добавлены хуки в `Scripts/Skills/ForensicEval.cs` и `Scripts/Skills/EvalInt.cs` для обработки предметов ChampionLoreQuest.
- Добавлены `Config/ChampionLoreQuest.cfg` (настройки порога навыков, длительности порталов и включения системы) и сохранение прогресса игроков в `Saves/Custom/ChampionLoreQuest.bin`.
- В `Scripts/Scripts.csproj` добавлены новые файлы.

### Примечание

- Существующие алтари, `ChampionMantraSystem` и правила пробуждения не изменялись; новая система только помогает искать алтари и узнавать их мантры.

## [2026-12-29] — Активация алтарей чемпионов через мантры

### Добавлено

- Добавлен `Scripts/Custom/ChampionMantraSystem/ChampionMantraSystem.cs` (порт механики из ServUO): алтари пробуждаются произнесением мантры рядом с алтарём (радиус 5):
  - Abyss — `kal vas flam`;
  - Arachnid — `an mani`;
  - Cold Blood — `an ex por`;
  - Forest Lord — `vas corp sanct`;
  - Vermin Horde — `des mani`;
  - Unholy Terror — `corp por`.
- При активации речь блокируется (`SpeechEventArgs.Blocked`), воспроизводятся звук и эффекты, показываются сообщения над алтарём и игроку.
- Добавлена проверка кулдауна после гибели чемпиона: во время `RestartDelay` мантра блокируется с сообщением про Рыцаря Доблести.
- Добавлена команда `[SyncMantraAltar` (GameMaster), отключающая `AutoRestart` у всех алтарей, и фоновая проверка раз в минуту.
- При первом запуске после обновления все существующие алтари усыпляются один раз; маркер хранится в `Saves/Custom/ChampionMantraSystem.initialized`.

### Изменено

- В `ChampionSpawn` добавлены `AllSpawns`, `AutoRestart` и `SpawnName` (сериализация обновлена до версии 7 с обратной совместимостью), а `EndRestart` не запускает алтарь автоматически при `AutoRestart=false`.
- `ChampionSpawnController` создаёт все алтари спящими и больше не активирует/не ротирует их автоматически; имена алтарей (`Deceit`, `Desert` и т.д.) сохраняются в `SpawnName`.
- После гибели босса выставляется время перезарядки; по её окончании `EndRestart` не запускает алтарь автоматически при `AutoRestart=false`.

## [2026-12-29] — Nerun's Distro приведён к Third Dawn, включены алтари чемпионов

### Добавлено

- Восстановлена система алтарей чемпионов в `Scripts/Engines/CannedEvil/`: `ChampionSpawn`, `ChampionAltar`, `ChampionPlatform`, `ChampionSkull*`, `ChampionSpawnType/Info`, `StarRoomGate`, `HarrowerGate`, таймеры.
- Восстановлены боссы чемпионов (`BaseChampion`, `Barracoon`, `Neira`, `Semidar`, `Mephitis`, `Rikktor`, `LordOaks`, `Harrower`, `HarrowerTentacles`, `Silvani`, `ServantOfSemidar`) и их `Champion Artifacts`.
- Возвращены необходимые существа для волн `Abyss` и `Forest Lord` (`FireGargoyle`, `Succubus`, `Pixie`, `ShadowWisp`, `Kirin`, `Unicorn`, `Centaur`, `EtherealWarrior`, `SerpentineDragon`) и `UnholyBone`.
- Команда `[GenChampions` перенесена из `Disabled` в `Scripts/Customs/Nerun's Distro/New/Commands/` и включает генерацию 17 алтарей в Felucca (5 подземелий + 12 Lost Lands). Повторный вызов заменяет старый контроллер.
- В `Nerun's Distro` добавлены пункты меню генерации алтарей чемпионов, `[SpawnFelucca`/`[UnloadFelucca` и исправлен `[Createworld` (использует `MoonGen` и только существующие команды).

### Изменено

- `Nerun's Distro` ограничен Felucca/Third Dawn: регистрируются только `SpawnFelucca` и `UnloadFelucca`; меню фасетов Trammel/Ilshenar/Malas/Tokuno удалены.
- Карты поздних дополнений (Blighted Grove, Painted Caves, Palace of Paroxysmus, Prism of Light, Sanctuary, Solen Hive) перенесены из `Data/Monsters/felucca/` в `Disabled/Nerun's Distro/ML/Monsters/Felucca/`.
- `SpawnGen` фильтрует отсутствующих в мире существ при разборе `.map`, чтобы не создавать «битые» спавнеры.
- Минионы алтарей помечаются `BaseCreature.IsChampionSpawn` и исключены из превращения в парагонов; боссы чемпионов добавлены в список боссов соло-баланса.

### Адаптация под T2A/Third Dawn

- Убраны зависимости от AoS/ML-свитков (`PowerScroll`, `StatCapScroll`, `ScrollofTranscendence`), `JusticeProtectors`/`JusticeVirtue` и системы `ChampionTitles`; прогресс добродетели Valor сохранён через локальный `VirtueHelper`.
- Убраны типы чемпионов и алтари Tokuno/ML; `Pacify`/`Subdue` переведены на существующие базы `Spear`/`Halberd`.
- `ChampionSpawn` использует локальные `VirtueHelper`/`VirtueName`; подземелья/таблицы алтарей создаются только для фактически зарегистрированных карт.

## [2026-12-29] — Эпоха поднята до Third Dawn (UO:TD), карта только Felucca

### Изменено

- В `Server/ExpansionInfo.cs` добавлены `Expansion.UOR` и `Expansion.UOTD`, флаги `FeatureFlags.UOR/UOTD`, `ClientFlags` для UO:TD и записи таблицы `Renaissance` / `Third Dawn`.
- В `Server/Main.cs` добавлены свойства `Core.UOR` и `Core.UOTD`.
- `Scripts/Misc/CurrentExpansion.cs` теперь выставляет `Core.Expansion = Expansion.UOTD` (клиент получает `FeatureFlags.ExpansionUOTD`).
- `Scripts/Misc/MapDefinitions.cs` по-прежнему регистрирует только `Felucca` и `Internal`; карты Trammel/Ilshenar/Malas/Tokuno отсутствуют.

## [2026-12-29] — Перенос соло-баланса

### Добавлено

- Добавлены `Scripts/Custom/SoloBalance/SoloBalanceHealth.cs`, `SoloBalanceConfig.cs`, `SoloBalanceBaseCreature.cs` и `Config/SoloBalance.cfg`.
- Масштабирование при спавне: обычные монстры — 60% HP / 75% маны, парагоны — 40% / 50%, боссы — 25% / 25%.
- Снижение урона по игроку и питомцам: обычные — 80%, парагоны — 65%, боссы — 50%.
- Замедление регенерации HP/маны и уменьшение пассивного исцеления врагов; лечение игроком не урезается.
- Восстановление исходных характеристик при приручении; мирные NPC и манекены исключены.
- Состояние соло-баланса сохраняется в `BaseCreature` (версия 19); старые сохранения не масштабируются повторно.

### Адаптация под T2A

- Вместо отсутствующих в T2A боссов используется список опасных монстров T2A + `GuardianAvatarBoss`.
- Учтены T2A seed-поля здоровья/маны и `OnHeal`/`AlterMeleeDamageTo`/`AlterSpellDamageTo`; обработчики регенерации подключаются после `RegenRates.Configure`.

## [2026-12-29] — Перенос парагонов из ServUO

### Добавлено

- Добавлены `Scripts/Custom/Paragon/Paragon.cs`, `ParagonConfig.cs` и `Config/Paragon.cfg`.
- Парагоны появляются при спавне агрессивных монстров в Felucca по формуле шанса ServUO (`1 / round(20 - fame/3200)`, настраивается множителем).
- Перенесено усиление парагона: цвет `0x501`, суффикс `(Paragon)`, `×5` HP, бонусы к статам/навыкам/скорости/урону/Fame/Karma, усиленная регенерация и дополнительный лут.
- Парагоны с шансом оставляют `ParagonChest`; награда за убийство адаптирована под T2A (карта сокровищ 5–6 уровня вместо AOS-артефактов).
- Рабочий сеттер `BaseCreature.IsParagon`, хук `OnBeforeSpawn`, выпадение сундука в `OnBeforeDeath` и награда в `OnKilledBy`.

### Адаптация под T2A

- Список миров ограничен Felucca; исключены животные, торговцы, эскортные и мирные NPC.
- Учтены T2A seed-поля максимумов маны/стамины при конвертации и обратном превращении.
- Убрана зависимость от `Core.AOS` и отсутствующих AOS-артефактов.

## [2026-12-29] — Мантра Chaos Shrine заменена на лорную формулу

### Изменено

- Мантра `CHAOS` заменена на `in vas xen rel` в стиле силовых слов Ultima (в пару к ритуалу `in vas mani xen`). Регистр букв не важен.

## [2026-12-29] — Перенос Bestiary

### Добавлено

- Перенесён бестиарий в `Scripts/Custom/Bestiary/`: `BestiarySystem`, `BestiaryMechanics`, `BestiaryBook`, `BestiaryResearchScroll`, `BestiaryConfig`.
- Знания о монстрах (`0.0–100.0%`) и убийства сохраняются в `Saves/Custom/BestiaryData.bin`; настройки — в `Config/Bestiary.cfg`.
- Бонусы за изучение вида: до +25% урона (хук в `BaseWeapon.OnHit`), до +30% золота в добыче и до 15% шанса дополнительного трофея (обработка в `BaseCreature.OnDeath`).
- Книги бестиария и научные трактаты, команда `[bestiary`, переписывание знаний на свиток за чистый свиток/ману/Inscription.

### Адаптация под T2A

- `Config.Get` заменён локальным `BestiaryConfig`; `Persistence` — на `BinaryFileWriter`/`BinaryFileReader`.
- `EventSink.CreatureDeath` заменён хуком `BaseCreature.OnDeath`, а тест агрессивности монстра — проверкой `FightMode.Aggressor`.
- `ScrollOfTranscendence` заменён на редкие алмазы; панель сопротивлений использует `VirtualArmor`, так как в T2A нет элементарных сопротивлений.

## [2026-12-29] — Перенос SmartNpcSystem

### Добавлено

- Перенесены `SmartNpcSystem` и `RandomNpcQuestSystem` в `Scripts/Custom/SmartNpcSystem/`: динамические приветствия NPC, реплики по погоде/времени/луне, торговля, обучение навыкам, сопровождение, слухи, подсказки мантр и городов.
- Добавлены случайные поручения из `Data/RandomNpcQuests.xml` (`Slay`, `SlayBoss`, `Gather`, `Craft`, `FindItem`, `Deliver`), команды `[MyTask` и `[ReloadRandomQuests`, сохранение в `Saves/Custom/RandomNpcQuests.bin`.
- Прогресс поручений подключён к `BaseCreature.OnDeath` (убийства) и `CraftItem.CompleteCraft` (крафт).

### Адаптация под T2A

- Убраны зависимости от отсутствующих систем `CityLoyaltySystem`/`TradeMinister`, `Shipbuilding`/`SeaTradeGump`, `MercenaryCaptain`, `GuildRankSystem`, `SkillCapScroll` и `CustomPowerScroll`.
- Подсказка мантр привязана к карме по модулю не менее `1000`; ранг случайных квестов рассчитывается от суммы навыков (11 → 1).
- В `Data/RandomNpcQuests.xml` босс `Barracoon` заменён на `LichLord`, недоступные награды-свитки убраны (оставлено золото).
- Учтены T2A-API: `MoonPhase.FullMoon`, `Clock.GetMoonPhase(map, x)`, `BaseEscortable`, `System.Xml` вместо `XDocument`, `BinaryFileWriter` с префиксом строк и хуки через `BaseCreature.OnDeath`/`CraftItem.CompleteCraft`.

## [2026-12-29] — Chaos Shrine меняет путь полностью заряженного AnkhPendant

### Добавлено

- Для стандартного `Chaos Shrine` в Felucca (`1456, 843`) добавлена мантра `CHAOS`.
- Мантра переворачивает путь надетого полностью заряженного (`8/8`) `AnkhPendant`: светлый «Освященный Анкх Аватара» превращается в тёмный «Оскверненный Анкх Бездны» и наоборот, с пересчётом свойств, названия и цвета.
- Изменение пути доступно раз в 3 дня; кулдаун настраивается через `KarmaVirtue.ChaosCooldown` и сохраняется в `Saves/Custom/KarmaVirtueSystem.bin` (формат данных обновлён до версии 5).

### Ограничения

- Нужен надетый на шею `AnkhPendant`, полностью заряженный всеми 8 святилищами, и карма по модулю не менее 1000.
- Кулон в рюкзаке, частично заряженный кулон и персонаж без кулона путь не меняют и кулдаун не расходуют.

## [2026-12-29] — AnkhPendant заряжается только когда надет

### Изменено

- Запись святилища в `AnkhPendant` происходит только если кулон надет на шею (`Layer.Neck`); кулон в рюкзаке не заряжается.
- Временный бафф алтаря на 2 часа по-прежнему не требует наличия `AnkhPendant`.

## [2026-12-29] — Уточнена работа временных баффов и AnkhPendant

### Изменено

- Активация алтаря не требует наличия `AnkhPendant`: временный бафф на 2 часа получает любой персонаж с подходящей кармой.
- Если `AnkhPendant` надет или находится в рюкзаке, активация алтаря записывает святилище в кулон. Постоянные бонусы заряженного кулона действуют только пока он надет; заряд сохраняется в `Saves/Custom/AnkhPendantData.bin`.

## [2026-12-29] — Исправлены и проверены баффы всех алтарей KarmaVirtueSystem

### Исправлено

- Тёмный алтарь Humility теперь реально ускоряет взмахи оружием на 15% через `BaseWeapon.GetDelay` (ранее `WeaponSpeed` нигде не применялся).
- Светлый алтарь Honesty теперь даёт реальную удачу: +150 к шансу и качеству магического лута T2A через `LootPack` и `BaseCreature.AddLoot` (ранее `Luck` не использовался в T2A). Удача `AnkhPendant` также подключена к этому расчёту.

### Изменено

- При активации алтаря в сообщении выводится описание полученного баффа и его длительность.

### Проверено

- Изолированный тест подтвердил наличие и срабатывание всех 8 светлых и всех 8 тёмных баффов, уменьшение задержки атаки тёмным Humility до `100/115` от базовой, а также бонусы к добыче золота и луту.

## [2026-12-29] — Исправлена модель AnkhPendant

- `AnkhPendant` переведён с отсутствующего в T2A ItemID `0x3BB5` на модель серебряного ожерелья `0x1F08` (`SilverNecklace`), чтобы предмет корректно отображался в клиенте T2A.

## [2026-12-29] — Перенос Weapon Leveling

### Добавлено

- Перенесена система Weapon Leveling в `Scripts/Custom/WeaponLeveling/`: `WeaponLevelSystem`, `WeaponTemperingScroll`, `WeaponScrollLoot`, `WeaponItemIdentification`.
- Добавлен свиток древней закалки оружия с требованиями Blacksmithy и проверкой наковальни/горна.
- Добавлена прокачка пробуждённого оружия за убийства, бонус к урону, пробуждение первого и второго Slayer и отображение прогресса через Item Identification.
- Добавлены `Config/WeaponLeveling.cfg` и сохранение прогресса в `Saves/Custom/WeaponLeveling.bin`.

### Адаптация под T2A

- Отсутствующие `BaseChampion` и `BasePeerless` заменены списком опасных монстров Lost Lands и подземелий; обычные сильные монстры и парагоны используют отдельный шанс выпадения.
- Убраны зависимости от XmlSpawner2 и AOS-атрибутов (`Attributes`, `WeaponAttributes`, `IsArtifact`); классификация оружия и бонус к урону переведены на T2A-свойства `BaseWeapon`.
- Обработка смерти подключена через `BaseCreature.OnDeath`, поскольку в T2A отсутствует `EventSink.CreatureDeath`.

## [2026-12-29] — Упрощена активация алтарей KarmaVirtueSystem

### Изменено

- Убрано требование уровня добродетели `Knight` для активации алтарей.
- Алтари активируются персонажами с кармой по модулю не менее `1000` (положительная или отрицательная карма).

## [2026-12-29] — Перенос KarmaVirtueSystem

### Добавлено

- Перенесён мод `KarmaVirtueSystem` в `Scripts/Custom/KarmaVirtueSystem/` для T2A: `KarmaVirtueManager`, `AnkhPendantExtension`, `DungeonShrineInfluence`, `VirtueDungeonModifier`, `BaseShrineBuff`.
- Добавлен предмет `AnkhPendant` с совместимыми свойствами заряда, атрибутами, сопротивлениями и `ItemPower`, а также сохранением в `Saves/Custom/AnkhPendantData.bin` и в сериализации предмета.
- Добавлена совместимая реализация `VirtueHelper`/`VirtueName` поверх `Mobile.Virtues` T2A с запасным расчётом от кармы для активации алтарей.
- Добавлен необязательный конфиг `Config/KarmaVirtue.cfg` для таймеров и множителей мода.

### Интеграция с T2A

- Бонусы алтарей и `AnkhPendant` подключены к T2A-механикам: шанс попадания/защиты и урон оружием в `BaseWeapon`, урон заклинаний в `Spell`, лечение бинтами в `Bandage`, регенерация в `RegenRates`, максимальные HP в `PlayerMobile`, золото в добыче в `BaseCreature`.
- `DungeonShrineInfluence` адаптирован под `Spawner` T2A (`Count`, `MinDelay`, `MaxDelay`) вместо `SpawnObjects`/`MaxCount`.
- Удалены ссылки на Trammel и `AOS`-сопротивления/`ResistanceMod`, отсутствующие в T2A; `ShrineData.IsAvailableOn` работает только с Felucca.

## [2026-12-29] — Bulk Order Deeds для всех ремёсел T2A

### Добавлено

- Полноценная система Bulk Order Deeds для Blacksmith, Tailor, Alchemy, Inscription, Tinkering, Fletching, Carpentry и Cooking.
- Малые и большие заказы для новых профессий: `SmallAlchemyBOD`, `SmallInscriptionBOD`, `SmallTinkerBOD`, `SmallFletchingBOD`, `SmallCarpentryBOD`, `SmallCookingBOD` и соответствующие `Large...BOD`.
- Выдача заказов NPC-ремесленниками (Alchemist, Blacksmith, Bowyer, Carpenter, Cook, Scribe, Tailor, Tinker, Weaponsmith, Weaver), контекстное меню с таймером следующего заказа и отдельные таймеры для каждой профессии.
- Книга Bulk Order Book (`BulkOrderBook`) с фильтрами (включая древесные материалы), продажей через PlayerVendor и рецептом изготовления у писаря.
- Награды для новых профессий, а также восстановленные T2A-награды кузнеца и портного (инструменты, рунные инструменты, горн/наковальня, перчатки шахтёра, добавки и т.п.).
- Поддержка древесных материалов (Oak, Ash, Yew, Heartwood, Bloodwood, Frostwood) в заказах плотника и лучника; в `DefBowFletching` добавлены подресурсы древесины.

### Изменено

- Загрузчик `Data/Bulk Orders/*.cfg` поддерживает формат через запятую, cliloc/hue, псевдонимы T2A-классов и пропускает отсутствующие/незакрафчиваемые предметы.
- Состояние материала и качества созданного предмета фиксируется в `Item.CraftedResource`/`Item.CraftedQuality`; заказы корректно принимают мебель, еду, инструменты, украшения и другие предметы, не имеющие собственных свойств ресурса/качества.
- Механизм объединения предметов с deed поддерживает складываемые предметы и проверку материалов/качества по общим полям предмета.
- Версия сохранения `PlayerMobile` повышена до 29: добавлены `BOBFilter` и таймеры заказов новых профессий с сохранением совместимости со старыми сохранениями.

### Исправлено

- Восстановлено использование `AncientSmithyHammer` при ковке и его совместимость с `BaseTool`.
- Исправлено сохранение/загрузка новых полей `PlayerMobile` (порядок чтения после версии 29).
- Восстановлены удалённые T2A-награды и добавки, необходимые для выдачи наград BOD.

## [2026-12-29] — T2A-only мир и лунные врата

### Добавлено

- Руководство по лунным вратам, фазам лун, расписанию и административным командам в `README.md`.
- T2A-реализация публичных лунных врат в Felucca: кольцо из 8 городов и маршрутизация по фазам лун без gump выбора назначения.
- Фаза `Nowhere` по оригинальному двухчасовому расписанию: при 0 шагах врата не переносят персонажа.
- Команды администратора `[MoonTime`, `[MoonStep <0-7|reset>` и обновлённая `[MoonGen` для генерации только 8 врат T2A в Felucca.
- Недостающие конфигурации Bulk Orders для Alchemy, Carpentry, Cooking, Fletching, Inscription и Tinkering.

### Изменено

- Расчёт фаз лун разделён на `GetFeluccaMoonPhase` (смена каждые 10 UO-минут) и `GetTrammelMoonPhase` (смена каждые 30 UO-минут); разность фаз соответствует оригинальному расписанию врат T2A.
- Spyglass теперь показывает фазы обеих лун — Trammel и Felucca.
- `PublicMoongate` работает только в Felucca, переносит питомцев, сбрасывает бой/режим войны и воспроизводит звук прибытия; клик показывает классическое описание назначения.
- `Config/DataPath.cfg` указывает путь к клиентским данным `/Users/oleg/UOClients/UOAOS`; путь выводится при старте сервера.

### Удалено

- Регистрация карты Trammel в `MapDefinitions.cs`; в мире остались только Felucca и служебная Internal.
- Выбор пункта назначения через `MoongateGump`, врата Trammel и других фасетов, а также лишние списки городов (включая Buccaneer's Den).

### Исправлено

- Оставшиеся обращения к `Map.Trammel` в `Statics.cs`, `SpawnGen.cs` и Staff Runebook безопасно обрабатываются при отсутствии карты Trammel.
- `OnMoveOver` у публичных врат больше не отменяет успешный перенос персонажа и корректно оставляет его на месте в фазе Nowhere.
- Устранены устаревшие ссылки на Trammel в генерации спавнов и командах Nerun's Distro.
- Исправлен телепорт выхода из Britain Sewers в Lost Lands (`NERUN-BritainSewers.cfg`): назначением указана существующая карта Felucca вместо удалённой Trammel, из-за чего `[Createworld` / `[Decorate` больше не падают с `Invalid map name`.
