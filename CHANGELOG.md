# Changelog

Все заметные изменения проекта фиксируются в этом файле.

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
