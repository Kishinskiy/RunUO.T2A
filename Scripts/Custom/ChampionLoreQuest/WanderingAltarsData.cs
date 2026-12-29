using System;
using Server;

namespace Server.Custom.ChampionLore
{
    public sealed class WanderingAltarDefinition
    {
        public string Key;
        public string Title;
        public string ShortName;
        public Point3D AltarLocation;
        public Point3D DungeonCenter;
        public string DungeonName;
        public string Keyword;
        public SkillName SiteSkill;
        public int SiteItemID;
        public int SiteHue;
        public string SiteName;
        public Point3D SiteLocation;
        public Point3D TrapDoorLocation;
        public string RegionHint;
        public string SignsText;
        public int Index;

        public string SiteKey
        {
            get { return "wandering_" + Key; }
        }

        public string CacheRoomKey
        {
            get { return "wander_" + Key; }
        }

        public string ExitKey
        {
            get { return "wander_" + Key; }
        }

        public Point3D DungeonAnchor
        {
            get { return new Point3D(DungeonCenter.X, DungeonCenter.Y, -1); }
        }

        public Point3D ArrivalLocation
        {
            get { return new Point3D(DungeonCenter.X - 4, DungeonCenter.Y - 4, 0); }
        }

        public Point3D ExitLocation
        {
            get { return new Point3D(DungeonCenter.X - 4, DungeonCenter.Y - 3, 0); }
        }

        public Point3D CacheLocation
        {
            get { return new Point3D(DungeonCenter.X + 4, DungeonCenter.Y + 4, 0); }
        }

        public string ClueText
        {
            get
            {
                return string.Format(
                    "Вы внимательно осматриваете {0}. Под слоем пыли, мха и времени проступают знаки, оставленные теми, кто первым искал блуждающие алтари Земель Потерянных.\n" +
                    "«Это одна из одиннадцати подсказок о блуждающих алтарях. В тайном мини-подземелье «{1}» спрятан свиток, который укажет координаты и приметы одного из них. Рядом с находкой открылся скрытый лаз; введи слово-ключ {2} и спустись во тьму. Внутри найди подходящее место и используй Detect Hidden, чтобы проявить свиток. Подними его в рюкзак и дважды щёлкни по нему — запись появится в дневнике. Свиток откроется только тому, кто уже нашёл эту улику».\n" +
                    "Знаки обрываются, оставляя лишь направление поиска. Остальные десять подсказок сокрыты в других местах Британии и Земель Потерянных.",
                    SiteName, DungeonName, Keyword);
            }
        }

        public string FragmentText
        {
            get
            {
                return string.Format(
                    "БЛУЖДАЮЩИЙ АЛТАРЬ: {0}.\n" +
                    "Координаты: {1}, {2}, {3}.\n" +
                    "{4}\n" +
                    "Облик этого камня не записан на свитке: при пробуждении мира он выбирает один из пяти аспектов — Нечестивый Ужас, Чумная Орда, Холодная Кровь, Бездна или Паук. Сверь знаки у основания алтаря и произнеси мантру подходящего облика.",
                    Title, AltarLocation.X, AltarLocation.Y, AltarLocation.Z, SignsText);
            }
        }

        public string TrapDoorText
        {
            get
            {
                return "Под старыми плитами скрыт каменный люк с вращающимся замком. По его краю вырезан знак блуждающего алтаря, а в центре темнеет щель для кодового слова.\n" +
                    "Замок ждёт кодовое слово, скрытое в найденной подсказке.";
            }
        }

        public ChampionLoreSite CreateSite()
        {
            return new ChampionLoreSite
            {
                Key = SiteKey,
                EntryKey = null,
                PartIndex = 0,
                WanderingKey = Key,
                Skill = SiteSkill,
                ItemID = SiteItemID,
                Hue = SiteHue,
                Name = SiteName,
                Location = SiteLocation,
                TrapDoorLocation = TrapDoorLocation,
                RegionHint = RegionHint,
                ClueText = ClueText
            };
        }
    }

    public static class WanderingAltarsData
    {
        private static string L(params string[] lines)
        {
            return string.Join("\n", lines);
        }

        private static WanderingAltarDefinition Def(
            string key, string title, string shortName, int altarX, int altarY, int altarZ,
            int dungeonX, int dungeonY, string dungeonName, string keyword,
            SkillName skill, int itemId, string siteName, int siteX, int siteY, int siteZ,
            int doorX, int doorY, int doorZ, string regionHint, string signsText)
        {
            return new WanderingAltarDefinition
            {
                Key = key,
                Title = title,
                ShortName = shortName,
                AltarLocation = new Point3D(altarX, altarY, altarZ),
                DungeonCenter = new Point3D(dungeonX, dungeonY, 0),
                DungeonName = dungeonName,
                Keyword = keyword,
                SiteSkill = skill,
                SiteItemID = itemId,
                SiteHue = 0,
                SiteName = siteName,
                SiteLocation = new Point3D(siteX, siteY, siteZ),
                TrapDoorLocation = new Point3D(doorX, doorY, doorZ),
                RegionHint = regionHint,
                SignsText = signsText
            };
        }

