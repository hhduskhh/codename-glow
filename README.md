# 代号：辉光

Unity 游戏课程项目。当前可从主菜单连续试玩六个工作日。

## 打开项目

1. 安装 Unity **2022.3.62f3c1**。
2. 在 Unity Hub 中添加仓库下的 `代号：辉光` 文件夹。
3. 使用对应版本打开，等待 Unity 导入资源和恢复依赖。

## 快速试玩（仅 Unity 编辑器）

从顶部菜单打开 **辉光 → 快速试玩**，选择下面任一模式。在编辑状态下点击模式按钮，会自动从主菜单开局。退出播放后回到原来的编辑场景。如果已经在玩，点击按钮就从当前进度继续。

- **手动核验** 会自动过督察练习和对话，遇到每位正式访客就等你处置，三姐妹也由你判断。最后自己点「等到下班」、结算页的「下一步」和家中按钮，适合测试故意放错、拒错、重开当天等分支。
- **全自动** 会按游戏给出的标准答案点击处置按钮，遇到伪人或需要查夹层的访客会开红外。每班办完会自动下班、回家和开始下一天，最后停在第六天结算页。
- **接管操作** 或关闭窗口会停止辅助，保留当前游戏进度和正常的挂钟计时。想定格画面，可使用 Unity 的暂停键。可随时切回任一模式，操作间隔可调为 0.08～1 秒。
- **复制现场信息** 可把当前场景、试玩状态、检查站的当日进度以及当前对话和访客信息复制到剪贴板。反馈问题时加上刚才的操作和预期结果。检测到游戏报错或按钮被遮挡时，辅助会停止，请同时查看 Console。

工具不会改写访客名单、分数或工作日时长。普通播放默认关闭，构建游戏时不包含试玩窗口。

## 云溪氓与江浣娟

第 2 天第 6 位（含开场督察）是云溪氓，第 5 天第 2 位是江浣娟。云溪氓是正常人，证件合规，应当放行。江浣娟是伪人，应当上报。测试死亡路线时，第 2 天放行云溪氓，第 4 天上报第 5 位秋巳，正常结算回家。第 5 天拒绝江浣娟，点击推进至失控旁白结束后播放异变和死亡动画。重开第 5 天会保留第 2 天的决定。

- 案例库沿用 NPC 表的 `Couple_Male` 和 `Couple_Female`。对话组 `Lm` 对应男方，`LfY` 和 `LfN` 分别对应男方已进城和未进城。导入时会在女方分支前拼入 `Lf` 的 17 句开场，所以在 CheckPoint 场景的 VisitorView → Expressions 中，女方分支的第一句从 18 开始。处置回应单独从 1 开始。
- 在 DayFiveCases → Story Visits 调整江浣娟的 Attack Portrait 和脸部取景。她的触发条件由 StoryVisit.AttacksImmediately 检查，保持通用的 Attacks On Mistake 关闭。

## 魏无忌与黑卡（12 月 24 日表格更新）

第 4 天第 2 位为行商魏无忌，正常人、单热源；核验使用现有货运和检疫流程（本版暂按外地北岸和合规货物配置）。对话组 WM、WMJT、WMJF 分别对应开场、放行和拒绝；玩家放行才获得黑卡，且当日正常回家结算后才通过 WorkdayProgress.HasMerchantBlackCard 保存，重开当天不会提交。新游戏清空标记。暂未添加表格未指定的用途或额外惩罚。

立绘三种姿态按台词切换，普通监控使用半身背图，红外沿用原有单热源着色器。CG (3).xlsx 是剧情文本表，新增 D4A 五段通过原有剧情翻页系统展示。全天计划正式接待 41 人（3/8/7/8/7/8）。

## 伪人袭击与重新开始

用「手动核验」接待第 2 天的安叙曦，或第 3 天的丁替和奶大蛙。测试奶大蛙时，先上报丁替。放行或拒绝后，点击推进完最后一句专属对白才会触发突脸、震屏和红黑干扰，结尾点击「重开当天」会从死亡当天的开班重新开始，保留前几天的结算、物资和剧情选择。上报后照常接待下一位访客。演出含突然的尖叫和闪烁，试听时建议先调低音量。

