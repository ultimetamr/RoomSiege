using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RoomSiege.Visuals
{
    public enum RoomSiegeLanguage
    {
        English = 0,
        SimplifiedChinese = 1
    }

    /// <summary>
    /// Small runtime localization bridge for the dynamically-built world UI.
    /// English is the first-run default; Chinese is persisted after an explicit switch.
    /// </summary>
    public static class RoomSiegeLocalization
    {
        private const string PreferenceKey = "RoomSiege.Language";
        private const string ExplicitChoicePreferenceKey = "RoomSiege.Language.ExplicitChoice.v2";
        private static readonly Dictionary<string, string> EnglishText = new Dictionary<string, string>
        {
            { "房间防线  /  MR TOWER DEFENSE", "ROOM DEFENSE  /  MR TOWER DEFENSE" },
            { "开始游戏", "Start Game" },
            { "18 选 4 武器    /    5 类入侵者    /    10 波防守", "Choose 4 of 18 weapons    /    5 enemy types    /    10 waves" },
            { "图鉴与排行", "Codex & Leaderboard" },
            { "声音与布局", "Audio & Layout" },
            { "新手教学 / 重新学习", "Tutorial / Learn Again" },
            { "你的房间\n最后一道防线", "Your Room\nYour Last Line of Defense" },
            { "抓取部署  ·  转腕布防  ·  守护核心", "Grab to deploy  ·  Turn to position  ·  Protect the core" },
            { "正在读取房间…", "Reading room…" },
            { "扫描真实房间", "Scan Real Room" },
            { "使用模拟沙盘", "Use Sandbox" },
            { "休闲", "Casual" },
            { "标准", "Standard" },
            { "硬核", "Hard" },
            { "核心：固定位置", "Core: Fixed" },
            { "固定在脚下", "Place at Feet" },
            { "标定出怪口", "Mark Enemy Entrance" },
            { "返回", "Back" },
            { "进入建造", "Enter Build" },
            { "扫描完成后自动准备战场 · 已扫描房间自动恢复 · 可按需调整入口", "Arena ready after scan · Saved rooms restore automatically · Adjust the entrance if needed" },
            { "开始第 1 波", "Start Wave 1" },
            { "暂停菜单", "Pause" },
            { "建造", "Build" },
            { "操作说明", "How to Play" },
            { "本局已结束\n可重新布防，或返回主菜单选择难度", "Run Complete\nRebuild or return to the main menu to change difficulty" },
            { "再来一局", "Play Again" },
            { "返回主菜单", "Main Menu" },
            { "应急冰冻", "Emergency Freeze" },
            { "取消放置", "Cancel Placement" },
            { "射线指向地板 · 扳机 / 捏合确认", "Point at floor · Trigger / Pinch to confirm" },
            { "取消标定", "Cancel Calibration" },
            { "选择本局强化", "Choose a Run Upgrade" },
            { "按在场武器与持续道具生成 · 同类生效 · 本局有效", "Based on deployed weapons and supplies · Same type stacks · This run only" },
            { "强化 0", "Upgrade 0" },
            { "强化 1", "Upgrade 1" },
            { "强化 2", "Upgrade 2" },
            { "本波已清场 · 选一项后准备15秒 · 不消耗道具、不改变武器等级", "Wave cleared · Choose one, then prepare 15s · No item cost or level change" },
            { "新手教学", "Tutorial" },
            { "我知道了 · 返回游戏", "Got it · Back to Game" },
            { "下一页", "Next" },
            { "稍后升级", "Upgrade Later" },
            { "跳过教学", "Skip Tutorial" },
            { "收起", "Collapse" },
            { "调整出怪口（可选）", "Adjust Enemy Entrance (Optional)" },
            { "扫描中 · 请在头显完成", "Scanning · Complete it in the headset" },
            { "核心：跟随玩家 · 点击固定", "Core: Follow Player · Click to Fix" },
            { "核心：固定位置 · 点击跟随", "Core: Fixed Position · Click to Follow" },
            { "请将手柄 / 手势射线移向地板\n避开取消按钮", "Point the controller / hand ray at the floor\nAvoid the cancel button" },
            { "青蓝圆环：可标定入口\n扣扳机 / 捏合确认", "Cyan ring: entrance can be marked\nTrigger / Pinch to confirm" },
            { "关闭", "Close" },
            { "背景音乐", "Music" },
            { "面板位置", "Panel Position" },
            { "部署格叠加", "Grid Overlay" },
            { "核心位置", "Core Position" },
            { "回正", "Reset Position" },
            { "切换显示", "Toggle Display" },
            { "试听：点击 / 四塔 / 号角 / 音乐", "Preview: Click / Four Towers / Horn / Music" },
            { "音量 −", "Volume −" },
            { "音量 +", "Volume +" },
            { "跟随保留已有武器 · 圈内禁建 · 无效地板或断路时保留最后有效位置", "Follow mode keeps existing weapons · No building inside the ring · Last valid position is kept" },
            { "开启", "On" },
            { "跟随玩家", "Follow Player" },
            { "固定位置", "Fixed Position" },
            { "状态：BUILD\n建造阶段占位 · 尚未实现玩法", "State: BUILD\nBuild placeholder · Gameplay not implemented" },
            { "状态：MENU\n选择开始进入 BUILD 占位（快捷键 B）", "State: MENU\nPress Start to enter the BUILD placeholder (shortcut B)" },
            { "召回面板", "Recall Panel" },
            { "敌人入口", "Enemy Entrance" },
            { "守护核心", "Guardian Core" },
            { "生命\n", "HP\n" },
            { "核心生命\n", "Core HP\n" },
            { "金币\n", "Coins\n" },
            { "可用金币", "Available Coins" },
            { "等待有效房间 · 计时冻结", "Waiting for a valid room · Timer paused" },
            { "先部署至少 1 座塔", "Deploy at least one tower first" },
            { "从主菜单开始游戏", "Start the game from the main menu" },
            { "出怪完毕 · 清理剩余敌人", "All enemies spawned · Clear the remaining enemies" },
            { "击杀自动入账 · 清场后结算", "Kills credited automatically · Results after the wave" },
            { "返回战场", "Return to Battle" },
            { "防守目标\n守住核心，完成 10 波入侵", "Objective\nDefend the core through 10 waves" }
            ,{ "机枪", "Machine Gun" }
            ,{ "冰墙", "Frost Wall" }
            ,{ "激光", "Laser" }
            ,{ "陷阱", "Trap" }
            ,{ "特斯拉", "Tesla" }
            ,{ "迫击炮", "Mortar" }
            ,{ "战术信标", "Tactical Beacon" }
            ,{ "棱镜中继", "Prism Relay" }
            ,{ "寒霜发生器", "Cryo Generator" }
            ,{ "蚀甲投射器", "Armor Sunderer" }
            ,{ "电磁压制器", "EMP Disruptor" }
            ,{ "引力井", "Gravity Well" }
            ,{ "磁轨狙击", "Rail Sniper" }
            ,{ "蜂巢霰弹", "Hive Scattergun" }
            ,{ "熔流喷焰", "Magma Flame" }
            ,{ "追踪导弹", "Homing Missile" }
            ,{ "贯星轨道炮", "Railgun" }
            ,{ "环刃哨卫", "Blade Sentinel" }
            ,{ "MG机枪", "Machine Gun" }
            ,{ "Frost冰墙", "Frost Wall" }
            ,{ "Laser激光", "Laser" }
            ,{ "Trap陷阱", "Trap" }
            ,{ "Tesla特斯拉", "Tesla" }
            ,{ "Mortar迫击炮", "Mortar" }
            ,{ "MG 机枪", "MG Machine Gun" }
            ,{ "Frost 冰墙", "Frost Wall" }
            ,{ "Laser 激光", "Laser" }
            ,{ "Trap 陷阱", "Trap" }
            ,{ "Grunt 步兵", "Grunt" }
            ,{ "Runner 跑者", "Runner" }
            ,{ "Tank 重装", "Tank" }
            ,{ "Shielded 护盾", "Shielded" }
            ,{ "Boss 首领", "Boss" }
            ,{ "基础全息", "Default Hologram" }
        };

        private static readonly KeyValuePair<string, string>[] Fragments =
        {
            new KeyValuePair<string, string>("核心生命", "Core HP"),
            new KeyValuePair<string, string>("可用金币", "Available Coins"),
            new KeyValuePair<string, string>("正在读取房间", "Reading room"),
            new KeyValuePair<string, string>("扫描真实房间", "Scan Real Room"),
            new KeyValuePair<string, string>("真实扫描不可用 → 沙盘：", "Real Room Scan unavailable → Sandbox: "),
            new KeyValuePair<string, string>("运行时缺少 Scene Capture 或 Passthrough 扩展。", "Scene Capture or Passthrough extension is missing at runtime."),
            new KeyValuePair<string, string>("沙盘：", "Sandbox: "),
            new KeyValuePair<string, string>("模拟沙盘", "Sandbox"),
            new KeyValuePair<string, string>("沙盘", "Sandbox"),
            new KeyValuePair<string, string>("真实房间", "Real Room"),
            new KeyValuePair<string, string>("房间扫描", "Room Scan"),
            new KeyValuePair<string, string>("房间定位", "Room Tracking"),
            new KeyValuePair<string, string>("出怪口", "enemy entrance"),
            new KeyValuePair<string, string>("敌人入口", "Enemy Entrance"),
            new KeyValuePair<string, string>("敌人来袭", "Enemies Incoming"),
            new KeyValuePair<string, string>("入侵中", "Invasion in Progress"),
            new KeyValuePair<string, string>("入侵倒计时", "Invasion in"),
            new KeyValuePair<string, string>("战役胜利", "Campaign Victory"),
            new KeyValuePair<string, string>("胜利", "Victory"),
            new KeyValuePair<string, string>("防线失守", "Defense Breached"),
            new KeyValuePair<string, string>("失败", "Defeat"),
            new KeyValuePair<string, string>("战役已中止", "Campaign Interrupted"),
            new KeyValuePair<string, string>("战役结算", "Campaign Result"),
            new KeyValuePair<string, string>("战役进度", "Campaign Progress"),
            new KeyValuePair<string, string>("波次进行中", "Wave in Progress"),
            new KeyValuePair<string, string>("布防准备", "Prepare Defenses"),
            new KeyValuePair<string, string>("准备期", "Preparation"),
            new KeyValuePair<string, string>("不限时", "No Time Limit"),
            new KeyValuePair<string, string>("下一波", "Next Wave"),
            new KeyValuePair<string, string>("击杀", "Kills"),
            new KeyValuePair<string, string>("漏怪", "Leaks"),
            new KeyValuePair<string, string>("场上", "Active"),
            new KeyValuePair<string, string>("待出", "Pending"),
            new KeyValuePair<string, string>("总计击杀", "Total Kills"),
            new KeyValuePair<string, string>("可放格", "placeable cells"),
            new KeyValuePair<string, string>("个出怪口", " entrances"),
            new KeyValuePair<string, string>("个可放格", " placeable cells"),
            new KeyValuePair<string, string>("当前：", "Current: "),
            new KeyValuePair<string, string>("休闲", "Casual"),
            new KeyValuePair<string, string>("标准", "Standard"),
            new KeyValuePair<string, string>("硬核", "Hard"),
            new KeyValuePair<string, string>("初始", "Initial"),
            new KeyValuePair<string, string>("模块准备中", "Modules preparing"),
            new KeyValuePair<string, string>("请先标定出怪口", "Mark an entrance first"),
            new KeyValuePair<string, string>("点击", "Click"),
            new KeyValuePair<string, string>("扣扳机", "Trigger"),
            new KeyValuePair<string, string>("捏合", "Pinch"),
            new KeyValuePair<string, string>("射线", "Ray"),
            new KeyValuePair<string, string>("金币", "Coins"),
            new KeyValuePair<string, string>("生命", "HP"),
            new KeyValuePair<string, string>("核心", "Core"),
            new KeyValuePair<string, string>("米/秒", "m/s"),
            new KeyValuePair<string, string>("米", "m"),
            new KeyValuePair<string, string>("暂停", "Paused"),
            new KeyValuePair<string, string>("秒", "s"),
            new KeyValuePair<string, string>("入口", "Entrance"),
            new KeyValuePair<string, string>("已解锁", "Unlocked"),
            new KeyValuePair<string, string>("未解锁", "Locked"),
            new KeyValuePair<string, string>("库存", "Stock"),
            new KeyValuePair<string, string>("购买", "Buy"),
            new KeyValuePair<string, string>("使用", "Use"),
            new KeyValuePair<string, string>("已入库", "Stored"),
            new KeyValuePair<string, string>("冷却中", "Cooling Down"),
            new KeyValuePair<string, string>("返回主菜单", "Main Menu"),
            new KeyValuePair<string, string>("第 ", "Wave ")
            ,new KeyValuePair<string, string>("升级", "Upgrade")
            ,new KeyValuePair<string, string>("升 Lv", "Upgrade Lv")
            ,new KeyValuePair<string, string>("差 ", "Need ")
            ,new KeyValuePair<string, string>("卖出返", "Sell returns")
            ,new KeyValuePair<string, string>("本局强化已生效", "Run upgrade active")
            ,new KeyValuePair<string, string>("冰霜附魔", "Frost Enchantment")
            ,new KeyValuePair<string, string>("持续火力", "Sustained Fire")
            ,new KeyValuePair<string, string>("范围减速", "Area Slow")
            ,new KeyValuePair<string, string>("穿透光束", "Piercing Beam")
            ,new KeyValuePair<string, string>("单次爆发", "Single Burst")
            ,new KeyValuePair<string, string>("作战", "Combat")
            ,new KeyValuePair<string, string>("辅助", "Support")
            ,new KeyValuePair<string, string>("近程", "Close Range")
            ,new KeyValuePair<string, string>("远程", "Long Range")
            ,new KeyValuePair<string, string>("防御武器", "Defense Weapon")
            ,new KeyValuePair<string, string>("MG机枪", "Machine Gun")
            ,new KeyValuePair<string, string>("Frost冰墙", "Frost Wall")
            ,new KeyValuePair<string, string>("Laser激光", "Laser")
            ,new KeyValuePair<string, string>("Trap陷阱", "Trap")
            ,new KeyValuePair<string, string>("Tesla特斯拉", "Tesla")
            ,new KeyValuePair<string, string>("Mortar迫击炮", "Mortar")
            ,new KeyValuePair<string, string>("战术信标", "Tactical Beacon")
            ,new KeyValuePair<string, string>("棱镜中继", "Prism Relay")
            ,new KeyValuePair<string, string>("寒霜发生器", "Cryo Generator")
            ,new KeyValuePair<string, string>("蚀甲投射器", "Armor Sunderer")
            ,new KeyValuePair<string, string>("电磁压制器", "EMP Disruptor")
            ,new KeyValuePair<string, string>("引力井", "Gravity Well")
            ,new KeyValuePair<string, string>("磁轨狙击", "Rail Sniper")
            ,new KeyValuePair<string, string>("蜂巢霰弹", "Hive Scattergun")
            ,new KeyValuePair<string, string>("熔流喷焰", "Magma Flame")
            ,new KeyValuePair<string, string>("追踪导弹", "Homing Missile")
            ,new KeyValuePair<string, string>("贯星轨道炮", "Railgun")
            ,new KeyValuePair<string, string>("环刃哨卫", "Blade Sentinel")
            ,new KeyValuePair<string, string>("、", ", ")
            ,new KeyValuePair<string, string>("，", ", ")
            ,new KeyValuePair<string, string>("。", ". ")
            ,new KeyValuePair<string, string>("：", ": ")
            ,new KeyValuePair<string, string>("；", "; ")
            ,new KeyValuePair<string, string>("或", "or")
        };

        private static readonly KeyValuePair<string, string>[] OrderedFragments = BuildOrderedFragments();

        private static KeyValuePair<string, string>[] BuildOrderedFragments()
        {
            var ordered = new List<KeyValuePair<string, string>>();
            // Exact-match entries must also work as components inside composed
            // HUD strings. Otherwise a mapped full sentence stays Chinese once
            // a wave title, counter, or other line is appended around it.
            ordered.AddRange(EnglishText);
            ordered.AddRange(RoomSiegeProgressionEnglish.ExactMappings);
            ordered.AddRange(RoomSiegeStatusEnglish.ExactMappings);
            ordered.AddRange(RoomSiegeRuntimeEnglish.ExactMappings);
            ordered.AddRange(RoomSiegeStatusEnglish.FragmentMappings);
            ordered.AddRange(RoomSiegeRuntimeEnglish.FragmentMappings);
            ordered.AddRange(Fragments);
            // Prefer complete phrases over short fallback words while keeping
            // the existing catalog precedence for keys of equal length.
            for (int i = 1; i < ordered.Count; i++)
            {
                var current = ordered[i];
                int j = i - 1;
                while (j >= 0 && ordered[j].Key.Length < current.Key.Length)
                {
                    ordered[j + 1] = ordered[j];
                    j--;
                }
                ordered[j + 1] = current;
            }
            return ordered.ToArray();
        }

        private struct Binding
        {
            public string English;
            public string Chinese;
        }

        private static readonly Dictionary<Text, Binding> TextBindings = new Dictionary<Text, Binding>();
        private static readonly Dictionary<TextMesh, Binding> MeshBindings = new Dictionary<TextMesh, Binding>();
        private static bool initialized;
        private static RoomSiegeLanguage current;

        public static event Action LanguageChanged;
        public static RoomSiegeLanguage Current
        {
            get { EnsureInitialized(); return current; }
        }

        public static bool IsEnglish { get { return Current == RoomSiegeLanguage.English; } }
        public static string LanguageButtonLabel { get { return IsEnglish ? "中文" : "English"; } }

        public static void BindLanguageButton(Text text)
        {
            SetText(text, "中文", "English");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            initialized = true;
            // Start this bilingual release in English once, even when an earlier
            // preview left a Chinese preference behind. Preserve later choices.
            if (PlayerPrefs.GetInt(ExplicitChoicePreferenceKey, 0) == 0)
            {
                current = RoomSiegeLanguage.English;
                PlayerPrefs.SetInt(PreferenceKey, (int)current);
                PlayerPrefs.SetInt(ExplicitChoicePreferenceKey, 1);
                PlayerPrefs.Save();
                return;
            }

            current = PlayerPrefs.GetInt(PreferenceKey, (int)RoomSiegeLanguage.English) == (int)RoomSiegeLanguage.SimplifiedChinese
                ? RoomSiegeLanguage.SimplifiedChinese
                : RoomSiegeLanguage.English;
        }

        public static void SetLanguage(RoomSiegeLanguage language)
        {
            EnsureInitialized();
            if (current == language) return;
            current = language;
            PlayerPrefs.SetInt(PreferenceKey, (int)current);
            PlayerPrefs.Save();
            RefreshBindings();
            LanguageChanged?.Invoke();
        }

        public static void ToggleLanguage()
        {
            SetLanguage(IsEnglish ? RoomSiegeLanguage.SimplifiedChinese : RoomSiegeLanguage.English);
        }

        public static string T(string english, string chinese)
        {
            return IsEnglish ? english : chinese;
        }

        public static string Translate(string source)
        {
            if (string.IsNullOrEmpty(source) || !IsEnglish) return source;
            if (EnglishText.TryGetValue(source, out var exact)) return exact;
            if (RoomSiegeProgressionEnglish.TryTranslate(source, out exact)) return exact;
            if (RoomSiegeStatusEnglish.TryTranslate(source, out exact)) return exact;
            if (RoomSiegeRuntimeEnglish.TryTranslate(source, out exact)) return exact;
            if (source.StartsWith("强化 ", StringComparison.Ordinal)) return "Upgrade " + source.Substring(3);

            var value = source;
            for (int i = 0; i < OrderedFragments.Length; i++)
                value = value.Replace(OrderedFragments[i].Key, OrderedFragments[i].Value);
            return value;
        }

        public static void SetText(Text text, string source)
        {
            if (text == null) return;
            SetText(text, Translate(source), source ?? string.Empty);
        }

        public static void SetText(Text text, string english, string chinese)
        {
            if (text == null) return;
            TextBindings[text] = new Binding { English = english ?? string.Empty, Chinese = chinese ?? string.Empty };
            text.text = IsEnglish ? english : chinese;
        }

        public static void SetText(TextMesh text, string source)
        {
            if (text == null) return;
            SetText(text, Translate(source), source ?? string.Empty);
        }

        public static void SetText(TextMesh text, string english, string chinese)
        {
            if (text == null) return;
            MeshBindings[text] = new Binding { English = english ?? string.Empty, Chinese = chinese ?? string.Empty };
            text.text = IsEnglish ? english : chinese;
        }

        private static void EnsureInitialized()
        {
            if (!initialized) Initialize();
        }

        private static void RefreshBindings()
        {
            var deadText = new List<Text>();
            foreach (var pair in TextBindings)
            {
                if (pair.Key == null) deadText.Add(pair.Key);
                else pair.Key.text = IsEnglish ? pair.Value.English : pair.Value.Chinese;
            }
            for (int i = 0; i < deadText.Count; i++) TextBindings.Remove(deadText[i]);

            var deadMeshes = new List<TextMesh>();
            foreach (var pair in MeshBindings)
            {
                if (pair.Key == null) deadMeshes.Add(pair.Key);
                else pair.Key.text = IsEnglish ? pair.Value.English : pair.Value.Chinese;
            }
            for (int i = 0; i < deadMeshes.Count; i++) MeshBindings.Remove(deadMeshes[i]);
        }
    }
}