        public static readonly WanderingAltarDefinition[] Altars = BuildAltars();

        public static readonly ChampionLoreSite[] Sites = BuildSites();

        private static WanderingAltarDefinition[] BuildAltars()
        {
            WanderingAltarDefinition[] altars = new WanderingAltarDefinition[]
            {
                Def("desert", "Пустыня (Desert)", "Пустыня", 5636, 2916, 37,
                    6744, 3504, "Пустынный склеп", "arena",
                    SkillName.EvalInt, 0x0C14, "пыльный стеллаж в Бухте Контрабандистов", 2720, 2110, 0, 2720, 2109, 0,
                    "Бухта Контрабандистов: старый книжный стеллаж в одном из тёмных складов.",
                    "Приметы: красные дюны, обломки древних колонн и кости, побелевшие на солнце. Алтарь стоит среди песка, там, где ветер стирает следы."),

                Def("tortoise", "Черепаха (Tortoise)", "Черепаха", 5724, 3991, 42,
                    6764, 3504, "Черепаший склеп", "testudo",
                    SkillName.Forensics, 0x0E43, "старый ларец в Миносе", 2464, 423, 15, 2465, 423, 15,
                    "Минос, старые мастерские: ларец, покрытый каменной крошкой.",
                    "Приметы: каменная гряда в форме панциря, сухая трава и выветренные черепа. Алтарь сложен из грубых плит, поросших лишайником."),

                Def("ice_west", "Западный Лёд (Ice West)", "Западный Лёд", 5511, 2360, 40,
                    6784, 3504, "Стылый склеп", "glacies",
                    SkillName.EvalInt, 0x1165, "треснувшая плита на Британском кладбище", 1378, 1445, 10, 1369, 1465, 10,
                    "Старое кладбище к югу от Британии: плита, от которой веет неестественным холодом.",
                    "Приметы: северный склон ледяного плато, трещины во льду и синие натёки. У камня всегда лежит иней, даже когда вокруг тает снег."),

                Def("oasis", "Оазис (Oasis)", "Оазис", 5549, 2640, 15,
                    6804, 3504, "Склеп Оазиса", "fons",
                    SkillName.Forensics, 0x1166, "потрескавшийся камень у дороги в Эмпат-Аббатство", 619, 835, 0, 620, 835, 0,
                    "Лес у Эмпат-Аббатства: придорожный камень, увитый сухими побегами.",
                    "Приметы: пальмы, тёмная вода и тёплый песок. Алтарь стоит в тени у источника, куда сходятся звериные тропы."),

                Def("terra_sanctum", "Терра Санктум (Terra Sanctum)", "Терра Санктум", 6035, 2944, 52,
                    6744, 3524, "Священный склеп", "sanctum",
                    SkillName.EvalInt, 0x0FEF, "старый бестиарий в Маджинции", 3735, 2200, 20, 3735, 2199, 20,
                    "Маджинция, разрушенная библиотека: бестиарий с описаниями древних земель.",
                    "Приметы: белые руины на холме, колонны без крыш и статуи со стёртыми лицами. Алтарь окружён каменным кругом и тишиной."),

                Def("marble", "Мрамор (Marble)", "Мрамор", 5267, 3171, 104,
                    6764, 3524, "Мраморный склеп", "marmor",
                    SkillName.Forensics, 0x1180, "обугленное надгробие на кладбище Мунглоу", 4545, 1316, 8, 4550, 1306, 8,
                    "Кладбище на острове Мунглоу: надгробие у старой ограды, на котором проступают белые прожилки.",
                    "Приметы: светлые мраморные плиты, обломки статуй и ступени, уходящие в камень. На алтаре видны прожилки, похожие на вены."),

                Def("hoppers_bog", "Топь Хоппера (Hopper's Bog)", "Топь Хоппера", 5954, 3475, 25,
                    6784, 3524, "Топкий склеп", "palus",
                    SkillName.Forensics, 0x0E43, "заплесневелый ларец на складе Веспера", 2982, 818, 0, 2982, 817, 0,
                    "Веспер, прибрежные склады: ларец, из которого пахнет сыростью и гнилым зерном.",
                    "Приметы: гнилая топь, кочки, туман над чёрной водой и редкие огни болотных духов. Алтарь стоит на островке среди трясины."),

                Def("khaldun", "Халдун (Khaldun)", "Халдун", 5982, 3882, 20,
                    6804, 3524, "Склеп Халдуна", "tenebris",
                    SkillName.EvalInt, 0x0FEF, "древняя книга у входа в Халдун", 6009, 3775, 19, 6010, 3775, 19,
                    "Земли Потерянных, вход в Халдун: истлевшая книга, оплетённая тонкими нитями.",
                    "Приметы: тёмные своды и узкие ходы под песками, запах древней пыли и склепов. Алтарь спрятан в боковой галерее, за печатями."),

                Def("ice_east", "Восточный Лёд (Ice East)", "Восточный Лёд", 6038, 2400, 46,
                    6744, 3544, "Ледяной склеп", "frigus",
                    SkillName.Forensics, 4477, "покрытое паутиной надгробие на кладбище Веспера", 2747, 882, 0, 2762, 848, 0,
                    "Кладбище у болот Веспера: одно из надгробий густо оплетено паутиной.",
                    "Приметы: восточные ледники, стена голубого льда и вой ветра в ущелье. Алтарь вмёрз в камень у обрыва; подойти можно только по узкой тропе."),

                Def("damwin", "Дамвин (Damwin)", "Дамвин", 5281, 3368, 51,
                    6764, 3544, "Склеп Дамвина", "damwin",
                    SkillName.Forensics, 0x1180, "замшелое надгробие в Британском парке", 1606, 1605, 24, 1615, 1636, 35,
                    "Британия, старый парк к востоку от города: замшелое надгробие под вековым деревом.",
                    "Приметы: заброшенные шахты и каменные нагромождения, ржавые кирки и следы старого лагеря. Алтарь стоит в тени скалы, куда не доходит солнце."),

                Def("city_of_death", "Город Мёртвых (City of Death)", "Город Мёртвых", 5207, 3637, 20,
                    6784, 3544, "Склеп Города Мёртвых", "mortis",
                    SkillName.EvalInt, 0x1166, "рунный камень на старой дороге к Деспису", 1302, 1064, 0, 1303, 1064, 0,
                    "Старая дорога к Деспису: рунный камень с выбитыми именами мёртвых.",
                    "Приметы: мёртвый город за высокими стенами, пустые дома и кости на мостовых. Алтарь находится на центральной площади под почерневшими воротами.")
            };

            for (int i = 0; i < altars.Length; i++)
                altars[i].Index = i;

            return altars;
        }

