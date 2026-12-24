# LinceMultipleLovers - 《学生时代》多恋人 Mod

## 一、简介

**LinceMultipleLovers** 是《学生时代》的 BepInEx 代码插件 Mod，打破原版单周目只能与一位角色恋爱的限制，允许同时与多位角色建立并维持恋爱关系、独立互动与查看多条恋爱剧情/CG，减少重复开周目的肝度。

---

## 二、安装与使用（1.94 测试分支起已大幅简化）

> 《学生时代》**1.94 测试分支（`test` 分支）及以上版本已官方内置 BepInEx 5 与多目录 Mod 加载器**，**无需手动下载安装 BepInEx，也无需安装 `ConfigurationManager`**。

### 2.1 前置步骤：切换到测试分支

1. 在 Steam 库中右键《学生时代》→ **属性** → **游戏版本及测试版**。
2. 选择 **`test`** 分支，等待 Steam 自动更新完成即可。

### 2.2 安装插件（以下两种方式二选一，切勿同时启用）

- **方式一：Steam 创意工坊订阅（推荐）**
  1. 在 Steam 创意工坊订阅本 Mod。
  2. 启动游戏，在模组管理中勾选启用本 Mod 并重启游戏即可生效。

- **方式二：手动安装 / 本地编译版 DLL**
  1. 获取 `LinceMultipleLovers.dll`（Release 发布包或自行构建）。
  2. 将文件放入：`<游戏目录>/BepInEx/plugins/LinceMultipleLovers/LinceMultipleLovers.dll`。
  3. **如之前在创意工坊订阅过同款 Mod，请在游戏模组管理中停用创意工坊版本**，避免同一插件可能被加载两次引发冲突。
  4. 直接启动游戏即可生效。

> 注：仅当你停留在未内置 BepInEx 的旧正式版时，才需要自行安装 BepInEx 5.x。

### 2.3 快速上手

- 游戏内任意时刻按 **`F7`**（可在界面内自定义改键）打开/关闭内置配置面板。
- 在配置面板中可实时切换所有开关、直接点击恋人头像切换“当前活跃恋人”（约会行动默认邀约对象），按 **`Esc`** 或点击空白遮罩/「返回游戏」即可关闭。

---

## 三、功能特性

- ✅ **多恋人系统** - 可同时与多个角色建立恋爱关系
- ✅ **独立话题系统** - 每位恋人每回合都有独立的话题列表与互动机会
- ✅ **全员生日与场景适配** - 每位恋人的生日提醒与送礼、地图问候、同学空间及详情页关系显示均独立生效
- ✅ **亲密度贡献统计** - 保持总亲密度共享，在顶部亲密度悬浮框中展示各恋人的累计贡献
- ✅ **游戏内配置界面** - 默认按 `F7` 打开独立配置面板，支持开关实时生效与大头像快捷切换活跃恋人
- ✅ **恋爱活动** - 可与任意恋人进行看电影、打羽毛球、共同绘画等恋爱活动
- ✅ **条件判断** - 事件与结局条件正确识别所有恋人（`ConditionerLove` / `ConditionerLove2` / `ConditionerEnding`）
- ✅ **社交面板** - 社交容量面板正确显示所有恋人关系
- ✅ **毕业分享页面** - 恋人栏支持左右切换按钮浏览多位恋人
- ✅ **强制单身判定** - 可配置主角始终判定为单身（用于触发单身相关事件）
- ✅ **强制无恋爱经历** - 可配置始终判定无恋爱经历（条件 `[11,3]` 强制返回 true）
- ✅ **活跃恋人锁定** - 可锁定当前活跃恋人，阻止交互时自动切换
- ✅ **恋人特性与倍率适配** - 恋人特性效果及陪伴人生观「亲密度→特性加成」对所有恋人生效
- ✅ **控制台命令** - 支持 `LINCE` 系列调试命令（增删恋人、切换/锁定活跃恋人、重置恋爱冷却、执行 effect 等）
- ✅ **自定义条件 5207** - 支持恋人数量/身份/顺序判断，供剧情 Mod 联动使用
- ✅ **自定义效果 5217 / 5001** - 支持批量好感变更、分手、恋人融洽度与时间/年级设置
- ✅ **存档兼容** - 完全兼容原版存档格式（亲密度统计采用独立旁挂文件保存）

---

## 四、内置配置说明

游戏内按 **`F7`** 即可直接可视化修改（实时生效并自动写入 `BepInEx/config/lince.multiplelovers.cfg`）：

