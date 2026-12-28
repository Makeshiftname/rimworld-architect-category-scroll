# 更新日志 / Changelog

本文件记录 [可滚动建筑分类栏 Scrollable Architect Categories](README.md) 的版本更新情况。
格式参考 [Keep a Changelog](https://keepachangelog.com/zh-CN/1.1.0/)，版本号遵循 [语义化版本](https://semver.org/lang/zh-CN/)。

## [0.1.0] - 2026-12-28

首个版本：在 RimWorld 1.7 中为建筑规划（Architect）左侧分类栏增加限高滚动，避免分类过多时把建筑详情卡顶出屏幕（需要 Harmony）。

### 新增

- 分类超出一屏时，将分类窗口限制在屏幕可用高度内，并保留详情卡上方边距；分类不超过一屏时不显示滚动条、完全沿用原版布局。
- 分类区鼠标滚轮滚动（约 2 行/格）与右侧可见滚动条（支持拖动、点击轨道），滚动锁定为整行，不裁切半行。
- 打开建筑页时自动把已选分类滚进视野；搜索文本变化后自动揭示仍匹配的已选分类，否则揭示第一个匹配分类，之后允许自由滚动。
- 底部快速搜索栏与（经典意识形态模式下的）样式按钮固定在窗口底部。
- 与 Tab-sorting（`Mlie.TabSorting`）的可选兼容：通过 `loadAfter`、`Priority.Last`、列表引用身份恢复与 `HarmonyFinalizer` 保留其排序、改名、自定义图标和 Hide Empty Tabs 行为；不强制依赖。
- 分辨率或 UI 缩放变化导致已打开窗口高度过期时，自动按新逻辑高度重新贴底定位。
- 补丁目标启动时校验：若 1.7 程序集成员变化，记录错误并跳过补丁，游戏保持原版行为。

### 范围与已知边界

- 只滚动左侧分类栏；中间的建筑图标网格（`GizmoGridDrawer`）与详情卡内部文字滚动不在范围内。
- 仅支持 RimWorld 1.7，构建与核对基线为 1.7.5041 rev1065；不支持 1.6。
- 不保存任何状态、不修改 Def 或存档，可随时添加或移除。
- 其他完全替换 `MainTabWindow_Architect` 或跳过原版 `DoWindowContents` 的模组不保证叠加。

### 已验证

- 布局单测全部通过：1080p 下 23/24/40 行、720p 下 20 行、373px 极限高度、窗口高截断、滚动位置夹紧、行可见性调整、奇偶分类数切片等。
- Release 构建 0 警告 0 错误，生成 `1.7/Assemblies/ArchitectCategoryScroll.dll`，无 PDB。
- 11 项静态白盒测试通过（元数据、依赖/可选兼容、csproj 配置、补丁目标与不变量、范围守卫、发布 DLL、CHANGELOG/发布文件）。
- 生产仓库 `check_all.py` 全绿。
- 临时 Harmony 3 harness 通过：确认 `ref` 参数改写、`__state` 传递、Postfix/Finalizer 列表恢复及 Prefix 优先级顺序。

### 尚未验证

- 尚未在真实 RimWorld 中进行 UI 交互验收：滚轮方向与手感、滚动条拖动、搜索高亮与揭示、UI 缩放、与 Tab-sorting 同时加载的实机行为仍需在 1.7.5041 手工复核；验收矩阵见 [docs/design-brief.md](docs/design-brief.md)。
