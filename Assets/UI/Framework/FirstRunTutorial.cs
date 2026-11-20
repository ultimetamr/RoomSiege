using System;

namespace RoomSiege.UI
{
    public enum TutorialStep { None, Room, Choose, Place, Inspect, Upgrade, Launch, Completed }

    // Facts come from the live game, so rejected clicks never advance the lesson.
    public struct TutorialObservation
    {
        public GameState State;
        public bool RoomReady, HasPendingTower, HasTowers, HasManagedTower, HasUpgradedTower;
        public bool UpgradeAffordable, WaveActive;
    }

    public sealed class FirstRunTutorial
    {
        public const string PreferenceKey = "RoomSiege.Tutorial.Intro.v1";
        public TutorialStep Step { get; private set; }
        public bool UpgradeDeferred { get; private set; }
        public bool Active => Step != TutorialStep.None && Step != TutorialStep.Completed;
        public bool Visible => Step != TutorialStep.None;
        public TutorialObservation Latest { get; private set; }
        public event Action Changed;
        public event Action<bool> Concluded; // true = skipped, false = successfully started a wave

        public void Begin()
        {
            UpgradeDeferred = false;
            Latest = default;
            SetStep(TutorialStep.Room);
        }

        public void Observe(TutorialObservation value)
        {
            Latest = value;
            if (!Active) return;
            if (value.State == GameState.MENU || value.State == GameState.RESULT) { Cancel(); return; }
            if (value.State == GameState.WAVE && value.WaveActive)
            {
                SetStep(TutorialStep.Completed);
                Concluded?.Invoke(false);
                return;
            }
            if (value.State == GameState.SCAN || !value.RoomReady) { SetStep(TutorialStep.Room); return; }
            if (value.State != GameState.BUILD) return;
            if (!value.HasTowers)
                SetStep(value.HasPendingTower ? TutorialStep.Place : TutorialStep.Choose);
            else if (value.HasUpgradedTower || UpgradeDeferred)
                SetStep(TutorialStep.Launch);
            else if (value.HasManagedTower || Step == TutorialStep.Upgrade)
                SetStep(TutorialStep.Upgrade);
            else
                SetStep(TutorialStep.Inspect);
        }

        public void DeferUpgrade()
        {
            if (Step != TutorialStep.Upgrade) return;
            UpgradeDeferred = true;
            SetStep(TutorialStep.Launch);
        }

        public void Skip()
        {
            if (!Active) { Cancel(); return; }
            SetStep(TutorialStep.None);
            Concluded?.Invoke(true);
        }

        // Returning to the menu interrupts the lesson without marking it as learned.
        public void Cancel() { SetStep(TutorialStep.None); }
        private void SetStep(TutorialStep value)
        {
            if (Step == value) return;
            Step = value;
            Changed?.Invoke();
        }

        public string Title
        {
            get
            {
                switch (Step)
                {
                    case TutorialStep.Room: return "首次教学 1 / 6 · 准备房间";
                    case TutorialStep.Choose: return "首次教学 2 / 6 · 选择防御塔";
                    case TutorialStep.Place: return "首次教学 3 / 6 · 部署第一座塔";
                    case TutorialStep.Inspect: return "首次教学 4 / 6 · 管理已有塔";
                    case TutorialStep.Upgrade: return "首次教学 5 / 6 · 尝试升级";
                    case TutorialStep.Launch: return "首次教学 6 / 6 · 开始守卫";
                    case TutorialStep.Completed: return "教学完成 · 守住你的房间！";
                    default: return "";
                }
            }
        }

        public string Body
        {
            get
            {
                switch (Step)
                {
                    case TutorialStep.Room:
                        return Latest.RoomReady
                            ? "房间就绪 · 点“进入建造”。"
                            : "环视房间完成 8 向扫描，或选择模拟沙盘。";
                    case TutorialStep.Choose:
                        return "← 捏住机枪模型；手柄用 Grip。";
                    case TutorialStep.Place:
                        return "指向青蓝格，松手部署。红色不会扣款。";
                    case TutorialStep.Inspect:
                        return "轻点刚部署的武器，打开升级面板。";
                    case TutorialStep.Upgrade:
                        if (!Latest.HasManagedTower) return "轻点已有武器，或选择“稍后升级”。";
                        return Latest.UpgradeAffordable
                            ? "点“升 Lv2”，也可选择“稍后升级”。"
                            : "金币不足 · 点“稍后升级”继续。";
                    case TutorialStep.Launch:
                        return "点“开始第 1 波”，守住核心。";
                    case TutorialStep.Completed:
                        return "击杀赚金币 · 波间补强 · 守住 10 波。";
                    default: return "";
                }
            }
        }
    }
}
