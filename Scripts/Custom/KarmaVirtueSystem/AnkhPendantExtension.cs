using System;
using System.Collections.Generic;
using System.IO;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.Services.Virtues;

namespace Server.Custom.KarmaVirtueSystem
{
    [Flags]
    public enum ActivatedShrines
    {
        None = 0x00,
        Honesty = 0x01,
        Compassion = 0x02,
        Valor = 0x04,
        Justice = 0x08,
        Sacrifice = 0x10,
        Honor = 0x20,
        Spirituality = 0x40,
        Humility = 0x80,
        All = Honesty | Compassion | Valor | Justice | Sacrifice | Honor | Spirituality | Humility
    }

    public class AnkhChargeData
    {
        public ActivatedShrines ChargedShrines { get; set; }
        public bool IsAwakened { get; set; }
        public bool IsDarkPath { get; set; }
    }

    public static class AnkhPendantExtension
    {
        private static readonly string _savePath = Path.Combine(Core.BaseDirectory, "Saves/Custom/AnkhPendantData.bin");
        private static readonly Dictionary<Serial, AnkhChargeData> _data = new Dictionary<Serial, AnkhChargeData>();

        public static void Initialize()
        {
            EventSink.WorldSave += e => Save();
            EventSink.Shutdown += e => Save();
            EventSink.ServerStarted += Load;
        }

        public static AnkhChargeData GetData(AnkhPendant pendant)
        {
            if (pendant == null || pendant.Deleted)
                return null;

            if (!_data.TryGetValue(pendant.Serial, out AnkhChargeData state))
            {
                state = new AnkhChargeData();
                _data[pendant.Serial] = state;
            }

            return state;
        }

        public static bool IsAwakened(this AnkhPendant pendant)
        {
            if (pendant == null || pendant.Deleted)
                return false;

            if (_data.TryGetValue(pendant.Serial, out AnkhChargeData state))
                return state.IsAwakened || state.ChargedShrines == ActivatedShrines.All;

            return false;
        }

        public static bool IsDarkPath(this AnkhPendant pendant)
        {
            if (pendant == null || pendant.Deleted)
                return false;

            return _data.TryGetValue(pendant.Serial, out AnkhChargeData state) && state.IsDarkPath;
        }

        public static int GetChargedCount(this AnkhPendant pendant)
        {
            if (pendant == null || pendant.Deleted || !_data.TryGetValue(pendant.Serial, out AnkhChargeData state))
                return 0;

            int count = 0;
            foreach (ActivatedShrines flag in Enum.GetValues(typeof(ActivatedShrines)))
            {
                if (flag != ActivatedShrines.None && flag != ActivatedShrines.All && state.ChargedShrines.HasFlag(flag))
                    count++;
            }
            return count;
        }

        private static ActivatedShrines MapVirtueToFlag(VirtueName virtue)
        {
            switch (virtue)
            {
                case VirtueName.Honesty: return ActivatedShrines.Honesty;
                case VirtueName.Compassion: return ActivatedShrines.Compassion;
                case VirtueName.Valor: return ActivatedShrines.Valor;
                case VirtueName.Justice: return ActivatedShrines.Justice;
                case VirtueName.Sacrifice: return ActivatedShrines.Sacrifice;
                case VirtueName.Honor: return ActivatedShrines.Honor;
                case VirtueName.Spirituality: return ActivatedShrines.Spirituality;
                case VirtueName.Humility: return ActivatedShrines.Humility;
                default: return ActivatedShrines.None;
            }
        }


