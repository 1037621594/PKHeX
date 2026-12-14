# 项目说明（给后续 AI 阅读）

本仓库是 **PKHeX 的魔改版**，主要目标是支持 NDS 改版游戏 **「起源心金 4.03」（Origin HeartGold，下文称“改版”）** 的存档编辑，同时在编辑器界面上做了一批中文向的体验优化。它不是上游原版 PKHeX，很多上游的假设在改版存档上不成立。

- 当前分支：`origin-hgss`，主分支：`master`
- 技术栈：C# / .NET 10 / WinForms，解决方案 `PKHeX.sln`
- 约束（来自用户）：不要生成测试用例，不要自己运行项目验证（校验由用户完成），Java 实体用 lombok（本项目无关）。命令用 PowerShell 7。文件操作使用带盘符的完整绝对路径。

## 1. 改版存档与原版 HGSS 的差异

改版基于 HGSS，存档仍是 512KB 的 `.sav`（或带 122 字节尾部的 `.dsv`），但内部布局被扩展：

| 项目 | 原版 HGSS | 改版 |
| --- | --- | --- |
| 通用数据区大小 | `0xF628` | `0xF7CC`（`SAV4HGSS.GeneralSizeOrigin`） |
| 盒子区起点 / 大小 | `GeneralSize + 0xD8` / `0x12310` | `0xF800` / `0x18408` |
| 盒子数 | 18 | 24 |
| 物种上限 | 493 | 1025 |
| 招式上限 | 467 | 919 |
| 特性 | 1 字节，偏移 `0x15` | 2 字节，偏移 `0x42`，含新增特性 |
| 个体数据表 | 0x2C 字节/条 | 0x34 字节/条（特性 u16、属性中“???”位置改放妖精系） |
| 额外数据块（名人堂、对战视频等） | 有 | **没有**（`ExtraBlocks` 为空） |
| 道具 | 原版道具表 | ROM 提取的 791 个道具名与口袋布局 |

### 识别方式
`SAV4HGSS.IsOriginLayout(data)` 通过第二个分区（偏移 `0x40000`）通用区尾部的大小字段和魔数判断是否为改版存档。识别成功后会设置 `G4PKM.ExpandedLimits = true`，**这是一个全局静态开关**，大量逻辑依赖它（物种/招式/特性/道具上限、个体数据表、招式名称等）。读取原版存档时必须重置为 false（`SAV4` 构造函数里已处理）。

### 关键文件
- `PKHeX.Core\Saves\SAV4HGSS.cs`：改版识别与布局常量
- `PKHeX.Core\Saves\SAV4.cs`：Gen4 通用存档逻辑
- `PKHeX.Core\PKM\Shared\G4PKM.cs`、`PK4.cs`：`ExpandedLimits`、特性在 `0x42` 的读写
- `PKHeX.Core\PersonalInfo\Info\PersonalInfo4.cs`、`Table\PersonalTable4.cs`：改版种族数据（`IsOrigin` 分支、`OriginData` 形态表）
- `PKHeX.Core\Items\ItemStorage4HGSSOrigin.cs`、`Items\Bags\PlayerBag4HGSS.cs`：改版道具与背包
- `PKHeX.Core\Resources\byte\personal\personal_hgss_origin*`：从 ROM 提取的种族数据与形态表
- `PKHeX.Core\Resources\text\...\text_ItemsOrigin4_zh-Hans.txt`、`text_AbilitiesOrigin4_zh-Hans.txt`：从 ROM 提取的道具/特性名称

## 2. 已知坑（改动前务必先看）

1. **改版存档不能写图鉴。** PKHeX 假定图鉴在通用区 `0x12B8`，改版里该偏移处不是图鉴，往里写会破坏其他数据（曾导致用户存档保存后角色位置丢失、无法移动）。因此 `SAV4.IsDexSupported` 对改版返回 false，`SetDex` 被跳过、图鉴按钮被隐藏。**不要在没有确认改版图鉴真实位置前恢复它。**
2. **`SAV4HGSS` 的坐标偏移（`M/X/Y` 在 `0x1234/0x123C/0x1240`）是原版的。** 改版存档里这些位置的值不像坐标，不要依赖它们，也不要在改版上写入。
3. **`TypeTutors` 默认值是长度 `0x34` 的全 false 数组。** 改版种族数据没有教学招式标志，`PersonalTable4.CopyOriginTutors` 会把原版表的标志复制给基础种族；超出基础种族的形态条目没有该数据。
4. **`PersonalInfo4` 的 `TMHM = 0x1C` 偏移对改版条目可能不对**（特性字段加宽后后面字段是否后移未确认）。涉及招式学习合法性时要对照 ROM 结构核实。
5. **`EntityFormat.GetFormat45` 靠内容猜 PK4/PK5。** 改版宝可梦的 `0x5F` 常为 `0xFF`，会被误判成 PK5 而无法载入（物种 >493 时转换失败）。已在 `ExpandedLimits` 开启时强制判为 PK4。
6. **存档校验：** 通用区/盒子区使用 CRC16-CCITT（初值 0xFFFF），校验和位于各区块最后 2 字节，计数器在区块尾部 `-0x10`，两个分区交替写入，游戏取计数较大者。手工修存档时必须重算校验和。

## 3. 界面层的自定义（WinForms）

目标：在中文环境下方便地选招式 / 道具 / 特性 / 性格。

- `PKHeX.WinForms\Controls\SearchComboBox.cs`：拦截原生下拉（鼠标点箭头 `WM_LBUTTONDOWN`、`F4`/`Alt+Down`、`CB_SHOWDROPDOWN`）并触发 `DropDownRequested`，键入字符触发 `SearchRequested`。只有挂了事件处理时才拦截，否则表现同普通 ComboBox。
- `PKHeX.WinForms\Controls\MovePickerForm.cs`：招式选择器（属性/分类/威力/命中/PP/说明，搜索、筛选、排序）。
- `PKHeX.WinForms\Controls\ComboPickerForm.cs`：携带物品、特性的通用选择器（支持模糊搜索）。
- `PKHeX.WinForms\Controls\PKM Editor\PKMEditor.cs`：`AttachMovePicker` / `AttachComboPicker` 把选择器挂到各个 ComboBox；`GetNatureItems` 给性格下拉追加受影响属性；对非 `SearchComboBox` 有兜底逻辑。
- `PKHeX.WinForms\MainWindow\Main.Designer.cs`：主窗口已改为可拉伸（`Sizable`，`FixedPanel = Panel1`），`Main.OnLoad` 里把最小尺寸设为初始大小。

## 4. 开发约定

- 沿用现有代码风格；改动保持最小，不要顺手重构上游代码。
- 改版相关的分支逻辑统一用 `G4PKM.ExpandedLimits` 或 `SAV4HGSS.IsOrigin` 判断，不要硬编码物种/招式上限。
- 新增中文文本优先放进 `Resources\text` 对应语言目录；ROM 提取的资源不要手改。
- 不要为本项目新增测试用例；不要运行项目做验证，把需要验证的点告诉用户即可。
- 使用 git 前先看 `git status`，不要覆盖用户未提交的修改。
