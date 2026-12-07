# Crimson Echo | 绯月回响

![Engine](https://img.shields.io/badge/Engine-Unity%206.3%20LTS-black)
![Language](https://img.shields.io/badge/Language-C%23-512BD4)
![Version](https://img.shields.io/badge/Version-v0.3.0-blue)
![Status](https://img.shields.io/badge/Status-In%20Development-orange)
![Portfolio](https://img.shields.io/badge/Portfolio%20Demo-51%25-green)

> An independently developed dark fantasy action RPG prototype focused on class-based combat, character progression, and Echo-driven build customization.
>
> 一款以职业战斗、角色成长与残响构筑为核心的原创西幻动作角色扮演游戏原型。

---

## 1. Project Overview | 项目概述

Crimson Echo is an independent game development project built with Unity and C#.

The project explores the integration of real-time action combat, class-based progression, customizable character builds, and persistent campaign progression.

Its core design focuses on providing players with meaningful build decisions while maintaining distinct combat identities for different character classes.

《绯月回响》是一款使用 Unity 与 C# 开发的原创独立游戏项目。

项目围绕实时动作战斗、职业成长、角色构筑以及持续关卡推进展开，致力于在保持职业特色的同时，为玩家提供具有实际策略价值的构筑选择。

### Project Information | 项目信息

| Item / 项目 | Details / 内容 |
| --- | --- |
| Project Name / 项目名称 | Crimson Echo / 绯月回响 |
| Genre / 游戏类型 | Action RPG / 动作角色扮演 |
| Theme / 世界观 | Dark Fantasy / 西幻 |
| Engine / 游戏引擎 | Unity 6.3 LTS |
| Programming Language / 编程语言 | C# |
| Development Type / 开发形式 | Independent Development / 独立开发 |
| Current Version / 当前版本 | v0.3.0 |
| Development Status / 开发状态 | Alpha Prototype |
| Portfolio Demo Progress / 展示版进度 | Approximately 51% |
| Target Platform / 目标平台 | PC |

---

## 2. Core Gameplay | 核心玩法

The game combines real-time combat with persistent character development and strategic Echo loadout customization.

游戏将实时动作战斗、持续角色成长与策略性残响构筑相结合。

### Core Gameplay Loop | 核心玩法循环

1. Select an available stage.
2. Configure the character's Echo loadout.
3. Enter battle and defeat enemies.
4. Gain experience and level up.
5. Acquire new Echo rewards.
6. Complete the stage.
7. Adjust the character build and continue the campaign.

中文：

1. 选择已解锁的关卡。
2. 在备战界面配置角色残响。
3. 进入战斗并击败敌人。
4. 获取经验并提升等级。
5. 获取新的残响奖励。
6. 完成当前关卡。
7. 调整角色构筑并继续推进战役。

Cleared stages are intended to remain available for replay.

已通关关卡将支持重复挑战，而非仅允许玩家单向推进。

---

## 3. Character Classes | 职业系统

Three fundamental character classes have been designed.

目前已设计三种基础职业。

### Warrior | 战士

- Close-range combat.
- Balanced offensive and defensive attributes.
- High survivability with melee engagement risks.
- Designed to support offensive and defensive build variations.

中文：

- 近距离战斗。
- 相对均衡的攻击与防御属性。
- 较强生存能力，但需要承担近战风险。
- 支持输出、防御及其他职业构筑方向。

### Archer | 弓箭手

- Long-range combat.
- Attack speed and positioning-oriented gameplay.
- Designed around mobility and sustained ranged damage.
- Projectile-based combat mechanics.

中文：

- 远距离战斗。
- 强调攻击速度与站位控制。
- 注重机动能力及持续远程输出。
- 采用弹道及投射物相关战斗机制。

### Mage | 法师

- Magic-based combat.
- High burst damage potential.
- Active ability-oriented gameplay.
- Designed to support elemental, curse, and arcane build variations.

中文：

- 以魔法攻击为核心。
- 具有较高爆发输出潜力。
- 强调主动技能的组合与释放时机。
- 规划元素、诅咒、奥义等不同构筑方向。

Class definitions and attribute progression are implemented. Additional class-specific combat mechanics remain under development.

目前已实现三种职业的数据定义及属性成长机制，更多职业专属战斗机制仍在开发中。

---

## 4. Echo System | 残响系统

The Echo system is one of the primary gameplay systems of Crimson Echo.

残响系统是《绯月回响》最核心的游戏机制之一。

Echoes provide attribute bonuses, combat modifications, and opportunities to construct specialized character builds.

残响可以提供属性加成、战斗机制修正，以及不同职业构筑的发展方向。

### Echo Acquisition | 残响获取

- Players receive Echo reward opportunities every three levels.
- The reward interface presents up to five available choices.
- Echo availability depends on rarity, progression, class restrictions, and prerequisites.
- The current planned maximum character level is 60.

中文：

- 玩家每提升 3 级获得一次残响选择机会。
- 奖励界面最多展示五个候选残响。
- 残响候选受到稀有度、成长进度、职业限制及前置条件影响。
- 当前规划的角色等级上限为 60 级。

### Echo Categories | 残响分类

| Category / 分类 | Description / 说明 |
| --- | --- |
| Universal Echoes / 通用残响 | Available to all classes / 所有职业均可使用 |
| Class Echoes / 职业残响 | Restricted to specific classes / 特定职业专属 |
| Offensive Echoes / 进攻残响 | Offensive attribute and combat bonuses / 进攻属性及战斗加成 |
| Defensive Echoes / 防御残响 | Survivability-related bonuses / 生存相关加成 |
| Utility Echoes / 功能残响 | Movement, cooldown, and other effects / 移动、冷却及其他效果 |

### Echo Progression | 残响成长

- Multiple rarity levels.
- Same-series progression and replacement.
- Prerequisite-based advanced Echo acquisition.
- Echo ownership and equipment management.
- Level-based equipment slot unlocking.
- Conflict and exclusivity management.

中文：

- 多档残响稀有度。
- 同系列残响进阶与替换。
- 基于前置条件的高级残响获取。
- 残响拥有及装备管理。
- 随等级成长解锁残响槽位。
- 残响冲突及互斥管理。

### Planned Advanced Mechanics | 规划中的高级机制

- Echo fusion.
- Advanced class specialization.
- Active skill replacement.
- Special combat effect combinations.
- Additional build customization opportunities.

中文：

- 残响融合。
- 高级职业专精与转职。
- 主动技能替换。
- 特殊战斗效果组合。
- 更丰富的角色构筑选择。

---

## 5. Character Progression | 角色成长系统

The character progression system uses data-driven attributes and configurable growth curves.

角色成长系统采用数据驱动的属性结构与可配置成长曲线。

Implemented features include:

- Character class definitions.
- Base and final attribute calculation.
- Level-based attribute growth.
- Enemy experience rewards.
- Level-difference experience scaling.
- Critical hit calculations.
- Attribute modifier integration.
- Persistent character progression.

已实现功能包括：

- 职业数据定义。
- 基础属性及最终属性计算。
- 基于等级的属性成长。
- 敌人击杀经验奖励。
- 等级差经验收益调整。
- 暴击计算。
- 属性修正及残响加成。
- 角色成长数据持久化。

---

## 6. Combat System | 战斗系统

The current combat prototype includes foundational real-time combat mechanics.

目前的战斗原型已实现基础实时战斗机制。

### Implemented Features | 已实现功能

- Character movement.
- Mouse-based aiming.
- Continuous basic attacks.
- Directional melee attack detection.
- Dash and dodge mechanics.
- Attack cooldown management.
- Enemy pursuit and attack behavior.
- Enemy attack telegraphs.
- Damage calculation.
- Damage popups.
- Player and enemy health systems.
- Experience rewards and character progression.
- Echo-based attribute integration.
- Battle pause during Echo selection.

中文：

- 角色移动。
- 基于鼠标的方向瞄准。
- 连续普通攻击。
- 方向性近战攻击判定。
- 冲刺与闪避机制。
- 攻击冷却管理。
- 敌人追踪及攻击行为。
- 敌人攻击范围预警。
- 伤害计算。
- 伤害数字反馈。
- 玩家及敌人生命值系统。
- 经验奖励与角色成长。
- 残响属性接入战斗。
- 残响选择期间暂停战斗。

Enemy attack animations, enemy statistics, and progression pacing require further balancing.

敌人攻击动作、敌人数值及角色成长节奏仍需进一步调整。

---

## 7. Campaign System | 关卡系统

The campaign architecture is designed around independent stages with persistent progression.

关卡系统以独立关卡及持续保存的通关进度为设计基础。

### Current Foundation | 当前基础功能

- Data-driven stage definitions.
- Centralized stage database.
- Stage prerequisites.
- Stage unlock calculations.
- Campaign progression data.
- Cleared-stage status tracking.
- Campaign debugging tools.
- Independent battle preparation foundation.

中文：

- 数据驱动的关卡定义。
- 统一关卡数据库。
- 关卡前置条件。
- 关卡解锁计算。
- 战役成长数据。
- 关卡通关状态记录。
- 关卡调试工具。
- 独立备战界面基础框架。

### Planned Game Flow | 规划中的正式游戏流程

Main Menu -> Stage Selection -> Battle Preparation -> Battle -> Stage Result

主菜单 -> 关卡选择 -> 战斗备战 -> 正式战斗 -> 关卡结算

The planned main menu supports:

- Continue Game.
- New Game.
- Load Game.

规划中的主菜单支持：

- 继续游戏。
- 开始新游戏。
- 选择存档。

Players will be able to return to stage selection, replay cleared stages, configure their Echo loadouts, or continue to the next available stage.

玩家可以返回关卡选择界面、重复挑战已通关内容、调整残响配置，或者继续挑战后续关卡。

---

## 8. Save System | 存档系统

The project includes a JSON-based persistent save system.

项目已建立基于 JSON 的持久化存档系统。

Saved data includes:

- Character class.
- Character level.
- Experience.
- Owned Echoes.
- Equipped Echoes.
- Pending Echo rewards.
- Saved Echo reward choices.
- Campaign progression.

存档内容包括：

- 角色职业。
- 角色等级。
- 当前经验。
- 已拥有残响。
- 已装备残响。
- 待领取残响奖励。
- 已保存的残响候选列表。
- 关卡进度。

Debugging functionality is available to support development testing and save-data verification.

存档系统提供开发调试功能，用于支持重复测试与存档数据验证。

---

## 9. Technical Architecture | 技术架构

### Development Technologies | 开发技术

- Unity 6.3 LTS
- C#
- ScriptableObject
- Rigidbody2D
- Unity Input System
- TextMesh Pro
- Unity UI
- JSON serialization
- Git and GitHub

### Design Principles | 设计原则

- Data-driven game configuration.
- Modular gameplay systems.
- Separation of gameplay logic and UI presentation.
- Reusable character and enemy components.
- Persistent progression data.
- Configurable combat and progression parameters.
- Iterative development and functional verification.

中文：

- 数据驱动的游戏配置。
- 模块化游戏系统。
- 游戏逻辑与 UI 显示分离。
- 可复用的角色及敌人组件。
- 持久化成长数据。
- 可配置的战斗及成长参数。
- 迭代式开发与阶段功能验收。

---

## 10. Project Structure | 项目目录

    Assets/
    ├── Animations/
    ├── Audio/
    ├── Data/
    │   ├── Classes/
    │   └── Echoes/
    │       ├── Common/
    │       ├── Warrior/
    │       ├── Archer/
    │       └── Mage/
    ├── Materials/
    ├── Prefabs/
    │   ├── Effects/
    │   └── Enemies/
    ├── Scenes/
    ├── Scripts/
    │   ├── Campaign/
    │   ├── Echoes/
    │   ├── Progression/
    │   ├── Save/
    │   ├── Stats/
    │   └── UI/
    ├── Sprites/
    └── UI/

---

## 11. Development Progress | 开发进度

Current milestone: v0.3.0

Estimated portfolio demonstration completion: approximately 51%.

当前开发里程碑：v0.3.0

预计实习展示版本完成度：约 51%。

### Completed and Established | 已完成及已建立的功能

- [x] Basic character movement and aiming
- [x] Basic melee combat
- [x] Dash and dodge mechanics
- [x] Enemy pursuit and basic combat
- [x] Health and damage systems
- [x] Character class data definitions
- [x] Character attribute system
- [x] Experience and level progression
- [x] Echo data definitions and database
- [x] Echo reward generation
- [x] Echo selection interface
- [x] Echo attribute application
- [x] Echo ownership and loadout management
- [x] Combat Echo HUD
- [x] Character and Echo save system
- [x] Campaign data foundation
- [x] Stage unlock logic
- [x] Battle preparation interface foundation

### In Development | 正在开发

- [ ] Complete campaign gameplay loop
- [ ] Main menu and save selection
- [ ] Complete stage selection interface
- [ ] Battle result and scene transitions
- [ ] Enemy attack animation improvements
- [ ] Enemy statistics and experience balancing
- [ ] Additional class-specific combat mechanics
- [ ] Advanced Echo effects and fusion
- [ ] Boss encounter design
- [ ] Finalized game artwork
- [ ] UI and visual presentation improvements
- [ ] Sound effects and background music
- [ ] Playable portfolio demonstration build

---

## 12. Version History | 版本记录

| Version / 版本 | Milestone / 里程碑 |
| --- | --- |
| v0.3.0 | Character progression, Echo systems, and campaign foundation / 角色成长、残响系统与关卡框架 |

Detailed development updates are available on the repository's Releases page.

详细版本更新内容请查看本仓库的 Releases 页面。

[View Releases / 查看版本记录](../../releases)

---

## 13. Running the Project | 运行项目

### Requirements | 环境要求

- Unity Hub
- Unity 6.3 LTS
- Windows, macOS, or Linux development environment

### Instructions | 操作步骤

1. Clone or download this repository.
2. Open Unity Hub.
3. Add the downloaded project folder.
4. Open the project using the corresponding Unity version.
5. Wait for asset and package initialization.
6. Open the Battle_Test scene.
7. Enter Play Mode.

中文：

1. 克隆或下载本仓库。
2. 打开 Unity Hub。
3. 添加下载后的项目文件夹。
4. 使用对应版本的 Unity 打开项目。
5. 等待资源及依赖初始化完成。
6. 打开 Battle_Test 测试场景。
7. 点击 Play 进入运行模式。

A standalone executable demonstration will be provided in a future portfolio release.

后续实习展示版本将提供可独立运行的游戏程序。

---

## 14. Development Approach | 开发方式

This project is independently designed and developed with AI-assisted programming, technical problem-solving, documentation, and visual exploration.

Core gameplay direction, system design decisions, progression rules, parameter configuration, Unity integration, and functional testing are actively directed and reviewed by the developer.

本项目为原创独立游戏开发项目，在开发过程中使用 AI 辅助编程、技术问题排查、文档整理及美术方向探索。

核心玩法方向、系统设计决策、成长规则、数值配置、Unity 工程整合及实际功能测试由开发者主动参与、决策与验收。

---

## 15. Current Status | 当前状态

Crimson Echo is an active development project and is not yet a finished commercial game.

Some systems, artwork, animations, interface elements, and gameplay parameters are provisional and may change during development.

《绯月回响》目前仍处于持续开发阶段，并非已经完成的商业游戏。

部分系统、美术资源、动画、界面及游戏数值仍为开发阶段内容，后续可能根据测试结果进行调整。

---

**Crimson Echo | 绯月回响**

An independent action RPG development project.

一个持续开发中的原创动作角色扮演游戏项目。
