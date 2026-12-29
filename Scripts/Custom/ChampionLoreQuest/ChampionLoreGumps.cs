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
        private readonly Mobile m_From;
        private readonly int m_EntryIndex;

        public ChampionLoreJournalGump(Mobile from)
            : this(from, -1)
        {
        }

        public ChampionLoreJournalGump(Mobile from, int entryIndex)
            : base(70, 45)
        {
            m_From = from;
            m_EntryIndex = entryIndex;

            ChampionLoreProgress progress = ChampionLoreProgressManager.GetProgress(from, true);

            AddPage(0);
            AddBackground(0, 0, 640, 480, 0x1E46);
            AddAlphaRegion(12, 12, 616, 456);

            if (entryIndex < 0 || entryIndex >= ChampionLoreData.Entries.Length)
                BuildOverview(progress);
            else
                BuildEntry(ChampionLoreData.Entries[entryIndex], progress);

            AddButton(290, 438, 0x15E1, 0x15E5, 0, GumpButtonType.Reply, 0);
            AddLabel(325, 440, 0x35, "Закрыть");
        }

        private void BuildOverview(ChampionLoreProgress progress)
        {
            AddHtml(25, 16, 590, 30,
                "<CENTER><BASEFONT COLOR=#FFD700><B>ПОЛЕВОЙ ДНЕВНИК ИСКАТЕЛЯ АЛТАРЕЙ</B></BASEFONT></CENTER>",
                false, false);
            AddImageTiled(25, 52, 590, 2, 0x2424);

            string summary = string.Format(
                "Найдено подсказок: <B>{0}/24</B><br>Расшифровано свитков: <B>{1}/24</B><br>Полных записей собрано: <B>{2}/6</B>",
                progress.TotalClues, progress.TotalFragments, progress.CompletedEntries);

            AddHtml(35, 62, 570, 48, summary, false, false);

            int y = 124;

            for (int i = 0; i < ChampionLoreData.Entries.Length; i++)
            {
                ChampionLoreEntry entry = ChampionLoreData.Entries[i];
                int clues = progress.GetClueCount(entry.Key);
                int fragments = progress.GetFragmentCount(entry.Key);
                bool complete = fragments >= 4;

                int hue = complete ? 0x35 : (clues > 0 ? 0x59 : 0x481);
                string status = complete
                    ? string.Format("Полная запись собрана ({0}/4)", fragments)
                    : string.Format("Подсказок: {0}/4, свитков: {1}/4", clues, fragments);

                AddLabel(45, y, hue, entry.Title);
                AddLabel(320, y, 0x481, status);
                AddButton(570, y + 2, 4005, 4007, 100 + i, GumpButtonType.Reply, 0);
                y += 36;
            }

            string instructions = string.Format(
                "По всей Британии спрятаны 24 тайных места-подсказки. Часть осматривается навыком <B>Forensics</B> (требуется {0:F1}+), часть — <B>Evaluating Intelligence</B> (требуется {0:F1}+).<br>" +
                "Каждая подсказка открывает скрытый лаз в одно из четырёх хранилищ и даёт слово-ключ. Внутри используйте <B>Detect Hidden</B>, чтобы найти спрятанный свиток именно этой подсказки, затем расшифруйте его навыком <B>Evaluating Intelligence</B> (требуется {1:F1}+).<br>" +
                "Для каждого из шести обликов нужно собрать четыре свитка. Команда <B>[ChampionLore</B> открывает дневник.",
                ChampionLoreConfig.ClueRequiredSkill, ChampionLoreConfig.FragmentRequiredEvalInt);

            AddHtml(35, 352, 570, 76, instructions, false, false);
        }

        private void BuildEntry(ChampionLoreEntry entry, ChampionLoreProgress progress)
        {
            AddHtml(25, 16, 590, 34,
                "<CENTER><BASEFONT COLOR=#FFD700><B>" + ChampionLoreHtml.Escape(entry.Title) + "</B></BASEFONT></CENTER>",
                false, false);
            AddImageTiled(25, 54, 590, 2, 0x2424);

            StringBuilder sb = new StringBuilder();

            for (int part = 1; part <= 4; part++)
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
                        sb.Append("<BASEFONT COLOR=#AAAAAA>Ищите скрытый свиток в хранилище «")
                          .Append(ChampionLoreHtml.Escape(room.DisplayName))
                          .Append("» с помощью Detect Hidden (слово-ключ люка: ")
                          .Append(ChampionLoreHtml.Escape(room.Keyword))
                          .Append(").</BASEFONT><br>");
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

        public override void OnResponse(NetState sender, RelayInfo info)
        {
            if (sender == null || sender.Mobile == null)
                return;

            Mobile from = sender.Mobile;

            if (info.ButtonID == 1)
            {
                from.CloseGump(typeof(ChampionLoreJournalGump));
                from.SendGump(new ChampionLoreJournalGump(from));
                from.PlaySound(0x55);
            }
            else if (info.ButtonID >= 100 && info.ButtonID < 100 + ChampionLoreData.Entries.Length)
            {
                from.CloseGump(typeof(ChampionLoreJournalGump));
                from.SendGump(new ChampionLoreJournalGump(from, info.ButtonID - 100));
                from.PlaySound(0x55);
            }
        }
    }
}