| 分类     | 配置项                       | 默认值 | 说明                                                                           |
| -------- | ---------------------------- | ------ | ------------------------------------------------------------------------------ |
| 通用设置 | 启用多恋人功能               | 开     | 总开关，允许同时拥有多个恋人                                                   |
| 通用设置 | 绕过单身检查                 | 开     | 已有恋人时仍允许继续告白，并按当前剧情角色自动隔离单身判定（自动放行未恋爱角色的被表白事件、定情选项与暧昧分支） |
| 通用设置 | 主角始终判定为单身           | 关     | 全局强制通过单身条件（含毕业单身结局/单身主义，日常多恋人游玩无需开启）                                            |
| 通用设置 | 允许恋爱活动                 | 开     | 仅在开启「主角始终判定为单身」时生效：强制单身期间豁免 5 项恋爱约会行动解锁                                         |
| 通用设置 | 强制无恋爱经历               | 关     | 开启时条件 `[11,3]` 始终判定为未发生（用于毕业刷出母胎单身相亲对象冯馨月/涂嘉城），日常游玩保持关闭                 |
| 通用设置 | 锁定当前恋人 (`锁定loverId`) | 关     | 开启后固定当前活跃恋人（约会行动与毕业陪伴对象），不被地图交互自动切走（持久化配置）                                |
| 调试设置 | 启用调试日志                 | 开     | 在 BepInEx 日志中输出多恋人判断和补丁信息（开启后同时允许 `F1~F4` 调试快捷键） |
| 快捷键   | 配置界面快捷键               | `F7`   | 打开/关闭内置配置面板（支持面板内改键，禁止绑定 `Esc`）                        |
| 快捷键   | 活跃恋人 ID                  | `0`    | 当前约会行动默认邀约的恋人角色 ID（面板内点击头像即可切换）                    |

---

## 五、控制台命令与快捷键

### 5.1 快捷键

| 按键                      | 功能                                                                                                         |
| ------------------------- | ------------------------------------------------------------------------------------------------------------ |
| `F7`（可改键）            | 打开 / 关闭游戏内配置面板                                                                                    |
| `Esc`                     | 关闭当前置顶的关于页或配置面板（已隔离游戏原生 `Esc` 菜单冲突）                                              |
| `F1` / `F2` / `F3` / `F4` | 仅在开启「启用调试日志」且未打开弹窗时生效：日志输出帮助 / 恋人状态 / 强设当前地图 NPC 为恋人 / 校验配置恋人 |

### 5.2 游戏控制台 `LINCE` 命令

在游戏中输入秘籍 **`↑↓↑↓←→←→BABA`** 开启调试模式后按 `` ` `` 打开控制台（支持上/下方向键翻阅历史命令）：

| 命令                            | 功能                                                       |
| ------------------------------- | ---------------------------------------------------------- |
| `LINCE HELP`                    | 显示所有已注册命令                                         |
| `LINCE CONFIG`                  | 打开 / 关闭配置界面                                        |
| `LINCE REDATING`                | 重置本回合所有恋爱活动与多恋人话题冷却                     |
| `LINCE CLEAR`                   | 清空控制台记录                                             |
| `LINCE LOVER <npcId>`           | 使用原生效果将指定 NPC 设为恋人（等效 `[20,2,npcId,520]`） |
| `LINCE BREAK <npcId>`           | 与指定 NPC 分手，关系恢复为相识                            |
| `LINCE LOVERID <npcId>`         | 切换当前活跃恋人为指定角色                                 |
| `LINCE LOVERID LOCK` / `UNLOCK` | 运行时锁定 / 解锁 `loverId` 自动切换                       |
| `LINCE EFFECT <type,sub,...>`   | 手动执行游戏 effect 指令（如 `LINCE EFFECT 60,2,3001`）    |
| `LINCE ADDFOLLOW <数量>`        | 增加关注上限（等效 `[20,92,X]`）                           |
| `LINCE NPC`                     | 列出所有角色 ID 与名称                                     |
| `LINCE NPC ID <id>`             | 按 ID 查询角色名称                                         |
| `LINCE NPC NAME <名字>`         | 模糊搜索角色名称与对应 ID                                  |
| `LINCE RESOCIAL`                | 刷新所有角色社交事件（重新检测可触发事件）                 |

> 命令不区分大小写。NPC ID 可通过 `LINCE NPC` 命令查询。命令系统采用注册表模式，`LINCE HELP` 命令自动显示所有已注册命令。

---

## 六、自定义条件与效果（面向剧情 Mod 联动）

### 6.1 自定义条件 `5207`

| 格式                          | 说明                            |
| ----------------------------- | ------------------------------- |
| `5207, 1, X`                  | 恋人总数 ≥ X 时满足             |
| `5207, -1, X`                 | 恋人总数 ≤ X 时满足             |
| `5207, 2, 1, id1, id2, ...`   | 所有指定角色均为恋人            |
| `5207, 2, -1, id1, id2, ...`  | 所有指定角色均不是恋人          |
| `5207, 3, 1, X, Y`            | 角色 Y 是第 X 个恋人（1-based） |
| `5207, 3, 2, Y`               | 角色 Y 是最后一个恋人           |
| `5207, 3, 3, X, Y`            | 角色 X 先于角色 Y 成为恋人      |
| `5207, 14, 1, id1, id2, ...`  | 至少有一个指定角色是恋人        |
| `5207, 14, -1, id1, id2, ...` | 至少有一个指定角色不是恋人      |

### 6.2 自定义效果 `5217` / `5001`

| 格式            | 说明                                                 |
| --------------- | ---------------------------------------------------- |
| `5217, 0, X`    | 所有恋人好感 +X                                      |
| `5217, 1, X`    | 除当前 `loverId` 外，所有恋人好感 +X                 |
| `5217, 1, X, Y` | 除角色 `Y` 外，所有恋人好感 +X                       |
| `5217, 6, 1, X` | 与角色 `X` 分手（等效 `LINCE BREAK X`）              |
| `5217, 7, X, Y` | 将角色 `Y` 的恋人融洽度设为 `X`（对照原版 `52,7,X`） |
| `5001, 1, X`    | 设置当前年级为 `X`（对齐控制台 `1202`）              |
| `5001, 2, X, Y` | 设置当前年月为 `X` 年 `Y` 月（对齐控制台 `1402`）    |

> 注意恋人融洽度可能后续游戏会更新会失效，请慎重使用
---

## 七、自行构建与开发说明

> 由于本mod都是打包好dll，可能会被软件视为病毒，不放心请自行构建打包

### 7.1 环境要求

- [.NET SDK](https://dotnet.microsoft.com/download)（支持构建 `net472` 目标框架，如 .NET 8 / 10 SDK）
- 已切换至 `test` 测试分支（1.94+）的《学生时代》游戏目录（用于引用游戏与内置 BepInEx 程序集）

### 7.2 构建步骤

```bash
git clone https://github.com/lincexu/studentAgeLinceMultipleLovers.git
cd studentAgeLinceMultipleLovers