        private static ChampionLoreSite[] BuildSites()
        {
            ChampionLoreSite[] sites = new ChampionLoreSite[Altars.Length];

            for (int i = 0; i < Altars.Length; i++)
                sites[i] = Altars[i].CreateSite();

            return sites;
        }

        public static WanderingAltarDefinition Get(string key)
        {
            if (string.IsNullOrEmpty(key))
                return null;

            for (int i = 0; i < Altars.Length; i++)
            {
                WanderingAltarDefinition def = Altars[i];

                if (string.Equals(def.Key, key, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(def.SiteKey, key, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(def.CacheRoomKey, key, StringComparison.OrdinalIgnoreCase))
                    return def;
            }

            return null;
        }

        public static WanderingAltarDefinition GetByIndex(int index)
        {
            if (index < 0 || index >= Altars.Length)
                return null;

            return Altars[index];
        }

        public static ChampionLoreSite GetSite(string siteKey)
        {
            if (string.IsNullOrEmpty(siteKey))
                return null;

            for (int i = 0; i < Sites.Length; i++)
            {
                if (string.Equals(Sites[i].Key, siteKey, StringComparison.OrdinalIgnoreCase))
                    return Sites[i];
            }

            return null;
        }

        public static bool IsValidSiteKey(string key)
        {
            return GetSite(key) != null;
        }

        public static string GetFragmentKey(string altarKey)
        {
            WanderingAltarDefinition def = Get(altarKey);

            if (def == null)
                return string.Empty;

            return def.SiteKey;
        }

        public static string FullSummaryText
        {
            get
            {
                string text = L(
                    "ПОЛНАЯ ЗАПИСЬ: БЛУЖДАЮЩИЕ АЛТАРИ ЗЕМЕЛЬ ПОТЕРЯННЫХ",
                    "В Землях Потерянных (Lost Lands) стоят двенадцать древних алтарей. Одиннадцать из них при пробуждении мира выбирают один из пяти обликов — Нечестивый Ужас, Чумная Орда, Холодная Кровь, Бездна или Паук; двенадцатый, у Дикого леса, навсегда отдан Лесному Владыке.",
                    "Каждый из одиннадцати блуждающих камней хранит один и тот же выбор пяти аспектов. Сверяй знаки у подножия алтаря и произноси мантру подходящего облика.",
                    "");

                for (int i = 0; i < Altars.Length; i++)
                {
                    WanderingAltarDefinition def = Altars[i];
                    text += string.Format("• {0} — {1}, {2}, {3}.\n  {4}\n",
                        def.Title, def.AltarLocation.X, def.AltarLocation.Y, def.AltarLocation.Z, def.SignsText);
                }

                return text.TrimEnd();
            }
        }
    }
}
