namespace HomunculusManager.Models;

internal enum SettingKind { Toggle, Choice, Number }

internal sealed record SettingDefinition(
    string Key, string Name, string Description, string Section, SettingKind Kind,
    int Min, int Max, string ProfileGroup, string? Parent = null,
    string Unit = "", params string[] Choices)
{
    internal bool IsBoolean => Key == "DanceEnabled";
    // Stored as exclude flags (1 = do not attack); the switch reads 'on = attack', so it shows the opposite of the value.
    internal bool Inverted => Key is "players" or "homunculus" or "mercenary";
    internal bool AppliesTo(string type) => (type is "eira" or "bayeri" or "sera" or "dieter" or "eleanor") ? Key != "PlayerASPD" : (Key != "ASPD" &&
        (Key != "SkillThrottleMs" || type is "lif" or "Vanilmirth"));
    // HomCfg.lua turns dancing on for config blocks without DanceEnabled.
    internal int? MissingValue => Key == "DanceEnabled" ? 1 : Key == "SkillOnlyMode" || Key == "DanceAlternate" ? 0 : null;
    internal bool InLegacyProfile => LegacyProfileKeys.Contains(Key);
    internal int Scale => Key == "DancePhase" ? 100 : 1;
    // Lua keeps milliseconds; fields shown in seconds convert on display and input.
    internal int UiScale => Scale * (Unit == "秒" ? 1000 : 1);
    private static readonly HashSet<string> LegacyProfileKeys = ["AttackMonstersEnabled", "CooperativeMode", "ContinuousAttackMode", "AutoCounterAttack", "FollowMode", "SentryMode", "players", "friends", "homunculus", "plants", "emperium", "priorityTargets", "smartAttackOrder", "RadiusAggr", "FollowDis", "SentryRadius", "PlayerASPD", "AttackTimeoutMs", "AltT_ToggleMode", "SkillMinSP"];
    internal string DisplayValue(int value) => Kind == SettingKind.Number
        ? $"{value / (double)UiScale:0.###}{(Unit.Length == 0 ? "" : " " + Unit)}"
        : value >= 0 && value < Choices.Length ? Choices[value] : value.ToString();
}

internal static class SettingsCatalog
{
    internal static readonly (string Key, string Name, string ShortName)[] Types =
    [
        ("lif", "麗芙(少女)", "麗芙(少女)"),
        ("amistr", "阿密斯特爾(綿羊)", "阿密斯特爾(綿羊)"),
        ("filir", "飛里樂(小鳥)", "飛里樂(小鳥)"),
        ("Vanilmirth", "巴尼米樂斯(果凍)", "巴尼米樂斯(果凍)"),
        ("eira", "艾拉(妖精)", "艾拉(妖精)"),
        ("bayeri", "巴耶里(獨角獸)", "巴耶里(獨角獸)"),
        ("sera", "莎拉(蜜蜂)", "莎拉(蜜蜂)"),
        ("dieter", "迪特爾(燒瓶)", "迪特爾(燒瓶)"),
        ("eleanor", "艾蕾諾亞(野貓)", "艾蕾諾亞(野貓)")
    ];

