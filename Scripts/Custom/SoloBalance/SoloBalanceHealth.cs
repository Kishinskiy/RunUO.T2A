using System;
using Server;
using Server.Custom.KarmaVirtueSystem;
using Server.Custom.Seasons;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom
{
    public static class SoloBalanceHealth
    {
        private static RegenRateHandler m_VanillaHitsRegen;
        private static RegenRateHandler m_VanillaManaRegen;

        private static readonly string[] BossTypeNames = new string[]
        {
            "AncientWyrm",
            "WhiteWyrm",
            "Dragon",
            "Balron",
            "Daemon",
            "LichLord",
            "AncientLich",
            "BloodElemental",
            "PoisonElemental",
            "Titan",
            "Cyclops",
            "Efreet",
            "OphidianMatriarch",
            "OphidianArchmage",
            "TerathanMatriarch",
            "TerathanAvenger",
            "IceFiend",
            "EvilMageLord",
            "StoneGargoyle",
            "RottingCorpse",
            "Kraken",
            "SeaSerpent",
            "DeepSeaSerpent",
            "GuardianAvatarBoss",
            "Barracoon",
            "Neira",
            "Semidar",
            "Mephitis",
            "Rikktor",
            "LordOaks",
            "Harrower",
            "Silvani"
        };

        public static bool Enabled
        {
            get { return SoloBalanceConfig.Get("SoloBalance.Enabled", true); }
        }

        public static double MonsterDangerMultiplier
        {
            get { return Math.Max(0.0, SoloBalanceConfig.Get("SoloBalance.MonsterDangerMultiplier", 1.10)); }
        }

        public static double NightUndeadDamageMultiplier
        {
            get
            {
                double value = SoloBalanceConfig.Get("SoloBalance.NightUndeadDamageMultiplier", 1.30);
                return IsValidMultiplier(value) ? value : 1.30;
            }
        }

        public static double NightUndeadDamageTakenMultiplier
        {
            get
            {
                double value = SoloBalanceConfig.Get("SoloBalance.NightUndeadDamageTakenMultiplier", 0.90);
                return IsValidMultiplier(value) ? value : 0.90;
            }
        }

        public static double FullMoonDamageMultiplier
        {
            get
            {
                double value = SoloBalanceConfig.Get("SoloBalance.FullMoonDamageMultiplier", 1.50);
                return IsValidMultiplier(value) ? value : 1.50;
            }
        }

        public static double FullMoonDamageTakenMultiplier
        {
            get
            {
                double value = SoloBalanceConfig.Get("SoloBalance.FullMoonDamageTakenMultiplier", 0.80);
                return IsValidMultiplier(value) ? value : 0.80;
            }
        }

        private static bool IsValidMultiplier(double value)
        {
            return value >= 0.0 && !Double.IsNaN(value) && !Double.IsInfinity(value);
        }

        private static bool IsChampion(BaseCreature bc)
        {
            return bc != null && (bc is BaseChampion || bc.IsChampionSpawn);
        }

        private static double ApplyMonsterDangerMultiplier(BaseCreature bc, double multiplier)
        {
            if (IsChampion(bc))
                return multiplier;

            return multiplier * MonsterDangerMultiplier;
        }

        private static double ApplyDungeonStrengthMultiplier(BaseCreature bc, double multiplier)
        {
            if (bc == null)
                return multiplier;

            return multiplier * KarmaVirtueManager.GetDungeonMonsterStrengthModifier(bc.Region);
        }

        public static bool IsUndead(BaseCreature bc)
        {
            if (bc == null)
                return false;

            SlayerEntry undead = SlayerGroup.GetEntryByName(SlayerName.Silver);
            return undead != null && undead.Slays(bc);
        }

        private static bool IsPlayerSide(Mobile m)
        {
            return m != null && (m.Player || (m is BaseCreature bc && (bc.Controlled || bc.Summoned)));
        }

        private static bool IsNightUndead(BaseCreature bc)
        {
            return IsUndead(bc) && SeasonSystem.IsNight(bc);
        }

        public static bool IsDemon(BaseCreature bc)
        {
            return bc is Daemon
                || bc is Balron
                || bc is Imp
                || bc is IceFiend
                || bc is Succubus
                || bc is Efreet
                || bc is HellHound
                || bc is HellCat
                || bc is PredatorHellCat
                || bc is Gargoyle
                || bc is FireGargoyle
                || bc is StoneGargoyle;
        }

        public static bool IsWolfkin(BaseCreature bc)
        {
            if (bc == null)
                return false;

            for (Type t = bc.GetType(); t != null && t != typeof(BaseCreature); t = t.BaseType)
            {
                if (t.Name.IndexOf("Wolf", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }

            return false;
        }

        private static bool IsFullMoonEmpowered(BaseCreature bc)
        {
            if (bc == null || (!IsDemon(bc) && !IsWolfkin(bc)))
                return false;

            if (!SeasonSystem.IsNight(bc))
                return false;

            return Clock.GetMoonPhase(bc.Map, bc.X) == MoonPhase.FullMoon;
        }

        private static double ApplyNightUndeadDamageMultiplier(BaseCreature bc, double multiplier)
        {
            if (IsNightUndead(bc))
                multiplier *= NightUndeadDamageMultiplier;

            if (IsFullMoonEmpowered(bc))
                multiplier *= FullMoonDamageMultiplier;

            return multiplier;
        }

        // Подключаемся после RegenRates.Configure (у него CallPriority(10)),
        // чтобы обернуть штатные обработчики регенерации, а не перезаписать их.
        [CallPriority(100)]
        public static void Configure()
        {
            if (!Enabled)
                return;

            if (Mobile.HitsRegenRateHandler != (RegenRateHandler)OnHitsRegenRate)
            {
                if (Mobile.HitsRegenRateHandler != null)
                    m_VanillaHitsRegen = Mobile.HitsRegenRateHandler;

                Mobile.HitsRegenRateHandler = OnHitsRegenRate;
            }

            if (Mobile.ManaRegenRateHandler != (RegenRateHandler)OnManaRegenRate)
            {
                if (Mobile.ManaRegenRateHandler != null)
                    m_VanillaManaRegen = Mobile.ManaRegenRateHandler;

                Mobile.ManaRegenRateHandler = OnManaRegenRate;
            }
        }

        private static TimeSpan OnHitsRegenRate(Mobile m)
        {
            TimeSpan original = m_VanillaHitsRegen != null ? m_VanillaHitsRegen(m) : Mobile.DefaultHitsRate;

            return m is BaseCreature bc ? ScaleHitsRegen(bc, original) : original;
        }

        private static TimeSpan OnManaRegenRate(Mobile m)
        {
            TimeSpan original = m_VanillaManaRegen != null ? m_VanillaManaRegen(m) : Mobile.DefaultManaRate;

            return m is BaseCreature bc ? ScaleManaRegen(bc, original) : original;
        }

        // Здоровье
        public static double BossHealthMultiplier
        {
            get { return SoloBalanceConfig.Get("SoloBalance.BossHealthMultiplier", 0.25); }
        }

        public static double ParagonHealthMultiplier
        {
            get { return SoloBalanceConfig.Get("SoloBalance.ParagonHealthMultiplier", 0.40); }
        }

        public static double RegularHealthMultiplier
        {
            get { return SoloBalanceConfig.Get("SoloBalance.RegularHealthMultiplier", 0.60); }
        }

        // Урон
        public static double BossDamageMultiplier
        {
            get { return SoloBalanceConfig.Get("SoloBalance.BossDamageMultiplier", 0.50); }
        }

        public static double ParagonDamageMultiplier
        {
            get { return SoloBalanceConfig.Get("SoloBalance.ParagonDamageMultiplier", 0.65); }
        }

        public static double RegularDamageMultiplier
        {
            get { return SoloBalanceConfig.Get("SoloBalance.RegularDamageMultiplier", 0.80); }
        }

        // Регенерация
        public static double BossRegenMultiplier
        {
            get { return SoloBalanceConfig.Get("SoloBalance.BossRegenMultiplier", 0.20); }
        }

        public static double ParagonRegenMultiplier
        {
            get { return SoloBalanceConfig.Get("SoloBalance.ParagonRegenMultiplier", 0.25); }
        }

        public static double RegularRegenMultiplier
        {
            get { return SoloBalanceConfig.Get("SoloBalance.RegularRegenMultiplier", 0.50); }
        }

        public static bool IsValidTarget(BaseCreature bc)
        {
            if (!Enabled || bc == null || bc.Deleted || bc.Controlled || bc.Summoned || bc.Blessed)
                return false;

            // Мирные NPC, манекены и служебные существа не участвуют в бою
            // и не должны получать урезанные характеристики.
            if (bc is BaseVendor
                || bc is BaseEscortable
                || bc is BaseShieldGuard
                || bc is BaseHire
                || bc is Actor
                || bc is Dummy)
            {
                return false;
            }

            return true;
        }

        public static bool IsBoss(BaseCreature bc, int hitsRef = 0)
        {
            if (bc == null)
                return false;

            // Классификация фиксируется при спавне, чтобы уменьшенное здоровье
            // не переводило босса в разряд обычных существ.
            if (bc.SoloBalanceIsBoss.HasValue)
                return bc.SoloBalanceIsBoss.Value;

            return IsBossCore(bc);
        }

        private static bool IsBossCore(BaseCreature bc)
        {
            if (bc == null)
                return false;

            string typeName = bc.GetType().Name;

            for (int i = 0; i < BossTypeNames.Length; i++)
            {
                if (String.Equals(BossTypeNames[i], typeName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        // Масштабирование характеристик при спавне (здоровье и запас маны)
        public static void ApplySpawnScaling(BaseCreature bc)
        {
            if (bc == null || bc.SoloBalanceScaled || bc.Map == null || bc.Map == Map.Internal || !IsValidTarget(bc))
                return;

            // Ставим флаг сразу, чтобы повторные вызовы (OnMapChange + OnLocationChange + OnBeforeSpawn)
            // не запланировали дублирующие таймеры.
            bc.SoloBalanceScaled = true;

            Timer.DelayCall(TimeSpan.Zero, () =>
            {
                if (bc == null || bc.Deleted || bc.Map == null || bc.Map == Map.Internal || !IsValidTarget(bc))
                {
                    if (bc != null && !bc.Deleted)
                        bc.SoloBalanceScaled = false;

                    return;
                }

                int originalHits = bc.SoloBalanceOriginalHitsMax;
                int originalMana = bc.SoloBalanceOriginalManaMax;

                bc.SoloBalanceBaseHitsMax = originalHits;
                bc.SoloBalanceBaseManaMax = originalMana;
                bc.SoloBalanceIsBoss = IsBossCore(bc);

                int scaledHits = ScaleHits(bc, originalHits);
                int scaledMana = ScaleMana(bc, originalMana);

                bc.ApplySoloBalanceScaledStats(scaledHits, scaledMana);
            });
        }

        // Возврат исходных характеристик при приручении. Вызывается до OnAfterTame,
        // чтобы StatLossAfterTame/ScaleStats не резали уже уменьшенное здоровье.
        public static void RestoreOnTame(BaseCreature bc)
        {
            if (bc == null || !bc.SoloBalanceScaled)
                return;

            // Восстанавливаем один раз, чтобы повторный SetControlMaster
            // (hitching post, повторное приручение) не отменял штрафы приручения.
            if (bc.SoloBalanceBaseHitsMax > 0)
            {
                int currentMax = bc.HitsMax;
                double ratio = currentMax > 0 ? (double)bc.Hits / currentMax : 1.0;
                ratio = Math.Max(0.0, Math.Min(1.0, ratio));

                int original = bc.SoloBalanceBaseHitsMax;
                bc.SoloBalanceBaseHitsMax = 0;
                bc.HitsMaxSeed = original;
                bc.Hits = (int)Math.Round(bc.HitsMax * ratio);
            }

            if (bc.SoloBalanceBaseManaMax > 0)
            {
                int currentMax = bc.ManaMax;
                double ratio = currentMax > 0 ? (double)bc.Mana / currentMax : 1.0;
                ratio = Math.Max(0.0, Math.Min(1.0, ratio));

                int original = bc.SoloBalanceBaseManaMax;
                bc.SoloBalanceBaseManaMax = 0;
                bc.ManaMaxSeed = original;
                bc.Mana = (int)Math.Round(bc.ManaMax * ratio);
            }
        }

        // 1. Масштабирование здоровья при спавне
        public static int ScaleHits(BaseCreature bc, int originalHits)
        {
            if (!IsValidTarget(bc) || originalHits <= 10)
                return originalHits;

            double multiplier = RegularHealthMultiplier;

            if (IsBoss(bc, originalHits))
                multiplier = BossHealthMultiplier;
            else if (bc.IsParagon)
                multiplier = ParagonHealthMultiplier;

            multiplier = ApplyMonsterDangerMultiplier(bc, multiplier);
            multiplier = ApplyDungeonStrengthMultiplier(bc, multiplier);

            return Math.Max(10, (int)Math.Round(originalHits * multiplier));
        }

        // 2. Снижение входящего урона по игроку и его питомцам
        public static void ScaleOutgoingDamage(BaseCreature attacker, Mobile defender, ref int damage)
        {
            if (!IsValidTarget(attacker) || defender == null || damage <= 1)
                return;

            // Применяем только если цель — игрок или его подконтрольный/призванный питомец
            if (!IsPlayerSide(defender))
                return;

            double multiplier = RegularDamageMultiplier;

            if (IsBoss(attacker))
                multiplier = BossDamageMultiplier;
            else if (attacker.IsParagon)
                multiplier = ParagonDamageMultiplier;

            multiplier = ApplyMonsterDangerMultiplier(attacker, multiplier);
            multiplier = ApplyNightUndeadDamageMultiplier(attacker, multiplier);
            multiplier = ApplyDungeonStrengthMultiplier(attacker, multiplier);

            damage = Math.Max(1, (int)Math.Round(damage * multiplier));
        }

        // 2b. Ночное усиление нежити и полнолунное усиление демонов/волков:
        //     они получают меньше урона от игрока и его питомцев
        public static void ScaleIncomingDamage(BaseCreature defender, Mobile attacker, ref int damage)
        {
            if (!IsValidTarget(defender) || attacker == null || damage <= 1)
                return;

            if (!IsPlayerSide(attacker))
                return;

            double multiplier = 1.0;

            if (IsNightUndead(defender))
                multiplier *= NightUndeadDamageTakenMultiplier;

            if (IsFullMoonEmpowered(defender))
                multiplier *= FullMoonDamageTakenMultiplier;

            if (multiplier == 1.0)
                return;

            damage = Math.Max(1, (int)Math.Round(damage * multiplier));
        }

        // 3. Замедление регенерации здоровья (интервал между тиками)
        public static TimeSpan ScaleHitsRegen(BaseCreature bc, TimeSpan originalRate)
        {
            if (!IsValidTarget(bc) || originalRate <= TimeSpan.Zero)
                return originalRate;

            double multiplier = RegularRegenMultiplier;

            if (IsBoss(bc))
                multiplier = BossRegenMultiplier;
            else if (bc.IsParagon)
                multiplier = ParagonRegenMultiplier;

            multiplier = ApplyMonsterDangerMultiplier(bc, multiplier);

            return ScaleRegenDelay(originalRate, multiplier);
        }

        private static TimeSpan ScaleRegenDelay(TimeSpan originalRate, double multiplier)
        {
            if (multiplier <= 0.0)
            {
                // 0.0 в конфиге означает «отключить регенерацию»
                return TimeSpan.FromDays(365.0);
            }

            long ticks = (long)Math.Round(originalRate.Ticks / multiplier);

            return ticks > 0 ? TimeSpan.FromTicks(ticks) : originalRate;
        }

        // Пассивное восстановление здоровья (тики регена и самолечение)
        public static double BossPassiveHealMultiplier
        {
            get { return SoloBalanceConfig.Get("SoloBalance.BossPassiveHealMultiplier", 0.10); }
        }

        public static double ParagonPassiveHealMultiplier
        {
            get { return SoloBalanceConfig.Get("SoloBalance.ParagonPassiveHealMultiplier", 0.25); }
        }

        public static double RegularPassiveHealMultiplier
        {
            get { return SoloBalanceConfig.Get("SoloBalance.RegularPassiveHealMultiplier", 0.50); }
        }

        // 4. Урезание пассивного восстановления здоровья (вызывается в OnHeal)
        public static void ScalePassiveHeal(BaseCreature bc, Mobile healer, ref int amount)
        {
            if (!IsValidTarget(bc) || amount <= 0)
                return;

            // Не режем лечение, если монстра намеренно лечит игрок (например, для прокачки скилла)
            if (healer != null && healer.Player)
                return;

            double multiplier = RegularPassiveHealMultiplier;

            if (IsBoss(bc))
                multiplier = BossPassiveHealMultiplier;
            else if (bc.IsParagon)
                multiplier = ParagonPassiveHealMultiplier;

            multiplier = ApplyMonsterDangerMultiplier(bc, multiplier);

            amount = (int)Math.Round(amount * multiplier);
        }

        // Регенерация маны
        public static double BossManaRegenMultiplier
        {
            get { return SoloBalanceConfig.Get("SoloBalance.BossManaRegenMultiplier", 0.15); }
        }

        public static double ParagonManaRegenMultiplier
        {
            get { return SoloBalanceConfig.Get("SoloBalance.ParagonManaRegenMultiplier", 0.30); }
        }

        public static double RegularManaRegenMultiplier
        {
            get { return SoloBalanceConfig.Get("SoloBalance.RegularManaRegenMultiplier", 0.60); }
        }

        // Запас маны при спавне
        public static double BossManaPoolMultiplier
        {
            get { return SoloBalanceConfig.Get("SoloBalance.BossManaPoolMultiplier", 0.25); }
        }

        public static double ParagonManaPoolMultiplier
        {
            get { return SoloBalanceConfig.Get("SoloBalance.ParagonManaPoolMultiplier", 0.50); }
        }

        public static double RegularManaPoolMultiplier
        {
            get { return SoloBalanceConfig.Get("SoloBalance.RegularManaPoolMultiplier", 0.75); }
        }

        // 5. Замедление регенерации маны (интервал между тиками)
        public static TimeSpan ScaleManaRegen(BaseCreature bc, TimeSpan originalRate)
        {
            if (!IsValidTarget(bc) || originalRate <= TimeSpan.Zero)
                return originalRate;

            double multiplier = RegularManaRegenMultiplier;

            if (IsBoss(bc))
                multiplier = BossManaRegenMultiplier;
            else if (bc.IsParagon)
                multiplier = ParagonManaRegenMultiplier;

            multiplier = ApplyMonsterDangerMultiplier(bc, multiplier);

            return ScaleRegenDelay(originalRate, multiplier);
        }

        // 6. Уменьшение максимального запаса маны при спавне
        public static int ScaleMana(BaseCreature bc, int originalMana)
        {
            if (!IsValidTarget(bc) || originalMana <= 10)
                return originalMana;

            double multiplier = RegularManaPoolMultiplier;

            if (IsBoss(bc))
                multiplier = BossManaPoolMultiplier;
            else if (bc.IsParagon)
                multiplier = ParagonManaPoolMultiplier;

            multiplier = ApplyMonsterDangerMultiplier(bc, multiplier);
            multiplier = ApplyDungeonStrengthMultiplier(bc, multiplier);

            return Math.Max(10, (int)Math.Round(originalMana * multiplier));
        }

        // Динамическое обновление здоровья/маны существ в подземелье при смене
        // состояния алтаря добродетели (свет/тьма/нейтрально).
        public static void RefreshDungeonShrineScaling(BaseCreature bc)
        {
            if (bc == null || bc.Deleted || !IsValidTarget(bc) || !bc.SoloBalanceScaled)
                return;

            int baseHits = bc.SoloBalanceBaseHitsMax;
            int baseMana = bc.SoloBalanceBaseManaMax;

            if (baseHits <= 0 && baseMana <= 0)
                return;

            int oldHitsSeed = bc.HitsMaxSeed;
            int oldManaSeed = bc.ManaMaxSeed;
            int newHitsSeed = baseHits > 0 ? ScaleHits(bc, baseHits) : oldHitsSeed;
            int newManaSeed = baseMana > 0 ? ScaleMana(bc, baseMana) : oldManaSeed;

            if (newHitsSeed == oldHitsSeed && newManaSeed == oldManaSeed)
                return;

            int oldHitsMax = bc.HitsMax;
            int oldManaMax = bc.ManaMax;
            double hitsRatio = oldHitsMax > 0 ? (double)bc.Hits / oldHitsMax : 1.0;
            double manaRatio = oldManaMax > 0 ? (double)bc.Mana / oldManaMax : 1.0;
            hitsRatio = Math.Max(0.0, Math.Min(1.0, hitsRatio));
            manaRatio = Math.Max(0.0, Math.Min(1.0, manaRatio));

            if (baseHits > 0 && newHitsSeed != oldHitsSeed)
            {
                bc.HitsMaxSeed = newHitsSeed;
                int newHits = (int)Math.Round(bc.HitsMax * hitsRatio);
                if (bc.Hits > 0 && newHits < 1)
                    newHits = 1;
                bc.Hits = newHits;
            }

            if (baseMana > 0 && newManaSeed != oldManaSeed)
            {
                bc.ManaMaxSeed = newManaSeed;
                int newMana = (int)Math.Round(bc.ManaMax * manaRatio);
                if (bc.Mana > 0 && newMana < 1)
                    newMana = 1;
                bc.Mana = newMana;
            }
        }
    }
}