        private static void ApplyStateToPendant(AnkhPendant pendant, AnkhChargeData state)
        {
            if (pendant == null || pendant.Deleted || state == null)
                return;

            AnkhPendantAttributes attrs = pendant.Attributes;
            AnkhPendantResistances resists = pendant.Resistances;

            attrs.Reset();
            resists.Reset();

            if ((state.ChargedShrines & ActivatedShrines.Valor) != 0)
                attrs.WeaponDamage = state.IsDarkPath ? 15 : 10;
            if ((state.ChargedShrines & ActivatedShrines.Spirituality) != 0)
            {
                attrs.SpellDamage = state.IsDarkPath ? 12 : 8;
                attrs.RegenMana = 2;
            }
            if ((state.ChargedShrines & ActivatedShrines.Honor) != 0)
            {
                attrs.AttackChance = 10;
                attrs.DefendChance = 10;
            }
            if ((state.ChargedShrines & ActivatedShrines.Sacrifice) != 0)
            {
                attrs.BonusHits = 10;
                attrs.RegenHits = 2;
            }
            if ((state.ChargedShrines & ActivatedShrines.Justice) != 0)
            {
                resists.Physical = 5;
                resists.Fire = 5;
                resists.Cold = 5;
                resists.Poison = 5;
                resists.Energy = 5;
            }
            if ((state.ChargedShrines & ActivatedShrines.Honesty) != 0)
            {
                attrs.Luck = 100;
                attrs.LowerManaCost = 8;
            }
            if ((state.ChargedShrines & ActivatedShrines.Compassion) != 0)
            {
                attrs.CastRecovery = 2;
                attrs.CastSpeed = 1;
            }
            if ((state.ChargedShrines & ActivatedShrines.Humility) != 0)
            {
                attrs.BonusStr = 5;
                attrs.BonusDex = 5;
                attrs.BonusInt = 5;
            }

            int chargedCount = 0;
            foreach (ActivatedShrines flag in Enum.GetValues(typeof(ActivatedShrines)))
            {
                if (flag != ActivatedShrines.None && flag != ActivatedShrines.All && (state.ChargedShrines & flag) != 0)
                    chargedCount++;
            }

            if (state.IsAwakened || chargedCount >= 8)
            {
                state.IsAwakened = true;
                attrs.WeaponDamage += 10;
                attrs.SpellDamage += 10;
                attrs.RegenStam += 3;

                if (state.IsDarkPath)
                {
                    pendant.Name = "Оскверненный Анкх Бездны [8/8]";
                    pendant.Hue = 1175;
                }
                else
                {
                    pendant.Name = "Освященный Анкх Аватара [8/8]";
                    pendant.Hue = 1153;
                }
            }
            else if (state.ChargedShrines != ActivatedShrines.None)
            {
                string pathLabel = state.IsDarkPath ? "Тьмы" : "Света";
                pendant.Hue = state.IsDarkPath ? 1175 : 1153;
                pendant.Name = String.Format("Анкх {0} [{1}/8]", pathLabel, chargedCount);
            }

            if (state.IsAwakened || chargedCount >= 8)
                pendant.ItemPower = ItemPower.LegendaryArtifact;
            else if (chargedCount >= 6)
                pendant.ItemPower = ItemPower.MajorArtifact;
            else if (chargedCount >= 4)
                pendant.ItemPower = ItemPower.GreaterArtifact;
            else if (chargedCount >= 2)
                pendant.ItemPower = ItemPower.Major;
            else if (chargedCount == 1)
                pendant.ItemPower = ItemPower.Minor;
            else
                pendant.ItemPower = ItemPower.None;

            pendant.RefreshEquipmentMods();
            pendant.InvalidateProperties();
        }

        public static bool FlipPath(this AnkhPendant pendant)
        {
            if (pendant == null || pendant.Deleted)
                return false;

            AnkhChargeData state = GetData(pendant);

            if (state == null || state.ChargedShrines != ActivatedShrines.All)
                return false;

            state.IsAwakened = true;
            state.IsDarkPath = !state.IsDarkPath;
            ApplyStateToPendant(pendant, state);
            Save();
            return true;
        }