    internal static readonly SettingDefinition[] All =
    [
        new("AttackMonstersEnabled", "攻擊一般怪物", "關閉後不主動打怪，只會反擊或打主人指定的目標。", "戰鬥行為", SettingKind.Toggle, 0, 1, "exclude", Choices: ["關閉", "允許"]),
        new("CooperativeMode", "協同作戰模式", "決定牠要打哪些怪。被動：只打正在攻擊你或牠的怪；主動：看到怪就打（練功用這個）；鎖定主人目標：只打你正在打的那隻；內掛鎖定：你有目標就跟著打，沒有時跟主動一樣。", "戰鬥行為", SettingKind.Choice, 0, 3, "combat", Choices: ["被動", "主動", "鎖定主人目標", "內掛鎖定"]),
        new("ContinuousAttackMode", "連續戰鬥模式", "標準：離主人超過 9 格就返回，打完先回主人；連續：超過 13 格才返回；激進：不強制返回。", "戰鬥行為", SettingKind.Choice, 0, 2, "combat", Choices: ["標準", "連續戰鬥", "激進"]),
        new("AutoCounterAttack", "自動反擊", "怪物或玩家攻擊主人或生命體時反擊，不受排除與協同模式限制。", "戰鬥行為", SettingKind.Toggle, 0, 1, "combat", Choices: ["關閉", "開啟"]),
        new("FollowMode", "跟隨模式", "一般跟隨：會離開你去追怪。站在主人腳下：黏在你腳邊不追怪，只打已經碰得到或在你身邊 3 格內的怪，適合怕牠亂跑引怪時用。", "移動與跟隨", SettingKind.Choice, 0, 2, "combat", Choices: ["一般跟隨", "站在主人腳下", "站在主人腳下"]),
        new("SentryMode", "哨戒模式", "開啟後 Alt+右鍵點地面設為哨兵點，守在那裡攻擊哨戒半徑內的敵人；Alt+T 取消。", "戰鬥行為", SettingKind.Toggle, 0, 1, "combat", Choices: ["關閉", "開啟"]),

        new("players", "攻擊玩家", "開：會打其他玩家（城戰用）。關：完全不打玩家（平常練功用）。好友名單裡的人不管開關都不會打，除非下面「不打好友」關掉。", "攻擊目標與優先權", SettingKind.Toggle, 0, 1, "exclude", "AttackAllExclude", Choices: ["打玩家", "不打玩家"]),
        new("friends", "不打好友", "開：好友名單裡的人絕對不打，被他們打到也不反擊。關：好友也會被當成目標。建議一直開著。", "攻擊目標與優先權", SettingKind.Toggle, 0, 1, "exclude", "AttackAllExclude", Choices: ["會打好友", "不打好友"]),
        new("homunculus", "攻擊別人的生命體", "開：會打別人的生命體（城戰用，注意好友的生命體也會被打）。關：不打任何別人的生命體。", "攻擊目標與優先權", SettingKind.Toggle, 0, 1, "exclude", "AttackAllExclude", Choices: ["打生命體", "不打生命體"]),
        new("plants", "植物處理", "攻擊植物：連植物、菇類都打。排除植物：全部不打。排除苗娃：只有苗娃不打，其他植物照打。", "攻擊目標與優先權", SettingKind.Choice, 0, 2, "exclude", "AttackAllExclude", Choices: ["攻擊植物", "排除植物", "排除苗娃"]),
        new("emperium", "華麗金屬", "城戰的華麗金屬。不攻擊：完全不打；最高優先：看到就優先打。", "攻擊目標與優先權", SettingKind.Choice, 0, 1, "exclude", "AttackAllExclude", Choices: ["不攻擊", "最高優先"]),
        new("priorityTargets", "副本特殊目標", "使用優先權重：副本裡特定的怪（清單在 HomCfg.lua）會優先打。不需要就關閉。", "攻擊目標與優先權", SettingKind.Choice, 0, 1, "exclude", "AttackAllExclude", Choices: ["使用優先權重", "關閉"]),
        new("smartAttackOrder", "智慧攻擊順序", "開啟後依 SmartAttackPriorityOrder 清單的順序挑怪，越前面越先打。沒有特別需求維持關閉。", "攻擊目標與優先權", SettingKind.Toggle, 0, 1, "exclude", "AttackAllExclude", Choices: ["關閉", "開啟"]),

        new("RadiusAggr", "索敵半徑", "離你多遠以內的怪會被當成目標。越大越會跑遠去打怪；練功建議 10～14 格，想讓牠待在身邊就調小。", "攻擊目標與優先權", SettingKind.Number, 0, 100, "parameters", Unit: "格"),
        new("FollowDis", "跟隨距離", "沒在打怪時，牠跟你保持幾格距離。1～3 格最常用；太大會落後，太小在人多時容易卡位。", "移動與跟隨", SettingKind.Number, 0, 30, "parameters", Unit: "格"),
        new("SentryRadius", "哨戒半徑", "哨兵點周圍的搜尋與追擊範圍。", "移動與跟隨", SettingKind.Number, 0, 100, "parameters", Unit: "格"),
        new("PlayerASPD", "攻速 ASPD", "填生命體狀態視窗上的攻速。AI 依這個決定多久送一次攻擊；填太高會狂送攻擊指令，填太低會打得比較慢。", "移動與跟隨", SettingKind.Number, 1, 193, "parameters", Unit: "ASPD"),
        new("AttackTimeoutMs", "攻擊逾時", "追一隻怪時，距離一直沒拉近超過這個時間就放棄，改打別隻。太小會放棄跑得快的怪，太大會在打不到的怪身上浪費時間。建議 3000～5000。", "戰鬥行為", SettingKind.Number, 0, 60000, "parameters", Unit: "毫秒"),
        new("AltT_ToggleMode", "Alt+T 切換模式", "連按兩下 Alt+T 時切換到的協同作戰模式；選「待命」可快速切成完全不主動攻擊（怪物與玩家都不打，Alt+右鍵指定仍可攻擊），再按兩下切回；選「不切換」就停用這個快捷鍵。", "戰鬥行為", SettingKind.Choice, 0, 5, "parameters", Choices: ["被動", "主動", "鎖定主人目標", "內掛鎖定", "不切換", "待命"]),
        new("SkillMinSP", "技能最低 SP", "SP 低於這個值就不自動放技能，留 SP 給補血或重要技能；0 表示不限制。", "技能管理", SettingKind.Number, 0, 100000, "parameters", Unit: "SP")
        ,new("MoveDelay", "移動延遲", "兩次移動指令至少隔多久，也決定跳舞每一跳的間隔。越小跳越快但送出越多封包、越容易斷線。實測 Sera 200 和 150 一樣快，建議 200。", "移動與跟隨", SettingKind.Number, 0, 60000, "parameters", Unit: "毫秒")
        ,new("AutoReturnDelay", "自動返回延遲", "Alt+右鍵移動到定點後，等多久自動回到主人身邊；0 表示不自動返回。", "移動與跟隨", SettingKind.Number, 0, 60000, "parameters", Unit: "毫秒")
        ,new("DanceMinSP", "走位最低 SP", "SP 低於這個值就停止跳舞、改成站著打，0 表示不限制。", "移動與跟隨", SettingKind.Number, 0, 100000, "parameters", Unit: "SP")
        ,new("DanceActivationDelay", "走位啟動延遲", "換地圖或瞬移後，等多久才開始跳舞，避免剛進地圖就大量送封包被斷線。程式最少會等 3 秒。", "移動與跟隨", SettingKind.Number, 0, 60000, "parameters", Unit: "毫秒")
        ,new("DanceCombatDelay", "走位戰鬥延遲", "貼到怪旁邊後，等多久才開始跳。太小會在剛走到時就亂跳；建議 100～400。", "移動與跟隨", SettingKind.Number, 0, 60000, "parameters", Unit: "毫秒")
        ,new("MVPMode", "MVP 模式", "開啟時畫面上的 MVP 怪最優先攻擊並鎖定；MVP 種類清單在 HomCfg.lua 的 MVPTargets。", "戰鬥行為", SettingKind.Toggle, 0, 1, "combat", Choices: ["關閉", "開啟"])
        ,new("SkillMode", "技能使用方式", "1 正常；2 僅玩家；3 不用技能。", "技能管理", SettingKind.Choice, 1, 3, "combat", Choices: ["", "正常", "只對玩家", "停用"])
        ,new("AutoBlacklist", "自動黑名單", "玩家攻擊主人或生命體時自動加入黑名單（最多 10 筆）。", "黑白名單", SettingKind.Toggle, 0, 1, "combat", Choices: ["關閉", "開啟"])
        ,new("BlacklistPriority", "黑名單優先", "黑名單上的玩家或怪物種類優先攻擊。", "黑白名單", SettingKind.Toggle, 0, 1, "combat", Choices: ["關閉", "開啟"])
        ,new("BlacklistOnly", "僅攻擊黑名單", "只攻擊黑名單上的對象（反擊不受限）。", "黑白名單", SettingKind.Toggle, 0, 1, "combat", Choices: ["關閉", "開啟"])
        ,new("mercenary", "攻擊別人的傭兵", "開：會打別人的傭兵。關：不打別人的傭兵。", "攻擊目標與優先權", SettingKind.Toggle, 0, 1, "exclude", "AttackAllExclude", Choices: ["打傭兵", "不打傭兵"])
        ,new("ALT_RightClick_Move", "Alt 右鍵移動", "開啟後 Alt+右鍵點地面，生命體會走過去待著（開哨戒模式時則設為哨兵點）。", "進階設定", SettingKind.Toggle, 0, 1, "hotkeys", "HotkeySettings", Choices: ["關閉", "開啟"])
        ,new("ALT_RightClick_FirstPoint", "框選加朋友", "Alt+右鍵點第一個角、Alt+Shift+右鍵點第二個角，把範圍內的玩家加為朋友。", "進階設定", SettingKind.Toggle, 0, 1, "hotkeys", "HotkeySettings", Choices: ["關閉", "開啟"])
        ,new("ALT_SHIFT_FullView_FirstPoint", "全視野加朋友", "Alt+Shift+右鍵在空地點一下，把畫面內所有玩家加為朋友。", "進階設定", SettingKind.Toggle, 0, 1, "hotkeys", "HotkeySettings", Choices: ["關閉", "開啟"])
        ,new("ALT_SHIFT_SingleAdd", "單一加入好友", "開啟後 Alt+Shift+右鍵點一個玩家，把他加入好友名單（生命體要叫出來）。", "進階設定", SettingKind.Toggle, 0, 1, "hotkeys", "HotkeySettings", Choices: ["關閉", "開啟"])
        ,new("ALT_SHIFT_CounterAttack", "反擊快捷鍵", "開啟後 Alt+Shift+右鍵點你自己的角色，可以切換「自動反擊」開或關。", "進階設定", SettingKind.Toggle, 0, 1, "hotkeys", "HotkeySettings", Choices: ["關閉", "開啟"])
        ,new("StuckDetectionEnabled", "卡住偵測", "開啟後，牠一直送出移動但位置沒變時，會試著繞開，最後放棄那個目標。建議開啟。", "移動與跟隨", SettingKind.Toggle, 0, 1, "parameters", Choices: ["關閉", "開啟"])
        ,new("StuckTimeoutMs", "卡住逾時", "卡住多久就放棄目標、改打別隻。太小會在剛瞬移或繞路時就放棄；建議 3000～5000。", "移動與跟隨", SettingKind.Number, 0, 120000, "parameters", Unit: "毫秒")
        ,new("StuckEarlyWarningTime", "卡住預警", "卡住多久開始試著脫困（往旁邊走一步或回主人身邊）。要比卡住逾時小，建議 1000～2500。", "移動與跟隨", SettingKind.Number, 0, 120000, "parameters", Unit: "毫秒")
        ,new("StuckRecoveryAttemptInterval", "脫困間隔", "脫困時每隔多久試一次。建議 1000。", "移動與跟隨", SettingKind.Number, 0, 120000, "parameters", Unit: "毫秒")
        ,new("StuckRecoveryMode", "脫困模式", "卡住時怎麼脫困。隨機移動：往附近隨便走一步；返回主人：先走回你身邊。", "移動與跟隨", SettingKind.Choice, 0, 1, "parameters", Choices: ["隨機移動", "返回主人"])
        ,new("ActiveModeRefreshInterval", "主動刷新間隔", "主動和內掛模式多久重新找一次目標。越小反應越快但比較吃電腦資源；0 表示用預設。", "進階設定", SettingKind.Number, 0, 120000, "parameters", Unit: "毫秒")
        ,new("SmartMoveEnabled", "智慧移動", "開啟後，追怪時被擋住會試著從左右繞過去。建議開啟。", "移動與跟隨", SettingKind.Toggle, 0, 1, "parameters", Choices: ["關閉", "開啟"])
        ,new("SmartMoveStuckThreshold", "智慧移動卡住門檻", "追怪時位置多久沒變就開始繞路。建議 500。", "移動與跟隨", SettingKind.Number, 0, 120000, "parameters", Unit: "毫秒")
        ,new("SmartMoveBypassDistance", "繞路距離", "第一次繞路往旁邊偏幾格。建議 2。", "移動與跟隨", SettingKind.Number, 0, 100, "parameters", Unit: "格")
        ,new("SmartMoveMaxBypassDistance", "最大繞路距離", "一直繞不過去時，最多往旁邊偏到幾格。越大越能繞過大障礙，但也越容易走遠。", "移動與跟隨", SettingKind.Number, 0, 100, "parameters", Unit: "格")
        ,new("SmartMoveTimeout", "智慧移動逾時", "繞路繞多久還過不去就放棄那隻怪。建議 2000～3000。", "移動與跟隨", SettingKind.Number, 0, 120000, "parameters", Unit: "毫秒")
        ,new("AttackTimeoutEnabled", "攻擊逾時偵測", "開啟後，追不到的怪（見攻擊逾時）會自動放棄。建議開啟。", "戰鬥行為", SettingKind.Toggle, 0, 1, "parameters", Choices: ["關閉", "開啟"])
        ,new("TemporarySkipDuration", "暫時跳過目標", "放棄一隻打不到的怪後，多久內不再選牠。同一隻怪再失敗會自動加倍（最多 8 倍），隔牆的怪就不會一直撞。建議 10000。", "戰鬥行為", SettingKind.Number, 0, 120000, "parameters", Unit: "毫秒")
        ,new("DanceEnabled", "跳舞攻擊", "開啟後用 Hop 舞步：跳出去、普攻、跳回來；關閉就站著打。每種生命體獨立儲存。", "移動與跟隨", SettingKind.Toggle, 0, 1, "parameters", Choices: ["關閉", "開啟"])
        ,new("DanceAlternate", "兩格來回跳法", "開啟後跳舞改成在怪物旁的兩格之間一步一步來回，每格都出手；不會瞬間跳回，動作較順、封包少一半。需先開「跳舞攻擊」。每種生命體獨立儲存。", "移動與跟隨", SettingKind.Toggle, 0, 1, "parameters", Choices: ["關閉", "開啟"])
        ,new("SkillOnlyMode", "遠距技能模式", "開啟後不普攻、不跳舞，停在技能最遠距離一直放技能，不會貼近敵人。每種生命體獨立儲存。", "戰鬥行為", SettingKind.Toggle, 0, 1, "parameters", Choices: ["關閉", "開啟"])
        ,new("ASPD", "舞步 ASPD", "填生命體狀態視窗上的攻速。AI 依這個決定多久送一次攻擊；填太高會狂送攻擊指令，填太低會打得比較慢。", "移動與跟隨", SettingKind.Number, 0, 200, "parameters", Unit: "ASPD")
        ,new("DancePhase", "舞步比例（進階）", "有設「移動延遲」時這個設定沒有作用（目前所有生命體都有設）。只有移動延遲為 0 時，才用攻擊間隔 × 這個比例當作跳舞間隔。", "移動與跟隨", SettingKind.Number, 1, 49, "parameters")
        ,new("SkillThrottleMs", "技能節流", "兩次自動施放技能之間至少隔多久。太小可能連發被伺服器擋下；建議 0.11 秒。", "技能管理", SettingKind.Number, 0, 60000, "parameters", Unit: "秒")
    ];

    internal static SettingDefinition Find(string key) => All.Single(x => x.Key == key);
    internal static IEnumerable<SettingDefinition> ForType(string type) => All.Where(x => x.AppliesTo(type));
}