# 默认引用 E:\SteamLibrary\steamapps\common\StudentAge 并在编译后自动部署至 BepInEx\plugins\LinceMultipleLovers\
dotnet build -c Release

# 如游戏安装在其他路径，可通过 GameDir 参数覆盖
dotnet build -c Release -p:GameDir="D:\SteamLibrary\steamapps\common\StudentAge"

# 仅编译不自动拷贝到游戏目录
dotnet build -c Release -p:DeployToGame=false
```

编译产物位于 `bin/Release/net472/LinceMultipleLovers.dll`。

---

## 八、技术细节与项目结构

### 8.1 核心实现

本 Mod 使用 Harmony 框架对游戏进行运行时补丁，主要修改以下类：

| 补丁类                     | 目标类           | 功能                                                           |
| -------------------------- | ---------------- | -------------------------------------------------------------- |
| LoveDataPatch              | LoveData         | 扩展恋人数据存储，支持多恋人、生日独立判定、回合初全员生日提醒 |
| RolePatch                  | Role             | 修改关系判断逻辑                                               |
| MapRoleViewPatch           | MapRoleView      | 修复社交页面显示与交互上下文绑定                               |
| MapRoleViewTopicPatch      | MapRoleView      | 多恋人独立话题与生日按钮支持                                   |
| NpcTopicViewPatch          | NpcTopicView     | 快捷社交话题弹窗目标恋人上下文绑定                             |
| ConditionerLovePatch       | ConditionerLove  | 多恋人条件判断 + 强制无恋爱经历                                |
| ConditionerLove2Patch      | ConditionerLove2 | 多恋人条件判断 + 强制单身                                      |
| ActionDataPatch            | ActionData       | 修复恋爱活动解锁                                               |
| ActionUnlockPatch          | ActionData       | 行动解锁上下文管理                                             |
| MiniGamePatch              | 各小游戏类       | 羽毛球、画画等小游戏支持                                       |
| QuickSocialViewPatch       | QuickSocialView  | 社交容量面板修复与独立话题按钮绑定                             |
| RelationDataPatch          | RelationData     | 关系数据扩展                                                   |
| ShareViewPatch             | ShareView        | 毕业分享页面多恋人切换与关闭重置                               |
| ConsoleCommandPatch        | DebugMgr         | LINCE 控制台命令                                               |
| ConsoleHistoryPatch        | DebugMgr         | 控制台历史记录                                                 |
| IncreaserOtherPatch        | IncreaserOther   | 恋人相关增益多恋人适配（3003/3910/3913/9）                     |
| RoleMgrPatch               | RoleMgr          | 好友特性倍率(10001)亲密度加成多恋人适配                        |
| CustomConditionPatch       | CommonEvtMgr     | 自定义条件 5207：恋人数量/身份/顺序判断                        |
| CustomEffectPatch          | CommonEvtMgr     | 自定义效果 5217/5001：好感/分手/融洽度/时间/年级               |
| LoveDataSocialTopicPatch   | LoveData         | 分角色恋人话题系统、ForceAddTopic、跨档缓存清理与存档持久化恢复 |
| MultiLoverInteractionPatch | MapSceneView 等  | 地图问候、详情取关保护、同学空间状态、离场约会切换、结局融洽度 |
| IntimacyContributionPatch  | Role / SaveMgr   | 各恋人亲密度贡献追踪、旁挂存档（亲密度与话题状态）与悬浮框展示 |
| ModalInputBlockerPatch     | Control          | 配置与关于弹窗期间屏蔽游戏本体快捷键穿透                       |

### 8.2 数据存储

- 使用原版 `historyLoverIds` 列表存储所有恋人 ID，兼容原版 `loverId` 字段，恋人关系随原版存档一起保存
- 各恋人亲密度贡献与本回合各恋人话题状态采用同目录旁挂文件 `<存档文件>.lincelove.json`（v2 格式，向下兼容旧 v1 旁挂）保存，游戏仅扫描原版存档后缀，完全不影响原版存档兼容与卸载

### 8.3 项目结构

```text
studentAgeLinceMultipleLovers/
├── LinceMultipleLoversPlugin.cs        # 插件入口、独立 RuntimeHost 与 Harmony 补丁注册
├── ModConfig.cs                        # BepInEx 配置项管理
├── MultipleLoversManager.cs            # 多恋人核心状态管理
├── LoverIdInterceptor.cs               # 多恋人 ID 列表与锁定拦截
├── LoverInteractionContext.cs          # 当前交互/事件上下文栈（用于话题、生日、亲密度归属）
├── LastInteractedLover.cs              # 最近交互恋人记录
├── ActionUnlockContext.cs              # 行动解锁上下文管理
├── IntimacyContributionTracker.cs      # 各恋人亲密度贡献与本回合话题状态旁挂 JSON 持久化
├── ReferenceConfigPanelController.cs   # 内置 F7 配置面板 UI 与弹窗输入锁协调
├── ReferenceRoundedGraphic.cs          # 多段平滑圆角 uGUI 绘制组件
├── AboutPanelController.cs             # 「关于群芳」说明弹窗
├── DebugCommands.cs                    # 快捷键监听与调试辅助方法
├── Patches/
│   ├── LoveDataPatch.cs                # 告白、SetLover、生日独立判定、回合初全员生日提醒、问候、恋爱年数
│   ├── LoveDataSocialTopicPatch.cs     # 分角色独立话题池、ForceAddTopic、读档重置与状态持久化恢复
│   ├── NpcTopicViewPatch.cs            # 快捷社交话题弹窗目标恋人上下文绑定
│   ├── QuickSocialViewPatch.cs         # 快捷社交面板多恋人展示与话题按钮绑定
│   ├── MapRoleViewPatch.cs             # 地图角色交互上下文绑定
│   ├── MapRoleViewTopicPatch.cs        # 地图角色话题与生日按钮独立状态
│   ├── MultiLoverInteractionPatch.cs   # 地图问候、详情页取关保护、同学空间状态、离场约会切换、结局融洽度
│   ├── IntimacyContributionPatch.cs    # 亲密度变化追踪、存读档挂钩与悬浮框贡献展示
│   ├── ModalInputBlockerPatch.cs       # 弹窗打开及关闭过渡期间屏蔽游戏本体快捷键穿透
│   ├── RolePatch.cs                    # 角色 UI 关系显示
│   ├── RelationDataPatch.cs            # 社交容量与关系数据适配
│   ├── ActionDataPatch.cs              # 恋爱约会活动适配
│   ├── ActionUnlockPatch.cs            # 行动解锁条件上下文
│   ├── ConditionerLovePatch.cs         # 恋爱条件判断 + 强制无恋爱经历
│   ├── ConditionerLove2Patch.cs        # 恋爱条件判断 2 + 强制单身
│   ├── IncreaserOtherPatch.cs          # 恋人特性效果遍历全员生效
│   ├── RoleMgrPatch.cs                 # 好友特性倍率亲密度加成遍历全员生效
│   ├── MiniGamePatch.cs                # 羽毛球等恋爱小游戏适配
│   ├── ShareViewPatch.cs               # 毕业分享页多恋人切换与关闭重置
│   ├── ConsoleCommandPatch.cs          # 控制台 LINCE 命令系统
│   ├── ConsoleHistoryPatch.cs          # 控制台历史命令上下键翻阅
│   ├── CustomConditionPatch.cs         # 自定义条件 5207
│   └── CustomEffectPatch.cs            # 自定义效果 5217 / 5001
├── COMPATIBILITY.md                    # Mod 兼容性与联动说明
├── LinceMultipleLovers.csproj          # MSBuild 项目配置
└── README.md                           # 本说明文档
```

---

## 九、兼容性

### 9.1 兼容的Mod

- UI类Mod（一般兼容★★★☆☆）
- 功能扩展类Mod（一般兼容★★★☆☆）
- 剧情拓展类Mod（比较兼容★★★★☆）

### 9.2 已知冲突

- 其他修改恋人系统的Mod可能会冲突
- 建议将本Mod放在加载顺序最后

详细兼容性说明和适配本模组请查看 [COMPATIBILITY.md](COMPATIBILITY.md)

---

## 十、常见问题

### Q: 安装后存档会损坏吗？
A: 本Mod复用原版存档字段且亲密度统计采用独立旁挂 `.lincelove.json` 文件，但仍处于持续开发迭代阶段，建议新游戏或在重要节点做好存档备份。

### Q: 卸载Mod后存档还能用吗？
A: 理论可以。卸载后只保留 `loverId` 的当前那一位恋人，其他恋人关系会消失。

### Q: 如何添加新的恋人？
A: 正常进行游戏，告白成功后自动添加到恋人列表。

### Q: 旧存档中途装上 Mod 后，亲密度贡献为什么显示 `+0`？
A: 中途接入的旧存档缺少此前的分人记录，因此统一从 `+0` 起算，后续所有新获得的亲密度均会按对应恋人精确累计。

### Q: 创意工坊版和本地 DLL 同时存在会怎样？
A: 游戏 1.94 测试分支会同时扫描 `BepInEx/plugins/` 和已启用的创意工坊目录。请只保留一份启用，避免补丁重复注册。

---

## 十一、更新日志

### v1.1.1 (2026-12-23)

> 由 [x1renn](https://github.com/x1renn) 维护改进（仓库：[x1renn/studentAgeMultipleLovers](https://github.com/x1renn/studentAgeMultipleLovers)）

- **修复读档后已聊话题重置为可用的问题**：将每位恋人本回合的已聊话题次数（`topicCounts`）与话题列表（`topics`）连同当前回合号（`topicRound`）一并写入 `<存档文件>.lincelove.json`（升级为向下兼容 v1 的 v2 格式）。
- **统一读档重置与恢复顺序**：在 `RoleMgr.LoadEnd` 中先清空上一档残留内存缓存，再按所读存档的旁挂文件精准恢复各恋人话题冷却与话题列表；若为无旁挂记录的纯原版旧档，自动回退同步原版 `LoveData.socialTopicCntThisRound`，彻底兼顾防跨档串味与读档不丢冷却。
- **修复 Esc 暂停菜单「关于群芳」按钮遮挡与穿透**：改用右上角贴边锚点并实时读取 `EntryView.group_top` 边界，将按钮精准定位在右上角原生图标栏正下方一行，彻底避开「更新日志 / CG 相册」图标；限制仅在 `EntryView` 处于最顶层且未打开 F7 配置面板时显示，并补充中文字体延迟刷新保护。
- **修复 `RelationData.IsMatchRelationType` 恋人条件判定**：适配关系类型 `520` 检查所有恋人而非仅当前活跃 `loverId`，避免依赖 `[7, 0, npcId, 520]` 的事件或关系效果对非活跃恋人失效。
- **按剧情角色自动隔离单身判定（`StorySingleCheckContext` / `StorySingleCheckPatch`）**：开启「绕过单身检查」时，在某位可攻略角色的剧情事件（`EvtCfg`）、对话分支（`TalkCfg.check`）与定情选项（`OptionCfg`）内自动按「是否已与该角色恋爱」独立判定单身/脱单状态（未恋爱角色自动放行被表白事件、定情选项与暧昧分支，已恋爱角色精准走恋人专属甜蜜线），而恋爱约会、毕业恋人结局、脱单短信、空间动态、光棍节与单身主义等公共/全局场景保持真实全员恋人状态，玩家无需再手动反复开关「主角始终判定为单身」。
- **适配恋人专属昵称（`RoleMgr.GetRoleName`）**：修复对话/文案占位符 `{5xxx}`（`PersonNameDefine.OnlyLover`）仅比对单个 `loverId` 的问题，确保所有恋人均正确显示亲昵称呼（如怀安/嘉宇/良及自定义角色恋人昵称）。
- **优化 F7 配置面板开关分组与联动**：将左栏 6 项开关拆分为「核心功能」与「特殊结局 / 调试」两组；当「主角始终判定为单身」关闭时，「允许恋爱活动」自动弱化显示「未生效」并提示仅开启强制单身时生效，减少配置误解。
- 版本号升级至 `1.1.1`。

---

### v1.1.0 (2026-12-22)

> 由 [x1renn](https://github.com/x1renn) 维护改进（仓库：[x1renn/studentAgeMultipleLovers](https://github.com/x1renn/studentAgeMultipleLovers)）

**一、多恋人交互与串台问题全面修复**
- **修复多恋人话题串台**：新增 `LoverInteractionContext` 交互上下文与 `NpcTopicViewPatch`，快捷社交与地图交互点击不同恋人的「话题」按钮时，各自精准弹出对应角色的专属话题与冷却状态，不再需要手动切活跃恋人。
- **修复 `ForceAddTopic` 与跨档话题残留**：剧情强制追加话题现对所有恋人生效；新开局（`RoleMgr.Init`）与读档（`RoleMgr.LoadEnd`）时自动清空静态话题缓存，解决 SL 或切档后冷却状态串味。
- **修复恋人生日串台与提醒缺失**：`CanGiveBirthdayGift` 改为按当前交互角色精确判定，不再一人过生日全员变生日状态；新回合初遍历所有恋人发送生日提醒。
- **补齐 5 类多恋人遗漏场景**（`MultiLoverInteractionPatch`）：
  - 修复非当前活跃恋人触发地图问候时被 `MapSceneView` 吞掉的问题；
  - 修复人物详情页对非活跃恋人露出「取消关注」按钮的问题；
  - 修复同学空间资料页对非活跃恋人错误显示单身状态的问题；
  - 修复当前活跃恋人暂时离场（`isLeave`）导致全体恋爱约会锁死的问题；
  - 修复结局融洽度条件 `ConditionerEnding` 仅检查单个 `loverId > 0` 的问题。
- **补齐 3 处漏注册补丁**：挂载 `OnAttrLoveChange`、`GetLoveYear` 以及按真实方法名 `ShareView.CloseView` 挂载分享页重置补丁。

**二、各恋人亲密度贡献统计**
- 保持总亲密度共享机制不变，新增 `IntimacyContributionTracker` 追踪每位恋人的亲密度贡献（含新档首位恋人初始 `+5`、话题/送礼/约会/事件增量与回合自然衰减），随存档旁挂保存为 `<存档名>.lincelove.json`。
- 在顶部亲密度悬浮框总值正下方靠右展示各恋人贡献（如 `肖清雅 +29.5、薛诗蕾 +38.2`），不占用底部原版「属性」栏；中途接入旧存档从 `+0` 起算，显示精度与游戏本体截断规则保持一致。

**三、配置界面重构与稳定性修复**
- **消除每帧后台异常**：将 `DebugCommandComponent` 旧版 `UnityEngine.Input` 全面替换为新版 Input System，并限制 `F1~F4` 仅在开启调试日志且无弹窗时生效。
- **修复主菜单打开配置页崩溃**：保护未载入存档时的头像加载与状态读取，彻底解决底部「返回游戏」按钮消失问题。
- **重构 F7 配置面板与关于群芳 UI**：升级平滑圆角绘制、区分开启/关闭开关配色、还原头像原色、去掉重复横幅并将活跃恋人改为 **3 列大头像卡片**（6 人内同屏展示，7 人以上支持滚轮与滚动条翻页），缺失图标自动降级为圆角按钮。
- **彻底隔离快捷键冲突**：新增 `ModalInputBlockerPatch`，配置/关于面板打开及关闭松键过渡期间屏蔽游戏本体 `Esc / Tab / 1 / 2 / Space` 及右键返回等快捷键，不再发生穿透冲突。

**四、工程化与文档更新**
- 抽取 `LinceMultipleLovers.csproj` 的 `<GameDir>` / `<DeployToGame>` 配置，升级版本至 `1.1.0`。
- 更新 `README.md` 适配游戏 1.94 测试分支内置 BepInEx 的简化安装方式。

---

### v1.0.1 (2026-10-03)

群芳 · 多恋人 Mod 更新说明
学生时代 BepInEx 插件 | 版本 v1.0.1

**一、生命周期与稳定性重构**

参照参考项目，将插件入口与运行逻辑分离：

- `BaseUnityPlugin.Awake()` 只负责配置和创建独立运行宿主
- 运行逻辑放入 `DontDestroyOnLoad` 的 `RuntimeHost`
- `OnDestroy()` 与 `OnApplicationQuit()` 统一进入幂等 `Shutdown()`
- 修复插件入口对象被 BepInEx 管理器销毁后运行状态丢失的问题
- 修复运行时卸载后 Harmony 补丁遗留的问题
- 修复配置 `SettingChanged` 事件未解绑的问题
- 清理过程改为分项容错，单项失败不再阻断后续资源释放
- 增加插件重复初始化保护

**二、独立游戏内配置 UI**

不再依赖已移除的 ConfigurationManager，使用游戏原生 UIMgr / 独立 Canvas 构建配置界面。最终采用参考项目同款 UI 方案：

- 独立 `ScreenSpaceOverlay` Canvas
- `sortingOrder = 30500`
- 1920×1080 + Expand 设计分辨率
- `Canvas.willRenderCanvases` 居中校正
- `TMP_Text` 文本
- 自定义圆角 Graphic
- 界面风格调整为米白 + 橙黄，贴合游戏风格
- 配置项改为行容器布局：名称/描述左对齐，状态按钮右对齐，不再使用固定间隔，避免元素重叠

**三、快捷键系统**

- 默认快捷键：F7
- 支持在 `.cfg` 中修改快捷键
- 支持在配置 UI 中点击按钮后重新绑定按键
- 使用参考项目同款 `UnityEngine.InputSystem.InputAction` 绑定
- 增加游戏原生 `Control.GetKeyDown` 兜底
- 增加逐帧去重，避免一次按键重复开关页面
- 禁止将 `Escape` 绑定为配置面板快捷键；检测到 `Escape` 时自动迁移回 F7
- 首次启动无需先执行 `LINCE CONFIG`，可直接按快捷键呼出

**四、控制台命令**

| 命令             | 功能                 |
| ---------------- | -------------------- |
| `LINCE CONFIG`   | 打开/关闭配置界面    |
| `LINCE REDATING` | 重置所有恋爱活动冷却 |

`LINCE REDATING` 会重置：`socialTopicCntThisRound`、`topicsThisRound`、`hasGreeting`、`breakfastId`、多恋人补丁的 `npcSocialTopicCount`、多恋人补丁的 `npcTopicsThisRound`。不会修改恋人关系、恋爱日期或恋爱历史。

**五、活跃恋人配置**

- 新增 cfg 配置项：活跃恋人 ID
- 配置页面新增"活跃恋人"区域：当前活跃恋人名称、当前角色头像、下一行显示全部恋人头像
- 点击头像即可切换活跃恋人
- 头像使用游戏原生接口：`PersonCfg.GetHeadIcon(...)`、`UISprite.SetTextureUrl(...)`
- 支持存档载入后自动刷新恋人列表和头像

**六、关于群芳**

新增独立"关于群芳"页面，包含：

- Mod 名称与版本
- GitHub 图标链接
- Bilibili 图标链接
- 小黑盒图标链接
- 本次更新内容（可滚动）

入口位置：

- 游戏主菜单右下角
- 配置页左下角
- 首次加载 Mod 自动弹出关于页
- 更新内容优先读取工坊目录下的 `readme.md`

链接图标资源位于：`old\linceMultipleLovers\resources`

链接：

- GitHub： https://github.com/lincexu/studentAgeLinceMultipleLovers
- Bilibili： https://www.bilibili.com/video/BV157fAByEsr
- 小黑盒： https://xiaoheihe.cn/app/user/profile/47583706

**七、其他修复**

- 配置页新增"返回游戏"按钮
- 支持 `Esc` 关闭配置页
- 修复先打开配置页、再载入存档后恋人信息不刷新的问题
- DLL 版本统一为 1.0.1.0
- 项目构建成功，编辑器诊断无错误

**使用方式**

| 操作             | 说明                 |
| ---------------- | -------------------- |
| F7               | 打开/关闭配置界面    |
| Esc              | 关闭配置界面         |
| 点击开关         | 立即热生效并保存配置 |
| F1               | 查看快捷键帮助       |
| `LINCE CONFIG`   | 控制台打开配置界面   |
| `LINCE REDATING` | 重置恋爱活动冷却     |

**可配置项目**

- 启用多恋人功能
- 绕过单身检查
- 主角始终判定为单身
- 允许恋爱活动
- 强制无恋爱经历
- 锁定当前恋人
- 启用调试日志
- 活跃恋人 ID
- 配置界面快捷键

**安装说明**

1. 将 `LinceMultipleLovers.dll` 放入 BepInEx 插件目录
2. 启动游戏
3. 首次启动会自动弹出"关于群芳"
4. 按 F7 打开配置界面

### v0.1.4 (2026-03-06)
- 新增自定义条件5207：恋人数量判断（`5207,1,X` / `5207,-1,X`）、批量身份检查（`5207,2,1,id...` / `5207,2,-1,id...`）、恋人顺序/位置判断（`5207,3,1,X,Y` / `5207,3,2,Y` / `5207,3,3,X,Y`）、至少一个匹配（`5207,14,1,id...` / `5207,14,-1,id...`）
- 新增自定义效果5217：全部恋人好感（`5217,0,X`）、排除好感（`5217,1,X`）、分手（`5217,6,1,X`）、恋人融洽度设置（`5217,7,X,Y`）
- 自定义条件显示已与官方同步：满足时绿色、不满足时红色，角色ID替换为角色名称
- 新增「锁定loverId」配置项：持久化锁定，区别于控制台LOCK的运行时锁定

- 新增 IncreaserOtherPatch：otherAttrId 3003（恋人最高属性匹配）、3910/3913（单身判定）、9（有无恋人分支）遍历所有恋人生效
- 新增 RoleMgrPatch：GetRateType case 10001（好友特性倍率）的亲密度加成(3002)对所有恋人生效（陪伴人生观第5级效果适配）
- 新增 LINCE EFFECT 命令：手动输入effect参数直接执行（如 `LINCE EFFECT 60,2,3001`）
- 优化 LINCE LOVERID 命令：新增 LOCK/UNLOCK 子命令，可锁定当前loverId阻止自动切换
- loverId锁定时 MapRoleViewPatch、MapRoleViewTopicPatch、QuickSocialViewPatch 不再自动切换
- LoverIdInterceptor 新增 LoverIdLocked 属性

### v0.9.0 (2026-03-17)
- 新增自定义效果5001：年级设置（`5001,1,X`）、年月设置（`5001,2,X,Y`），逻辑对齐控制台 1202/1402
- README「自定义效果」章节补充 5001 的格式与说明
- README 技术说明同步为自定义效果 5217/5001（含补丁说明与目录结构注释）

### v0.1.3 (2026-02-28)
- 新增「强制无恋爱经历」配置项（condition [11,3] 始终返回true）
- 修复 ConditionerLovePatch 反射 bug（subType/childType 为 public 字段，反射用了 NonPublic 标志导致始终为0）
- 修复毕业分享页面至交栏显示为空的问题（ShareUI 公有字段改为直接访问）
- 修复分享页面刷新按钮与名字文字重叠（按钮位置调整）
- 控制台命令系统重构为注册表模式，新增命令自动出现在HELP列表中
- 新增 LINCE HELP 命令（自动列出所有已注册命令）
- 新增 LINCE CLEAR 命令（清空控制台记录）
- 新增 LINCE LOVERID 命令（直接设置loverId）
- 新增 LINCE ADDFOLLOW 命令（增加关注上限，等效effect [20,92,X]）
- 新增 LINCE NPC 命令（查询角色ID/名称，支持模糊搜索）
- 新增 LINCE RESOCIAL 命令（刷新所有角色社交事件）
- LINCE LOVER 命令改用游戏原生 ChangeRelation(npcId, 520) 逻辑

### v0.1.2 (2026-02-20)
- 新增「主角始终判定为单身」配置项
- 新增「允许恋爱活动」配置项（强制单身下仍可触发恋爱活动）
- 新增 ConditionerLove2Patch 支持多恋人条件判断
- 新增 ActionUnlockPatch 行动解锁上下文管理
- 新增 RelationDataPatch 关系数据扩展
- 新增 ShareViewPatch 毕业分享页面多恋人切换
- 新增 ConsoleCommandPatch 控制台命令（LINCE LOVER / BREAK）

### v0.1.0 (2026-02-12)
- 初始版本发布
- 实现多恋人核心功能
- 支持话题、活动、小游戏

---

## 十二、贡献指南

欢迎提交Issue和Pull Request！

## 十三、许可证

本项目采用 MIT 许可证

## 十四、致谢

- [BepInEx](https://github.com/BepInEx/BepInEx) - 插件框架
- [Harmony](https://github.com/pardeike/Harmony) - 补丁框架

## 十五、建议与反馈

如有问题或建议，请通过以下方式联系：

- GitHub Issues: https://github.com/lincexu/studentAgeLinceMultipleLovers/issues
- b站: UID:491053555
- 黑盒: UID:47583706
- 邮箱: lincexu@qq.com、lincexumen@gmail.com

---

**·注意**:

（1）本mod基于BepInEx：
是对游戏代码打补丁，目前游戏 1.94 测试分支已官方支持 BepInEx 代码插件，但因多恋人改动涉及底层逻辑且处于迭代阶段，仍有一定坏档风险。
仅欢迎有意愿和具备一定基础电脑常识的玩家尝试。（至少报错的时候能找得到日志文件，存档发给我）

（2）免责申明:
所有涉及的代码变更均为研究学习和同人改动，与游戏官方无任何关联。不反映、不倡导、不影射现实生活中的任何人际关系、两性观念或社会制度。Mod完全免费开源，相关代码已上传github。

（3）由于我自从游戏正式版上线以来一直都在做mod，还没有自己玩过一次，所以一直用的老版本存档测试，没有对新dlc角色测试，此外由于原版所有代码基于一个恋人，因此会有很多隐性bug未被注意。
