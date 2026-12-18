# 代号：辉光

Unity 游戏课程项目，包含游戏源项目及策划文档。

## 打开项目

1. 安装 Unity **2022.3.62f3c1**。
2. 在 Unity Hub 中添加仓库下的 `代号：辉光` 文件夹。
3. 使用对应版本打开，等待 Unity 导入资源和恢复依赖。

## 快速试玩（仅 Unity 编辑器）

从顶部菜单打开 **辉光 → 快速试玩**，选择下面任一模式。在编辑状态下点击模式按钮，会自动从主菜单开局。退出播放后回到原来的编辑场景。如果已经在玩，点击按钮就从当前进度继续。

- **手动核验** 会自动过督察练习和对话，遇到每位正式访客就等你处置，三姐妹也由你判断。最后自己点「等到下班」、结算和回家按钮，适合测试故意放错、拒错、重开当天等分支。
- **全自动** 会按游戏给出的标准答案点击处置按钮，遇到伪人会先开红外，再上报。每班办完会自动下班、回家和开始下一天，最后停在第四天结算页。
- **接管操作** 或关闭窗口会停止辅助，保留当前游戏进度和正常的挂钟计时。想定格画面，可使用 Unity 的暂停键。可随时切回任一模式，操作间隔可调为 0.08～1 秒。
- **复制现场信息** 可把当前场景、试玩状态、检查站的当日进度以及当前对话和访客信息复制到剪贴板。反馈问题时加上刚才的操作和预期结果。检测到游戏报错或按钮被遮挡时，辅助会停止，请同时查看 Console。

工具不会改写访客名单、分数或工作日时长。普通播放默认关闭，构建游戏时不包含试玩窗口。

## 文件说明

- `代号：辉光/Assets`：脚本、场景和游戏资源，保留对应的 `.meta` 文件。
- `代号：辉光/Packages`：Unity 包依赖配置。
- `代号：辉光/ProjectSettings`：项目设置。
- `游戏策划文档 (2).doc`：游戏策划文档。
- `AGENTS.md`：项目开发协作规范。

Unity 缓存、日志和本机配置由 `.gitignore` 排除，打开项目后会按需重新生成。

## 新功能和资源放在哪里

在 Unity 的 Project 窗口打开 `Assets`。先看要改的是行为、配置还是画面。比如给第二天加一名剧情访客，先把立绘放进 `Art/Characters`，再创建外貌数据，最后在 `Data/Cases/DayTwoCases.asset` 的 Story Visits 里指定出场位置、外貌和对白组。

Story Visits 的 **After Regular** 填角色前面有几位普通访客。全天名次还要算上开场督察和前面的剧情访客。比如第 2 天开场是司寇丹，接着是汀荟余、子晤日、安叙曦，这三位的 **After Regular** 都填 `0`，按列表顺序出场。

| 要做的事 | 脚本目录（相对 Scripts） | 配置或资源（相对 Assets） |
| --- | --- | --- |
| 排班、倒计时、跨天进度 | Workdays | Data/Workdays 工作日，Data/Cases 案例库 |
| 生成访客、递交证件、显示人物和人数 | Visitors | Data/Visitors/Looks 外貌，Supervisor 督察，DayOne 和 DayTwo 固定名单 |
| 拖动证件、查看范本 | Documents | Data/Rules 核验标准，Data/Samples 范本与预览数据，Art/Documents 印章等图片 |
| 放行、拒绝、上报、红外监控 | Inspection | UI/Checkpoint |
| 对话、教学、存根 | Dialogue | Data/Dialogue 表格与导入结果，UI/DialogueTicket |
| 记录处理结果、计算得分、显示结算 | Scoring | 结算界面在 Scenes/CheckPoint.unity |
| 主菜单、回家 | Navigation | Scenes/MainMenu.unity、Scenes/Home.unity |
| 预览、导表、快速试玩、自动验收 | Preview 放场景预览组件，Editor 下分 Tools、QuickPlay 和 Checks | 自动验收截图放在项目的 Logs 下 |

### 怎样顺着代码读一班工作

1. `WorkdayController` 选择工作日，配置核验规则并播放教学。教学结束后，`VisitorSpawner` 启动当天队列。
2. `InspectionController` 接收玩家操作，`InspectionEvaluator` 判断证件和身份。工作日控制器收到处置事件后调用 `ScoreTracker`，把结果存成一条 `InspectionRecord`。
3. `SettlementUI` 汇总本班记录。回家时 `WorkdayProgress` 保留第一天的台账，`HomeController` 读取它。两页都用 `WorkdaySummary` 统计人数、对错和总分。要改每人得几分，先看 `ScoreTracker.RecordDecision`。

### 新增和移动文件

- 新目录和脚本用英文大驼峰，脚本名与主类名一致。按用途命名，例如 `DayThreeCases.asset`。第三天起通过前一天工作日的 Next Workday 字段连接。最后一天留空。
- 第一天沿用 `CheckpointWorkday.asset` 和 `TestRules.asset`。两天的规则都引用 `Data/Samples/SampleIdentity.asset`，请保留这份范本。
- 改对白请看[导表说明](阶段五开发与验收.md#怎样改对话)。编辑器共用路径在 `Scripts/Editor/ProjectPaths.cs`。只在编辑器使用的工具放入 Editor，场景挂载的组件放在外面。
- 新字体放 UI/Fonts，保留 TextMesh Pro 自带目录。移动资源优先在 Unity 的 Project 窗口操作，提交时一起提交 .meta。移动后检查按路径加载的工具和文档链接。
