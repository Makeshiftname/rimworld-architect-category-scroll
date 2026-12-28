# AGENTS.md — 可滚动建筑分类栏

- 稳定 ID：`architect-category-scroll`
- packageId：`Makeshiftname.ArchitectCategoryScroll`
- 类型：原创 C# 模组（仅 1.7）
- 当前版本：`0.1.0`（更新记录见 `CHANGELOG.md`）
- 目标版本：RimWorld 1.7，本机基线 1.7.5041 rev1065
- 构建：`dotnet build 1.7/Source/ArchitectCategoryScroll.csproj -c Release -p:GameDir="<RimWorld 安装目录>"`
- 布局测试：`dotnet run --project Tests/LayoutTests/ArchitectScrollLayoutTests.csproj`
- 单元测试：`python -m unittest discover -s Tests -v`

## 边界

- 只滚动左侧建筑规划分类栏；不碰 `GizmoGridDrawer`、不改详情卡内部滚动、不声明 1.6。
- 不修改 Tab-sorting 或任何第三方模组文件；兼容通过 loadAfter、Prefix 优先级与列表引用身份检查实现。
- 不硬编码本机游戏路径；构建输出只有 `1.7/Assemblies/ArchitectCategoryScroll.dll`，不保留 pdb、bin、obj。
- 不写存档数据，不加设置页或玩家可见文本。
- 每次发版同步更新 `About/About.xml` 的 `modVersion`、`CHANGELOG.md`、README 与发布 DLL。
- 修改补丁目标后同步更新 `Tests/whitebox/test_architect_category_scroll.py` 与布局/验收文档；发布前完成 `docs/design-brief.md` 的游戏内验收矩阵。