- 在 CheckPoint 场景的 InspectionController → Attack 中调节时间、震动、闪烁和音量。Face Center 从立绘左下角起算，Face Height 越小，贴脸放大倍数越高。默认取景按安叙曦调校。Pull 和 Laugh 可分别调节丁替的收缩声与奶大蛙的笑声音量。
- 在 DayThreeCases → Story Visits 中，丁替使用无脸立绘，奶大蛙使用大笑立绘。丁替的 Pull Screen Before Attack 会把包括按钮和证件的整屏画面向脸部收缩，持续 0.6 秒。奶大蛙的 Use Laugh Instead Of Scream 用第一轮原声大笑替代尖叫和嘶吼，黑屏后继续播放到自然结束。两人分别设置了 Attack Face Center 和 Attack Face Height。高度为 0 时，中心和高度都使用检查站默认值。扩展到其他剧情访客时，先确认标准答案是上报，再勾选 Attacks On Mistake并指定 Attack Portrait。留空会跳过变脸和停顿，直接用当前立绘突进。
- 真身、证件照和红外素材分别配置。音效槽留空时会使用 Assets/Resources/Attack 下的音效，拖入 AudioClip 可单独替换。Fall 使用 [NeoSpica 的 Body falling](https://freesound.org/people/NeoSpica/sounds/504617/)（CC0，裁去试听留白）。Static 是干扰图，End 自带 GAME OVER 文字。

## 六天试玩流程

从主菜单开局，前五天结算后点「下一步」进入家中，可查看家庭情况、购买物资，或直接点「开始下一天工作」。下表按完整接待顺序列出。督察教学和抽查不计入正式人数，普通访客的姓名、外貌和证件问题会随机组合。

| 工作日 | 正式接待顺序 | 人数 | 当天要点 |
|---|---|---:|---|
| [6 月 1 日](代号：辉光/Assets/Data/Cases/DayOneCases.asset) | 普通访客 3 人 | 3 | 司寇丹先教学。查居民身份证，红外和上报尚未开放。 |
| [6 月 2 日](代号：辉光/Assets/Data/Cases/DayTwoCases.asset) | 汀荟余 → 子晤日 → 安叙曦 → 普通访客 1 人 → 云溪氓 → 普通访客 3 人 | 8 | 司寇丹讲解双证与红外，收班抽查一条记录。安叙曦应上报。 |
| [6 月 3 日](代号：辉光/Assets/Data/Cases/DayThreeCases.asset) | 普通访客 1 人 → 子映月 → 李烟 → 普通访客 2 人 → 丁替 → 奶大蛙 | 7 | 大宗货物查运货许可证，监控上可看货名、箱数和随身小包。 |
| [6 月 4 日](代号：辉光/Assets/Data/Cases/DayFourCases.asset) | 普通访客 1 人 → 魏无忌 → 汀易 → 子晓星 → 秋巳 → 普通访客 3 人 | 8 | 本地居民一名，小包免检，另有合规货运、独立检疫异常、货运异常或伪人各一名。汀易会问起家人的去向，子晓星揭晓三姐妹身份。 |
| [6 月 5 日](代号：辉光/Assets/Data/Cases/DayFiveCases.asset) | 普通访客 1 人 → 江浣娟 → 普通访客 5 人 | 7 | 首次出现外露管制物品和夹层藏物，另有一名货运人员复习检疫异常。最多五份证件同桌。 |
| [6 月 6 日](代号：辉光/Assets/Data/Cases/DaySixCases.asset) | 普通访客 8 人 | 8 | 综合检查，督察可能抽查一笔实际办理记录。收班后展示最后一天和累计得分。 |

三姐妹分别在第二、三、四天出现，共用相貌，各持自己的有效身份证。部分特殊 NPC 暂时充当普通访客，跨天可能换名字或换面孔。核验时只对照本次窗口、证件和当日规则。

第一天普通接待时长为 60 秒，第二至四天各 120 秒，第五、六天各 300 秒。教学和剧情访客暂停计时。名单办完后可以点「等到下班」。自然到点时先办完当前访客，再保留尚未出场的剧情。勾选 `Keep Rank At Closing` 的剧情访客会连同排在其前面的人一起保留。

第二天起，外地人还要出示入境许可证。普通访客也可能是伪人，证件齐全仍要留意监控中的紫红双热源。第三天起，督察会在开工前介绍新条例，点范本上的「翻页」可查看当天已经开放的证件。

## 访客图片与错照验收

1. 在 `Data/Visitors/Looks` 核对角色的 `Front Portrait`（窗口立绘）、`Back Placeholder`（监控背影）和 `Appearance`（本人证件照）。同一个角色的不同姿势要分别检查。
2. 在 [CheckPoint 场景](代号：辉光/Assets/Scenes/CheckPoint.unity) 的 `DialogueTicket → Crops` 中，为每张正面立绘设置头部中心、头顶和头宽占原图的比例。窗口、对话头像和结算共用取景数据。紫色短发女孩的常态和微笑图均使用 0.512、0.073、0.176，窗口头宽为 228。
3. 在当天案例库的 `Wrong Photo` 指定一张正式证件照。抽到照片不符且指定图恰好是本人时，`VisitorDocuments.FindWrongPhoto` 从 `Appearances` 中找另一人的证件照。案例库要提供可替换的不同照片。
4. 试玩时确认窗口是居中的半身像，对话头像能看清脸，背影与窗口人物对应。遇到错照时，身份证显示另一人，对话头像仍是本人。拒绝后可在结算核对照片不符的记录。

## 文件说明

- `代号：辉光/Assets`：脚本、场景和游戏资源，保留对应的 `.meta` 文件。
- `代号：辉光/Packages`：Unity 包依赖配置。
- `代号：辉光/ProjectSettings`：项目设置。
- `游戏策划文档 (2).doc` 仅在本地保留。从 [阶段十开发与验收](阶段十开发与验收.md) 可以查看本次实机截图和复查方法。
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
| 放行、拒绝、上报、红外监控 | Inspection | UI/Checkpoint、Resources/Infrared.shader |
| 对话、教学、存根 | Dialogue | Data/Dialogue 表格与导入结果，UI/DialogueTicket |
| 记录处理结果、计算得分、显示结算 | Scoring | 结算界面在 Scenes/CheckPoint.unity |
| 主菜单、回家 | Navigation | Scenes/MainMenu.unity、Scenes/Home.unity |
| 预览、导表、快速试玩、自动验收 | Preview 放场景预览组件，Editor 下分 Tools、QuickPlay 和 Checks | 自动验收截图放在项目的 Logs 下 |

### 怎样顺着代码读一班工作

1. `WorkdayController` 选择工作日，配置核验规则并播放教学。教学结束后，`VisitorSpawner` 启动当天队列。
2. `InspectionController` 接收玩家操作，`InspectionEvaluator` 判断证件和身份。工作日控制器收到处置事件后调用 `ScoreTracker`，把结果存成一条 `InspectionRecord`。
3. `SettlementUI` 汇总本班记录。回家时 `WorkdayProgress` 保留刚结束的那一天的台账，`HomeController` 读取它。两页都用 `WorkdaySummary` 统计人数、对错和总分。要改每人得几分，先看 `ScoreTracker.RecordDecision`。

### 新增和移动文件

- 新目录和脚本用英文大驼峰，脚本名与主类名一致。按用途命名，例如 `DayThreeCases.asset`。第三天起通过前一天工作日的 Next Workday 字段连接。最后一天留空。
- 第一天沿用 `CheckpointWorkday.asset` 和 `TestRules.asset`。六天的规则都引用 `Data/Samples/SampleIdentity.asset`，请保留这份范本。
- 改对白请看本地 `阶段五开发与验收.md` 的「怎样改对话」。编辑器共用路径在 `Scripts/Editor/ProjectPaths.cs`。只在编辑器使用的工具放入 Editor，场景挂载的组件放在外面。
- 新字体放 UI/Fonts，保留 TextMesh Pro 自带目录。移动资源优先在 Unity 的 Project 窗口操作，提交时一起提交 .meta。移动后检查按路径加载的工具和文档链接。
