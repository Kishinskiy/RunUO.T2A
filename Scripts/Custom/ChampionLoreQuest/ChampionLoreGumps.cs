using System;
using System.Text;
using Server;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.ChampionLore
{
    public static class ChampionLoreHtml
    {
        public static string Escape(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            return text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
        }

        public static string ToHtml(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            string escaped = Escape(text);
            escaped = escaped.Replace("\r\n", "\n").Replace("\r", "\n");
            return escaped.Replace("\n", "<br>");
        }
    }

    public class ChampionLoreTextGump : Gump
    {
        public ChampionLoreTextGump(string title, string text)
            : base(100, 70)
        {
            AddPage(0);
            AddBackground(0, 0, 620, 460, 0x1E46);
            AddAlphaRegion(12, 12, 596, 436);

            AddHtml(25, 20, 570, 35,
                "<CENTER><BASEFONT COLOR=#FFD700><B>" + ChampionLoreHtml.Escape(title) + "</B></BASEFONT></CENTER>",
                false, false);
            AddImageTiled(25, 58, 570, 2, 0x2424);
            AddHtml(25, 70, 570, 320, ChampionLoreHtml.ToHtml(text), false, true);

            AddButton(280, 412, 0x15E1, 0x15E5, 0, GumpButtonType.Reply, 0);
            AddLabel(315, 414, 0x35, "Закрыть");
        }
    }

    /// <summary>
    /// Дневник без использования Gump-страниц: главный экран и карточка облика
    /// переключаются через Reply и пересоздание окна.
    /// </summary>
    public class ChampionLoreJournalGump : Gump
    {
        private const int ViewOverview = 0;
        private const int ViewEntry = 1;
        private const int ViewWanderingList = 2;
        private const int ViewWanderingAltar = 3;
        private const int ViewWanderingFull = 4;

        private readonly int m_View;
        private readonly int m_Index;

        public ChampionLoreJournalGump(Mobile from)
            : this(from, ViewOverview, 0)
        {
        }

        public ChampionLoreJournalGump(Mobile from, int view, int index)
            : base(70, 45)
        {
            m_View = view;
            m_Index = index;

            ChampionLoreProgress progress = ChampionLoreProgressManager.GetProgress(from, true);

            AddPage(0);
            AddBackground(0, 0, 640, 480, 0x1E46);
            AddAlphaRegion(12, 12, 616, 456);

            switch (m_View)
            {
                case ViewEntry:
                    BuildEntry(ChampionLoreData.Entries[Math.Max(0, Math.Min(ChampionLoreData.Entries.Length - 1, m_Index))], progress);
                    break;
                case ViewWanderingList:
                    BuildWanderingList(progress);
                    break;
                case ViewWanderingAltar:
                    BuildWanderingAltar(Math.Max(0, Math.Min(WanderingAltarsData.Altars.Length - 1, m_Index)), progress);
                    break;
                case ViewWanderingFull:
                    BuildWanderingFull();
                    break;
                default:
                    BuildOverview(progress);
                    break;
            }

            AddButton(290, 438, 0x15E1, 0x15E5, 0, GumpButtonType.Reply, 0);
            AddLabel(325, 440, 0x35, "Закрыть");
        }

        private void BuildOverview(ChampionLoreProgress progress)
        {
            AddHtml(25, 16, 590, 30,
                "<CENTER><BASEFONT COLOR=#FFD700><B>ПОЛЕВОЙ ДНЕВНИК ИСКАТЕЛЯ АЛТАРЕЙ</B></BASEFONT></CENTER>",
                false, false);
            AddImageTiled(25, 52, 590, 2, 0x2424);

            int championClues = progress.TotalChampionClues;
            int championFragments = progress.TotalChampionFragments;
            int wanderingClues = progress.WanderingClueCount;
            int wanderingFragments = progress.WanderingFragmentCount;

            string summary = string.Format(
                "Найдено подсказок: <B>{0}/29</B> (постоянные: {1}/18, блуждающие: {2}/11)<br>" +
                "Расшифровано свитков: <B>{3}/29</B> (постоянные: {4}/18, блуждающие: {5}/11)<br>" +
                "Полных записей о шести обликах: <B>{6}/6</B> · Блуждающие алтари: <B>{7}</B>",
                progress.TotalClues, championClues, wanderingClues,
                progress.TotalFragments, championFragments, wanderingFragments,
                progress.CompletedEntries,
                progress.IsWanderingComplete ? "полная запись собрана (11/11)" : string.Format("{0}/11", wanderingFragments));

            AddHtml(35, 60, 570, 48, summary, false, false);

            int y = 112;

            for (int i = 0; i < ChampionLoreData.Entries.Length; i++)
            {
                ChampionLoreEntry entry = ChampionLoreData.Entries[i];
                int clues = progress.GetClueCount(entry.Key);
                int fragments = progress.GetFragmentCount(entry.Key);
                bool complete = fragments >= ChampionLoreData.PartsPerEntry;

                int hue = complete ? 0x35 : (clues > 0 ? 0x59 : 0x481);
                string status = complete
                    ? string.Format("Полная запись ({0}/3)", fragments)
                    : string.Format("Подсказок: {0}/3, свитков: {1}/3", clues, fragments);

                AddLabel(45, y, hue, entry.Title);
                AddLabel(340, y, 0x481, status);
                AddButton(575, y + 2, 4005, 4007, 100 + i, GumpButtonType.Reply, 0);
                y += 30;
            }

            bool wanderingComplete = progress.IsWanderingComplete;
            int wanderingHue = wanderingComplete ? 0x35 : ((wanderingClues > 0 || wanderingFragments > 0) ? 0x59 : 0x481);
            string wanderingStatus = wanderingComplete
                ? "Полная запись (11/11)"
                : string.Format("Подсказок: {0}/11, свитков: {1}/11", wanderingClues, wanderingFragments);

            AddLabel(45, y, wanderingHue, "Блуждающие алтари Земель Потерянных");
            AddLabel(350, y, 0x481, wanderingStatus);
            AddButton(575, y + 2, 4005, 4007, 200, GumpButtonType.Reply, 0);

            string instructions = string.Format(
                "По Британии и Землям Потерянным спрятаны 29 тайных мест: 18 для шести постоянных алтарей и 11 для блуждающих. Часть осматривается навыком <B>Forensics</B> (требуется {0:F1}+), часть — <B>Evaluating Intelligence</B> (требуется {0:F1}+).<br>" +
                "Каждая подсказка открывает скрытый лаз и даёт слово-ключ. Внутри найдите подходящее место у предметов и используйте <B>Detect Hidden</B>, чтобы проявить свиток. Поднимите свиток в рюкзак и дважды щёлкните по нему — запись добавится в дневник.<br>" +
                "Для каждого из шести обликов нужно собрать три свитка. Блуждающие алтари собраны в отдельную главу: 11 подсказок, 11 отдельных мини-подземелий и один алтарь на свиток. Команда <B>[ChampionLore</B> открывает дневник.",
                ChampionLoreConfig.ClueRequiredSkill);

            AddHtml(35, 334, 570, 92, instructions, false, false);
        }

        private void BuildEntry(ChampionLoreEntry entry, ChampionLoreProgress progress)
        {
            AddHtml(25, 16, 590, 34,
                "<CENTER><BASEFONT COLOR=#FFD700><B>" + ChampionLoreHtml.Escape(entry.Title) + "</B></BASEFONT></CENTER>",
                false, false);
            AddImageTiled(25, 54, 590, 2, 0x2424);

            StringBuilder sb = new StringBuilder();

            for (int part = 1; part <= ChampionLoreData.PartsPerEntry; part++)
            {
                ChampionLoreSite site = ChampionLoreData.GetSite(entry.Key, part);
                bool hasClue = site != null && progress.HasClue(site.Key);
                bool hasFragment = progress.HasFragment(entry.Key, part);
                ChampionLoreRoom room = ChampionLoreData.GetRoomForPart(part);

                sb.Append("<BASEFONT COLOR=#FFD700><B>")
                  .Append(ChampionLoreData.GetRomanPart(part))
                  .Append(". ")
                  .Append(ChampionLoreHtml.Escape(entry.GetPartTitle(part)))
                  .Append("</B></BASEFONT><br>");

                if (hasFragment)
                {
                    sb.Append("<BASEFONT COLOR=#99FF99>Свиток найден и расшифрован.</BASEFONT><br>");
                    sb.Append("<BASEFONT COLOR=#E8E0D0>")
                      .Append(ChampionLoreHtml.ToHtml(entry.GetFragmentText(part)))
                      .Append("</BASEFONT><br><br>");
                }
                else if (hasClue && site != null)
                {
                    sb.Append("<BASEFONT COLOR=#FFD700>Подсказка найдена, но свиток ещё не найден.</BASEFONT><br>");
                    if (room != null)
                    {
                        sb.Append("<BASEFONT COLOR=#AAAAAA>В хранилище «")
                          .Append(ChampionLoreHtml.Escape(room.DisplayName))
                          .Append("» найдите место для поиска и используйте Detect Hidden, чтобы проявить свиток (слово-ключ люка: ")
                          .Append(ChampionLoreHtml.Escape(room.Keyword))
                          .Append("). Затем поднимите свиток в рюкзак и дважды щёлкните по нему.</BASEFONT><br>");
                        if (!string.IsNullOrEmpty(room.HiddenCacheHint))
                        {
                            sb.Append("<BASEFONT COLOR=#FFD700>")
                              .Append(ChampionLoreHtml.Escape(room.HiddenCacheHint))
                              .Append("</BASEFONT><br>");
                        }
                    }
                    sb.Append("<BASEFONT COLOR=#E8E0D0>")
                      .Append(ChampionLoreHtml.ToHtml(site.ClueText))
                      .Append("</BASEFONT><br><br>");
                }
                else if (site != null)
                {
                    sb.Append("<BASEFONT COLOR=#FF9999>Подсказка ещё не найдена.</BASEFONT><br>");
                    sb.Append("<BASEFONT COLOR=#E8E0D0>")
                      .Append(ChampionLoreHtml.ToHtml(site.RegionHint))
                      .Append("</BASEFONT><br>");
                    sb.Append("<BASEFONT COLOR=#AAAAAA>Требуется ")
                      .Append(site.Skill == SkillName.EvalInt ? "Evaluating Intelligence" : "Forensics")
                      .Append(" ")
                      .Append(ChampionLoreConfig.ClueRequiredSkill.ToString("F1"))
                      .Append("+.</BASEFONT><br><br>");
                }
            }

            if (progress.IsComplete(entry.Key))
            {
                sb.Append("<BASEFONT COLOR=#66FF66><B>=== ПОЛНАЯ ЗАПИСЬ СОБРАНА ===</B></BASEFONT><br>");
                sb.Append("<BASEFONT COLOR=#E8E0D0>")
                  .Append(ChampionLoreHtml.ToHtml(entry.FullSummary))
                  .Append("</BASEFONT>");
            }

            AddHtml(25, 64, 590, 356, sb.ToString(), false, true);

            AddButton(35, 438, 4014, 4016, 1, GumpButtonType.Reply, 0);
            AddLabel(70, 440, 0x35, "К списку записей");
        }

        private void BuildWanderingList(ChampionLoreProgress progress)
        {
            AddHtml(25, 16, 590, 30,
                "<CENTER><BASEFONT COLOR=#FFD700><B>БЛУЖДАЮЩИЕ АЛТАРИ ЗЕМЕЛЬ ПОТЕРЯННЫХ</B></BASEFONT></CENTER>",
                false, false);
            AddImageTiled(25, 52, 590, 2, 0x2424);

            int clues = progress.WanderingClueCount;
            int fragments = progress.WanderingFragmentCount;

            AddHtml(35, 60, 570, 28,
                string.Format("Найдено подсказок: <B>{0}/11</B> · Расшифровано свитков: <B>{1}/11</B>", clues, fragments),
                false, false);

            int y = 96;

            for (int i = 0; i < WanderingAltarsData.Altars.Length; i++)
            {
                WanderingAltarDefinition def = WanderingAltarsData.Altars[i];
                ChampionLoreSite site = WanderingAltarsData.Sites[i];
                bool hasClue = progress.HasClue(site.Key);
                bool hasFragment = progress.HasFragmentKey(site.Key);

                int hue = hasFragment ? 0x35 : (hasClue ? 0x59 : 0x481);
                string status = hasFragment
                    ? "Свиток найден"
                    : (hasClue ? "Подсказка найдена" : "Не найдено");

                AddLabel(45, y, hue, def.Title);
                AddLabel(350, y, 0x481, status);
                AddButton(575, y + 2, 4005, 4007, 300 + i, GumpButtonType.Reply, 0);
                y += 25;
            }

            if (progress.IsWanderingComplete)
            {
                AddButton(45, 386, 0x15E1, 0x15E5, 298, GumpButtonType.Reply, 0);
                AddLabel(80, 388, 0x35, "Открыть полную запись блуждающих алтарей");
            }
            else
            {
                AddHtml(35, 382, 570, 38,
                    "<BASEFONT COLOR=#AAAAAA>Каждый свиток открывает координаты и приметы только одного блуждающего алтаря. Соберите все 11 свитков, чтобы открыть полную запись.</BASEFONT>",
                    false, false);
            }

            AddButton(35, 438, 4014, 4016, 1, GumpButtonType.Reply, 0);
            AddLabel(70, 440, 0x35, "К списку записей");
        }

        private void BuildWanderingAltar(int index, ChampionLoreProgress progress)
        {
            WanderingAltarDefinition def = WanderingAltarsData.Altars[index];
            ChampionLoreSite site = WanderingAltarsData.Sites[index];
            bool hasClue = progress.HasClue(site.Key);
            bool hasFragment = progress.HasFragmentKey(site.Key);

            AddHtml(25, 16, 590, 34,
                "<CENTER><BASEFONT COLOR=#FFD700><B>" + ChampionLoreHtml.Escape(def.Title) + "</B></BASEFONT></CENTER>",
                false, false);
            AddImageTiled(25, 54, 590, 2, 0x2424);

            StringBuilder sb = new StringBuilder();

            if (hasFragment)
            {
                sb.Append("<BASEFONT COLOR=#99FF99>Свиток найден и расшифрован.</BASEFONT><br>");
                sb.Append("<BASEFONT COLOR=#E8E0D0>")
                  .Append(ChampionLoreHtml.ToHtml(def.FragmentText))
                  .Append("</BASEFONT><br><br>");
            }
            else if (hasClue)
            {
                sb.Append("<BASEFONT COLOR=#FFD700>Подсказка найдена, но свиток ещё не найден.</BASEFONT><br>");
                sb.Append("<BASEFONT COLOR=#AAAAAA>В мини-подземелье «")
                  .Append(ChampionLoreHtml.Escape(def.DungeonName))
                  .Append("» найдите подозрительное место и используйте Detect Hidden, чтобы проявить свиток (слово-ключ люка: ")
                  .Append(ChampionLoreHtml.Escape(def.Keyword))
                  .Append("). Затем поднимите свиток в рюкзак и дважды щёлкните по нему.</BASEFONT><br>");
                sb.Append("<BASEFONT COLOR=#E8E0D0>")
                  .Append(ChampionLoreHtml.ToHtml(site.ClueText))
                  .Append("</BASEFONT><br><br>");
            }
            else
            {
                sb.Append("<BASEFONT COLOR=#FF9999>Подсказка ещё не найдена.</BASEFONT><br>");
                sb.Append("<BASEFONT COLOR=#E8E0D0>")
                  .Append(ChampionLoreHtml.ToHtml(site.RegionHint))
                  .Append("</BASEFONT><br>");
                sb.Append("<BASEFONT COLOR=#AAAAAA>Требуется ")
                  .Append(site.Skill == SkillName.EvalInt ? "Evaluating Intelligence" : "Forensics")
                  .Append(" ")
                  .Append(ChampionLoreConfig.ClueRequiredSkill.ToString("F1"))
                  .Append("+.</BASEFONT><br><br>");
            }

            AddHtml(25, 64, 590, 356, sb.ToString(), false, true);

            AddButton(35, 438, 4014, 4016, 2, GumpButtonType.Reply, 0);
            AddLabel(70, 440, 0x35, "К блуждающим алтарям");
        }

        private void BuildWanderingFull()
        {
            AddHtml(25, 16, 590, 34,
                "<CENTER><BASEFONT COLOR=#FFD700><B>ПОЛНАЯ ЗАПИСЬ: БЛУЖДАЮЩИЕ АЛТАРИ</B></BASEFONT></CENTER>",
                false, false);
            AddImageTiled(25, 54, 590, 2, 0x2424);

            AddHtml(25, 64, 590, 356,
                "<BASEFONT COLOR=#E8E0D0>" + ChampionLoreHtml.ToHtml(WanderingAltarsData.FullSummaryText) + "</BASEFONT>",
                false, true);

            AddButton(35, 438, 4014, 4016, 2, GumpButtonType.Reply, 0);
            AddLabel(70, 440, 0x35, "К блуждающим алтарям");
        }

        public override void OnResponse(NetState sender, RelayInfo info)
        {
            if (sender == null || sender.Mobile == null)
                return;

            Mobile from = sender.Mobile;

            if (info.ButtonID == 0)
                return;

            int view = ViewOverview;
            int index = 0;

            if (info.ButtonID == 1)
            {
                view = ViewOverview;
            }
            else if (info.ButtonID == 2)
            {
                view = ViewWanderingList;
            }
            else if (info.ButtonID == 200)
            {
                view = ViewWanderingList;
            }
            else if (info.ButtonID == 298)
            {
                view = ViewWanderingFull;
            }
            else if (info.ButtonID >= 100 && info.ButtonID < 100 + ChampionLoreData.Entries.Length)
            {
                view = ViewEntry;
                index = info.ButtonID - 100;
            }
            else if (info.ButtonID >= 300 && info.ButtonID < 300 + WanderingAltarsData.Altars.Length)
            {
                view = ViewWanderingAltar;
                index = info.ButtonID - 300;
            }
            else
            {
                return;
            }

            from.CloseGump(typeof(ChampionLoreJournalGump));
            from.SendGump(new ChampionLoreJournalGump(from, view, index));
            from.PlaySound(0x55);
        }
    }
}
