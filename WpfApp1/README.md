# FocusSense — 桌面 AI 建议助手

读取前台软件的文本与操作上下文，加权排序证据后交给 AI，针对当前行给出建议。仓库由同级两个项目组成：`WpfApp1`（启动程序）与 `FocusSense.Core`（核心库）。

## 启动形态

- 启动后显示**悬浮球**，后台持续采集，不抢前台焦点
- **单击悬浮球** → 触发 AI 建议，结果以气泡显示并可选朗读
- **右键菜单** → AI 建议 / 打开主页面 / 设置 / 退出
- **主页面** 关闭只是隐藏，采集不中断；通过悬浮球菜单重新打开

主页面分区：当前上下文、证据排序、AI 建议、运行日志。

## 结构

下表中 `Core/` 指 `../FocusSense.Core/`。

| 位置 | 作用 |
|---|---|
| `WpfApp1/App.xaml.cs` | 应用核心：持有 `FocusMonitor` 与 `AiRunner`，统一日志与状态广播，语音朗读，设置入口 |
| `WpfApp1/AppBus.cs` | 悬浮球与主页面的解耦通信（状态、通道、建议、触发 AI） |
| `WpfApp1/FloatingBall.xaml/.cs` | 悬浮球：拖拽、单击触发、气泡显示、右键菜单、呼吸动画 |
| `WpfApp1/MainWindow.xaml/.cs` | 主页面：上下文、证据、建议、日志；关闭时仅隐藏 |
| `WpfApp1/Services/FocusMonitor.cs` | 采集：焦点轮询、上下文探测、停留时长、缓存失效判断 |
| `WpfApp1/Services/AiRunner.cs` | 执行：路由 → 提示词 → 输出过滤 → 广播 |
| `WpfApp1/Settings/AppSettings.cs` | 配置模型：`%AppData%\FocusSense\settings.txt` 持久化 |
| `WpfApp1/Settings/SettingsWindow.xaml/.cs` | 设置窗口：朗读开关、语音选择、语速、试听；形象/AI 语音占位 |
| `Core/Collection/UiaReader.cs` | UI Automation 读取前台文本、光标行、控件；只读前台身份 |
| `Core/Composing/ContextBuilder.cs` | 文本截断（`*` 通配白名单） |
| `Core/Suggesting/WeightedRuleEngine.cs` | 五维加权、一致性奖励、三通道路由、低分证据过滤 |
| `Core/Suggesting/WeightModels.cs` | 信号、证据、路由结果的数据模型 |
| `Core/Suggesting/WeightConfigLoader.cs` | 加载外置权重表，失败回退内置默认值 |
| `Core/Ai/PromptComposer.cs` | 按通道与应用类型组装提示词 |
| `Core/Ai/AiClient.cs` | SiliconFlow Chat API 调用 |
| `Core/Ai/AiText.cs` | 脱敏、按句截断、复述检测、元数据抽取 |
| `Core/Ai/FileHint.cs` | 扩展名到软件的映射 |
| `Core/Config/weights.json` | 外置权重表 |

## 流程与通道

采集 → 加权打分 → 路由 → AI → 后处理 → 日志/气泡/朗读

| 通道 | 触发条件 | 提示词 |
|---|---|---|
| RuleLed | Top ≥ 0.65 且 Gap ≥ 0.15，或分数 ≥ 0.45 且 Gap ≥ 0.30 | 主 tag 的输出契约 + 示例 |
| Hybrid | Top ≥ 0.35 或 Gap < 0.15 | 给两个候选，AI 自行判断，不输出判断过程 |
| AiLed | 无信号或低置信 | 只给排序后的证据，AI 全权判断 |

**应用分场景**：`qq / wechat / chrome / msedge / firefox` 走"阅读"场景（理解内容、不假设要执行操作）；其余走"编辑"场景（给动作/排查）。

**缓存失效**：前台切到读不到文本的应用（如 B站）时清空缓存；焦点在自身程序（点按钮）时保留缓存。

## 扩展场景（只改配置）

`../FocusSense.Core/Config/weights.json`：

- `Signals` 加一条 `{Id, Tag, Pattern, Sources, Strength}`；`Tag` 是自由字符串，不预设类别
- `Sources` 可选：`CaretLine / ControlName / WindowTitle / FullText / ProcessName / Dwell`
- `Sources`、`Recency` 调来源与新鲜度系数；`Thresholds` 调路由阈值
- 证据分数低于 `0.40` 会被过滤，避免全文窗口旧内容污染
- 改完重新构建，配置会复制到 `bin\Debug\Config\`

## 语音朗读

- 由 `App.xaml.cs` 通过 `System.Speech` 实现，开关在**悬浮球右键 → 设置**
- 中文文本自动切换到中文语音，避免英文语音读中文无声
- 配置保存在 `%AppData%\FocusSense\settings.txt`：`VoiceEnabled`、`VoiceName`、`VoiceRate`
- 预留 `AvatarEnabled`、`VoiceEngine` 字段，为后期形象管控与 AI 语音替换准备

## 日志说明

- `[上下文]` 采集到的行（已脱敏）；`[权重]` 模式、主次 tag、分数、证据数（仅变化时打印）
- `[上下文] 已切换到 xxx（无法读取文本），缓存已清空` 表示当前应用不可读
- `[路由]` 简化为模式与主 tag；`[AI/<通道>]` 请求结果
- `[AI自评]` 模型的 `[[intent=...,conf=...]]`（只记录，不回写权重）
- `[语音]` 朗读初始化、设置应用与每次朗读的语音名称
- `[AI] 复述原文，已忽略` 表示输出被判为照抄原文而丢弃

## 构建

- 目标框架 .NET Framework 4.8.1 / x64，用 VS 打开 `WpfApp1.slnx` 编译运行
- `WpfApp1` 需引用 `System.Speech`（朗读功能）
- 新增界面文件需手动"添加 → 现有项"到项目
- 编译验证由使用者执行
- API Key 目前硬编码在 `../FocusSense.Core/Ai/AiClient.cs`，对外分享前请移除

## 反馈闭环

`FocusMonitor.Feedback(tag, useful)` 已预留，接界面按钮后可调整 tag 权重；当前 AI 自评只写日志，不自动回写。
