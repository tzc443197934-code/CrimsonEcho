# Crimson Echo | 绯月回响

![Unity](https://img.shields.io/badge/Engine-Unity%206.3%20LTS-black)
![C%23](https://img.shields.io/badge/Language-C%23-512BD4)
![Version](https://img.shields.io/badge/Version-v0.2.0-blue)
![Status](https://img.shields.io/badge/Status-In%20Development-orange)
![Platform](https://img.shields.io/badge/Platform-Windows-0078D6)
![Genre](https://img.shields.io/badge/Genre-Action%20RPG-darkred)

> In a world where humanity stands on the brink,
> echoes of forgotten powers may determine its fate.
>
> 在人类势微的世界中，沉寂于岁月深处的力量，
> 将成为决定命运的残响。

## 1. Project Overview | 项目概述

Crimson Echo is an original, story-driven Western fantasy
action RPG developed using Unity and C#.

The project combines real-time combat, character progression,
modular enemy behaviour, and a planned Roguelite-inspired
Echo build system.

Players take the role of human adventurers, beginning with
the defence of their homeland before exploring the territories
of other races and uncovering the secrets of the world.

《绯月回响》是一款基于 Unity 和 C# 开发的原创剧情驱动型
西方奇幻动作角色扮演游戏。

游戏结合即时战斗、角色成长、模块化敌人系统以及具有
Roguelite 特征的残响构筑机制。

玩家将扮演人类阵营的冒险者，从守卫家园开始，逐渐探索
异族领地，并揭开隐藏于世界背后的秘密。

- Genre / 类型: Action RPG + Roguelite-inspired Builds
- Perspective / 视角: Top-down 2D prototype
- Planned Visual Style / 目标视觉: Handcrafted-look pseudo-2.5D
- Theme / 主题: Dark and Epic Western Fantasy
- Platform / 平台: Windows
- Development Type / 开发性质: Personal Portfolio Project

## 2. Core Design | 核心设计

### 2.1 Combat | 战斗系统

The combat system emphasizes positioning, attack readability,
timing, resource management and player decision-making.

战斗系统强调走位、攻击预警、时机判断、资源管理与玩家决策，
而非单纯依赖角色数值。

- Real-time movement and aiming / 即时移动与瞄准
- Semi-automatic basic attacks / 半自动普通攻击
- Directional melee attacks / 方向性近战攻击
- Dodge and invincibility frames / 冲刺闪避与无敌帧
- Enemy attack telegraphs / 敌人攻击预警
- Distinct enemy combat patterns / 差异化敌人攻击模组（规划）

### 2.2 Character Classes | 职业系统

| Class | Combat Role | Design Focus |
| --- | --- | --- |
| Warrior / 战士 | Melee combat | Survivability, counterattacks and sustain |
| Archer / 弓箭手 | Ranged combat | Sustained damage and positioning |
| Mage / 法师 | Spellcasting | Burst damage and mana management |

The three base class definitions are implemented.
Distinct Archer and Mage combat systems remain in development.

三大基础职业的数据结构已经实现。
目前以战士近战原型为主要测试对象，弓箭手与法师的独立战斗
机制将在后续版本中实现。

### 2.3 Echo System | 残响系统

The Echo system is the planned core character-building
mechanic of Crimson Echo.

残响系统是《绯月回响》的核心构筑机制。

- Echo rewards every three levels / 每三级获取一次残响资格
- Five-choice reward selection / 五选一奖励机制
- Five rarity tiers / 五种稀有度
- Common and class-specific Echoes / 通用与职业专属残响
- Dynamic rarity probabilities / 动态稀有度概率
- Echo progression and fusion / 残响进阶与融合
- Limited equipment slots / 有限残响携带槽位
- Dynamic advanced class builds / 动态转职与流派构筑

Current implementation:
Echo reward milestones and pending reward tracking.

当前已实现残响获取等级节点和待领取资格管理。
抽取、携带、融合及实际技能效果仍在开发中。

### 2.4 Core Gameplay Loop | 核心玩法循环

Combat → Experience → Level Up → Echo Selection →
Stage Completion → Preparation → Build Adjustment →
Next Encounter

战斗 → 获取经验 → 角色升级 → 残响选择 →
关卡结算 → 休息备战 → 构筑调整 → 下一场战斗

The complete stage and preparation loop is planned
for future milestones.

完整关卡循环及备战阶段将在后续版本实现。

## 3. Current Features | 已实现功能

### Player & Combat | 玩家与战斗

- [x] Player movement / 玩家移动
- [x] Mouse aiming / 鼠标瞄准
- [x] Dash and dodge / 冲刺与闪避
- [x] Directional melee combat / 扇形近战攻击
- [x] Attack interval management / 攻击间隔管理
- [x] Critical hit calculation / 暴击计算
- [x] Health and defence calculation / 生命与防御计算
- [x] Hit feedback and damage numbers / 受击反馈与伤害数字

### Enemy System | 敌人系统

- [x] Basic enemy pursuit AI / 基础敌人追踪 AI
- [x] Goblin combat prototype / 哥布林战斗原型
- [x] Enemy attack wind-up and recovery / 敌人攻击前后摇
- [x] Directional attack telegraphs / 方向性攻击预警
- [x] Procedural fan-shaped attack indicators / 程序化扇形预警
- [x] Enemy health bars / 敌人生命条
- [x] Configurable enemy experience rewards / 独立敌人经验配置
- [ ] Distinct enemy archetypes / 多种敌人战斗模组
- [ ] Elite enemy and boss systems / 精英怪与首领系统

### Character Progression | 角色成长

- [x] Centralized character stat system / 统一角色属性系统
- [x] ScriptableObject class definitions / 数据驱动职业定义
- [x] Nonlinear attribute growth / 非线性属性成长
- [x] Flat and percentage stat modifiers / 多种属性修正类型
- [x] Attribute caps and restrictions / 属性上限限制
- [x] Quadratic experience curve / 二次经验成长曲线
- [x] Dynamic level-difference experience modifiers / 等级差经验修正
- [x] Consecutive level-ups / 连续升级
- [x] Prototype level cap of 60 / 当前等级上限60
- [x] Echo reward milestone tracking / 残响获取资格记录

### User Interface | 用户界面

- [x] Player health display / 玩家生命值显示
- [x] Player level display / 玩家等级显示
- [x] Experience progress bar / 经验条
- [x] Level-up announcements / 升级提示
- [x] Echo unlock announcements / 残响解锁提示
- [x] Pending Echo reward display / 待领取残响提示
- [ ] Main menu and preparation interface / 主菜单与备战界面
- [ ] Five-choice Echo interface / 残响五选一界面
- [ ] Final visual presentation / 正式视觉表现

### Save System | 存档系统

- [x] JSON-based local save data / JSON 本地存档
- [x] Automatic progression saving / 自动成长存档
- [x] Automatic save loading / 自动读取存档
- [x] Class, level and experience persistence / 职业与等级经验持久化
- [x] Pending Echo reward persistence / 待领取残响资格持久化
- [x] Save data validation / 存档校验
- [x] Backup save recovery / 备份存档恢复
- [ ] Stage progression persistence / 关卡进度持久化
- [ ] Echo inventory persistence / 残响收藏与携带存档

## 4. Technical Architecture | 技术架构

The project adopts a modular, data-driven architecture
to support gameplay expansion and numerical balancing.

本项目采用模块化、数据驱动的系统架构，以便于后续玩法扩展、
数值测试以及功能维护。

| Module | Responsibility |
| --- | --- |
| Character Stats | Base attributes, growth and modifiers |
| Player Combat | Attack calculation and hit detection |
| Health System | Damage, defence, healing and death |
| Enemy AI | Pursuit and attack behaviour |
| Progression | Experience, levels and reward milestones |
| UI | Gameplay information and feedback |
| Save System | Persistent data and backup recovery |
| Echo System (Planned) | Selection, equipment, fusion and effects |

### Event-driven Design | 事件驱动设计

Gameplay systems communicate through events including:

- Health changed
- Damage received
- Enemy death
- Experience changed
- Player level-up
- Echo milestone unlocked

This reduces unnecessary dependencies between combat,
progression, interface and save systems.

各模块通过事件传递关键游戏状态，减少战斗、成长、界面及
存档系统之间不必要的耦合。

### Core Systems Flow | 核心系统流程

```mermaid
flowchart TD
    A[Combat System] --> B[Enemy Death]
    B --> C[Experience Reward]
    C --> D[Player Progression]
    D --> E[Character Stats]
    D --> F[Echo Milestones]
    D --> G[Gameplay UI]
    D --> H[Save System]
    F --> I[Future Echo Selection]
```

## 5. Numerical Design | 数值设计

### Experience Curve | 经验成长曲线

Experience required to progress from level L to L+1:

```
EXP(L) = 200 + 40 × (L - 1) + 3 × (L - 1)^2
```

| Current Level | Required Experience |
| ---: | ---: |
| 1 | 200 |
| 3 | 292 |
| 10 | 803 |
| 20 | 2,043 |
| 30 | 3,883 |
| 40 | 6,323 |
| 50 | 9,363 |
| 59 | 12,612 |

Experience rewards are dynamically adjusted based on
the level difference between the player and each defeated enemy.

经验收益根据玩家与每个被击杀敌人的实际等级差动态调整，
包含越级奖励及低等级经验惩罚。

The numerical values are provisional and subject to
gameplay testing and balancing.

所有数值均为当前测试参数，后续将根据实际战斗体验进行调整。

## 6. Design Documentation | 游戏设计文档

The project maintains separate design documentation
for gameplay design, numerical balancing and technical architecture.

| Document | Description |
| --- | --- |
| [Game Design Document](CrimsonEcho_GDD_v0.3.md) | 世界观、职业、残响、战斗与关卡设计 |
| [Numerical Design](CrimsonEcho_Numerical_v0.3.md) | 数值成长、经验曲线、稀有度概率与技能参数 |
| [Technical Design Document](CrimsonEcho_TDD_v0.3.md) | 技术架构、模块划分与开发规范 |

These documents represent the design baseline.
Not all documented features are implemented in the current build.

以上文档为项目策划与技术设计基线，并非所有内容均已实现。

## 7. Development Roadmap | 开发路线

| Version | Development Milestone | Status |
| --- | --- | --- |
| v0.1.0 | Core Combat Prototype / 基础战斗原型 | Completed |
| v0.2.0 | Character Progression & Save System / 成长与存档 | Completed |
| v0.3.0 | Echo System / 残响构筑系统 | Next |
| v0.4.0 | Enemy & Stage System / 敌人与关卡 | Planned |
| v0.5.0 | Visual & Gameplay Integration / 美术与玩法整合 | Planned |
| v0.6.0 | Portfolio Demo / 实习展示版本 | Planned |
| v1.0.0 | Chapter I / 第一章完整版本 | Planned |

The initial portfolio demo will focus on a compact,
complete gameplay experience rather than the full planned
35-stage campaign.

首个实习展示版本以完整、紧凑的玩法闭环为目标，
不要求一次性实现规划中的全部35个关卡。

## 8. Development Log | 开发日志

### v0.2.0 — Character Progression & Save System

- Implemented centralized character attributes.
- Added data-driven definitions for three base classes.
- Integrated character stats with existing combat systems.
- Implemented experience progression and enemy reward modifiers.
- Added Echo reward milestone tracking.
- Implemented level and experience HUD.
- Added level-up and Echo unlock notifications.
- Implemented persistent JSON save and backup mechanisms.

完成统一角色属性架构、职业数据、经验成长、敌人经验奖励、
残响获取资格、等级与经验 UI 以及实时存档系统。

### v0.1.0 — Core Combat Prototype

- Implemented player movement and aiming.
- Added dash and melee combat.
- Implemented Goblin pursuit and attack behaviour.
- Added directional attack telegraphs.
- Created the initial combat testing environment.

完成基础移动、瞄准、冲刺、近战、哥布林 AI、
攻击预警及基础战斗测试场景。

For detailed release notes, see the
[Releases](../../releases) page.

## 9. Technology Stack | 技术栈

- Unity 6.3 LTS
- C#
- Universal Render Pipeline (URP)
- Unity Physics 2D
- Unity Input System
- TextMeshPro
- ScriptableObjects
- Prefab-based Development
- Procedural Mesh Generation
- Event-driven Architecture
- JSON Serialization
- Git & GitHub
- Visual Studio

## 10. How to Run | 运行方式

### Requirements | 环境要求

- Unity Hub
- Unity Editor version specified in ProjectSettings/ProjectVersion.txt
- Windows or another compatible Unity development platform

### Instructions | 操作步骤

1. Clone or download this repository.
2. Open Unity Hub.
3. Add the CrimsonEcho project folder.
4. Open the project with the required Unity version.
5. Locate the Battle_Test scene under Assets/Scenes.
6. Open the scene and enter Play Mode.

### Controls | 操作方式

| Input | Action |
| --- | --- |
| W / A / S / D | Move / 移动 |
| Mouse | Aim / 瞄准 |
| Left Mouse Button | Basic attack / 普通攻击 |
| Space | Dash / 冲刺 |

Additional active skill controls will be introduced
in future development milestones.

### Save Data | 存档说明

Local development saves are stored under Unity's
Application.persistentDataPath.

The development save is not included in the Git repository.

A development-only save reset option is available in the
PlayerSaveManager Inspector.

当前版本使用独立本地测试存档，可通过 PlayerSaveManager
组件中的调试菜单清除。

## 11. Development & Testing | 开发与测试

The project is developed through iterative implementation
and manual functional validation in Unity.

项目采用分阶段开发与功能验收相结合的迭代方式。

Current validation areas include:

- Combat hit detection and critical hits
- Enemy attack telegraph alignment
- Character attribute growth
- Experience rewards and level-difference modifiers
- Consecutive level-ups and level cap
- Echo reward milestone tracking
- UI synchronization
- Save and load functionality

Formal balance testing, automated regression testing and
large-scale gameplay validation remain future work.

## 12. Project Status | 项目状态

Crimson Echo is an independently directed personal project
developed with AI-assisted design and programming workflows.

The project covers gameplay design, numerical system design,
Unity implementation, functional testing and version control.

《绯月回响》是一个由个人主导、借助 AI 辅助策划与编程的
原创游戏开发项目，涵盖游戏机制设计、数值设计、Unity 实现、
功能测试和版本管理。

The project is currently under active development.
The current release is a functional development prototype,
not a finished commercial game.

本项目目前处于持续开发阶段，当前版本为功能性开发原型，
并非正式商业游戏。

---

**Crimson Echo | 绯月回响**

*Every echo carries the memory of a forgotten power.*

*每一道残响，都承载着一段被遗忘的力量。*
