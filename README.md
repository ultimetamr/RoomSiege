# RoomSiege · 房间防线

**让你的房间，成为战场。**

RoomSiege 是基于 Unity 与 PICO OpenXR 的 MR 空间塔防游戏。在真实房间或模拟沙盘中部署全息防御武器，搭配控制、增益与爆破道具，抵御敌人波次并守护核心。

![RoomSiege 概念宣传图（非实机截图）](Docs/Media/RoomSiege-Poster.png)

## 游戏内容

- **房间即战场**：PICO 透视、空间锚点与房间地板读取，0.4m 部署格；读取失败时使用虚拟客厅沙盘。
- **四武器阵容**：18 种武器中选择 4 种出战；机枪、冰墙、激光、陷阱为免费基础武器，其余通过局外商店解锁。
- **塔防策略**：部署、三级升级、卖出、目标选择、减速、破盾、范围伤害及武器协同。
- **完整战局**：10 波敌人，Grunt、Runner、Tank、Shielded 与 Boss，休闲 / 标准 / 硬核三档难度，胜负结算和重新开局。
- **局外成长**：本地奖励、武器商店、54 款精英 / 史诗 / 传说皮肤、12 类消耗道具、收藏图鉴与本地记录。
- **空间交互**：手势捏合 / 手柄 Grip 直接抓取 3D 武器与道具；指向蓝格后松手部署，准备期可搬动旋转已有塔。面板固定在房间内，支持平滑召回，保留高亮及输入穿透防护。
- **体验反馈**：首次教学、波次提示、空间音效、背景音乐与局内反馈。无账号登录，进度保存在本机。

## 当前版本

- 版本：`0.1.1`（versionCode `2`），**MR 体验预览版**（源码更新：2026-11-20）。
- Android 包名：`com.ultimetamr.roomsiege.vibelab`。
- Unity：**6000.6.11f1**，Android / ARM64 / IL2CPP / OpenGLES3。
- PICO Unity Integration SDK：**6.1.1**，OpenXR **1.18.0**。

0.1.1 重新标记并构建空间交互与战斗表现优化版，玩法内容与 0.1.0 相同。相关 95 项检查记录、自定义图标与 APK 检查见 [版本说明](CHANGELOG.md) 和 [优化记录](Docs/Comfort-Polish-2026-11-19.md)。真实房间读取保留定位就绪等待、服务重连与后台恢复处理。**本版本仍待真机确认手部精度、舒适度和性能**；编辑器测试与渲染截图不代替设备验收，宣传图为概念画面。

## 获取并打开

1. 克隆本仓库：

   ```powershell
   git clone https://github.com/ultimetamr/RoomSiege.git
   cd RoomSiege
   ```

2. 通过 Unity Hub 安装 **6000.6.11f1**，勾选 Android Build Support、Android SDK & NDK Tools、OpenJDK。
3. 从 PICO 官方开发者网站获取 **PICO Unity SDK 6.1.1**，自行阅读并接受其许可，解压到本机。
4. 在第一次打开 Unity **之前**，接入本地 SDK。将以下路径改成自己的安装路径：

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\Tools\Setup-Dependencies.ps1 `
     -SdkPath "D:\PICO-Unity-SDK-6.1.1\XR" `
     -UnityEditorPath "D:\Unity\6000.6.11f1\Editor"
   ```

   脚本不联网下载 SDK，不修改原始 SDK；会复制到忽略跟踪的 `Packages/com.bytedance.pico.xr`，应用项目所需的兼容调整，恢复空间音频库别名，并从已安装 Unity 中复制 Composition Layers 2.6.0 包。

5. Unity Hub 添加仓库根目录，用 **6000.6.11f1** 打开。等待依赖导入，打开 `Assets/Scenes/RoomSiege_Start.unity`，进入 Play Mode。
6. 真机上由使用者处理空间数据等权限。桌面编辑器与模拟沙盘不能代替真实房间验收。

详细环境与故障处理：[构建指南](Docs/BUILDING.md)。

**Android 云打包**使用本仓库根目录的 Gradle 工程，运行文件快照位于 `CloudAndroid/app`。它会打包已由 Unity 生成的 Android 运行内容，不会在云端重新编译 C#、场景或 Unity 资源。更新快照并提交的步骤见 [CloudAndroid 构建指南](Docs/CLOUD_BUILD.md)。完整 Unity Android 导出工程也可按 [Vibe Lab 导出指南](Docs/VibeLab-Cloud-Build.md) 生成到独立仓库。

## 工程结构

```text
Assets/
  Data/          配置、18 武器定义、难度计算、测试
  Scan/          房间读取、部署格、安全区、入口、沙盘
  Towers/        武器交互、放置、升级、战斗与外观
  Enemies/       敌人、对象池、移动、护盾与 Boss
  Waves/         波次调度、准备期、状态推进
  UI/            世界空间面板、教学及输入反馈
  Audio/         音乐、音效与空间音频适配
  Meta/          商店、皮肤、道具、图鉴和本地存储
  Visuals/       视觉风格、品牌图标、UI 组件
  Diagnostics/   真机测试报告与诊断
  Editor/        工程配置及 Android 构建入口
Tools/           模型生成工具、本地依赖接入脚本
Docs/            构建说明、版本说明、作品介绍与宣传素材
```

## 编译与测试

Unity 菜单 **RoomSiege → Build Android APK**，输出 `Builds/RoomSiege.apk`。图标导出钩子同时设置普通与自适应图标，避免回退为 Unity 默认图标。

本轮交付使用 **RoomSiege → Build Spatial Polish APK**（批处理入口 `RoomSiegeReleaseBuild.Build`），输出 `Builds/RoomSiege-0.1.1.apk`。该入口检查购买模式、关闭开发调试并应用自定义图标。

EditMode 测试位于各模块的 `Tests/EditMode` 以及 `Assets/UI/Tests/EditMode`。通过 **Window → General → Test Runner → EditMode** 运行。本轮检查覆盖面板、实际 XRI 选择 / 释放事务、OpenXR 输入、部署格、道具库存、UI 布局、模型和 HRTF 音频输出，合计 95 项通过。原始测试结果与安装包属于本地输出，不随源码提交；检查摘要及重测重点见 [本轮记录](Docs/Comfort-Polish-2026-11-19.md)。历史兼容记录见 [Unity 6 兼容记录](Docs/Unity6Compatibility-2026-11-06.md)。

## 第三方依赖与公开范围

仓库提交全部 RoomSiege 游戏源码、场景、配置、自有模型及图像、测试与工具源码。`CloudAndroid` 还包含云端 Gradle 打包所需的已编译 Unity 运行快照及 Android 运行依赖。Unity 缓存、APK、日志、存档、签名材料和完整 PICO SDK 源码不提交。PICO SDK 和 Unity 包须通过各自官方渠道获取，详见 [第三方依赖说明](THIRD_PARTY_NOTICES.md)。

公开仓库不自动改变第三方或项目素材的许可，也不代表 PICO 官方出品或背书。仓库暂未授予统一的开源许可；使用或再分发代码、品牌和素材前请联系维护者。

## 作品资料

- [版本说明](CHANGELOG.md)
- [可直接用于作品提交的中文介绍](Docs/Submission.zh-CN.md)
- [作品图标（1024×1024 PNG）](Docs/Media/RoomSiege-Icon-1024.png)
- [宣传海报](Docs/Media/RoomSiege-Poster.png)