        public static void ChargeFromShrine(this AnkhPendant pendant, Mobile from, VirtueName virtue, bool isDark)
        {
            if (pendant == null || pendant.Deleted || from == null)
                return;

            AnkhChargeData state = GetData(pendant);

            // Если амулет еще ни разу не заряжался — фиксируем выбранный путь навсегда
            if (state.ChargedShrines == ActivatedShrines.None)
            {
                state.IsDarkPath = isDark;
            }
            else if (state.IsDarkPath != isDark)
            {
                // Блокируем зарядку противоположной мантрой
                if (state.IsDarkPath)
                    from.SendMessage(0x22, "Ваш оскверненный Кулон Анкха отвергает светлую мантру! Вы уже избрали путь Тьмы.");
                else
                    from.SendMessage(0x22, "Ваш освященный Кулон Анкха отвергает обратную мантру! Вы уже избрали путь Света.");

                from.PlaySound(0x5C3);
                return;
            }

            ActivatedShrines flag = MapVirtueToFlag(virtue);

            // Если этот алтарь уже был впитан ранее, повторно не начисляем
            if (state.ChargedShrines.HasFlag(flag))
            {
                from.SendMessage(0x3B2, String.Format("Энергия алтаря {0} уже запечатлена в вашем Кулоне Анкха.", virtue));
                return;
            }

            state.ChargedShrines |= flag;

            bool justAwakened = !state.IsAwakened && state.ChargedShrines == ActivatedShrines.All;

            if (justAwakened)
                state.IsAwakened = true;

            ApplyStateToPendant(pendant, state);

            int chargedCount = pendant.GetChargedCount();

            if (justAwakened)
            {
                if (state.IsDarkPath)
                {
                    from.SendMessage(0x22, "Все 8 святилищ осквернены! Ваш кулон переродился в Оскверненный Анкх Бездны!");
                }
                else
                {
                    from.SendMessage(0x5D, "Все 8 святилищ откликнулись! Ваш кулон переродился в Освященный Анкх Аватара!");
                }

                Effects.PlaySound(from.Location, from.Map, 0x5C9);
                from.FixedParticles(0x373A, 10, 15, 5018, EffectLayer.Waist);
            }
            else if (!state.IsAwakened)
            {
                string pathLabel = state.IsDarkPath ? "Тьмы" : "Света";
                from.SendMessage(state.IsDarkPath ? 0x22 : 0x5D, String.Format("Ваш Кулон Анкха впитал энергию алтаря {0} ({1}/8)!", virtue, chargedCount));
            }
        }
        public static void Save()
        {
            GenericWriter writer = null;
            try
            {
                string folder = Path.GetDirectoryName(_savePath);
                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);
                writer = new BinaryFileWriter(_savePath, false);
                List<Serial> toRemove = new List<Serial>();
                foreach (Serial s in _data.Keys)
                {
                    Item item = World.FindItem(s);
                    if (item == null || item.Deleted)
                        toRemove.Add(s);
                }
                foreach (Serial s in toRemove)
                    _data.Remove(s);
                writer.Write(2); // версия увеличена до 2
                writer.Write(_data.Count);
                foreach (var kvp in _data)
                {
                    writer.Write((int)kvp.Key);
                    writer.Write((int)kvp.Value.ChargedShrines);
                    writer.Write(kvp.Value.IsAwakened);
                    writer.Write(kvp.Value.IsDarkPath);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AnkhPendantExtension] Save error: {ex}");
            }
            finally
            {
                if (writer != null)
                    writer.Close();
            }
        }
        public static void Load()
        {
            if (!File.Exists(_savePath) || new FileInfo(_savePath).Length == 0)
                return;
            try
            {
                using (FileStream stream = new FileStream(_savePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (BinaryReader binReader = new BinaryReader(stream))
                {
                    GenericReader reader = new BinaryFileReader(binReader);
                    int version = reader.ReadInt();
                    if (version >= 1)
                    {
                        int count = reader.ReadInt();
                        for (int i = 0; i < count; i++)
                        {
                            Serial serial = (Serial)reader.ReadInt();
                            ActivatedShrines shrines = (ActivatedShrines)reader.ReadInt();
                            bool isAwakened = reader.ReadBool();
                            bool isDarkPath = version >= 2 ? reader.ReadBool() : false;
                            Item item = World.FindItem(serial);
                            if (item is AnkhPendant && !item.Deleted)
                            {
                                AnkhChargeData state = new AnkhChargeData
                                {
                                    ChargedShrines = shrines,
                                    IsAwakened = isAwakened,
                                    IsDarkPath = isDarkPath
                                };

                                _data[serial] = state;
                                ApplyStateToPendant((AnkhPendant)item, state);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AnkhPendantExtension] Load error: {ex}");
            }
        }
    }
}
