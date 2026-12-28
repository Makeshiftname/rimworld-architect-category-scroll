# 可滚动建筑分类栏 (Scrollable Architect Categories)

建筑规划（Architect）左侧分类栏装了很多模组后，会不断向上变高，把固定在分类栏上方的建筑详情卡顶出屏幕。本模组在分类超出一屏时限制分类栏高度，并提供滚轮与可见滚动条，让分类、详情卡和底部搜索栏都保持在屏幕内。

- 稳定 ID：`architect-category-scroll`
- packageId：`Makeshiftname.ArchitectCategoryScroll`
- 当前版本：`0.1.0`（更新记录见 [`CHANGELOG.md`](CHANGELOG.md)）
- 独立仓库：<https://github.com/Makeshiftname/rimworld-architect-category-scroll>
- 支持版本：RimWorld **1.7 only**（本机 1.7.5041 rev1065 构建并核对程序集）
- 依赖：Harmony（`brrainz.harmony`）

## 功能

- 分类不超过一屏：完全沿用原版布局，不显示滚动条。
- 分类超过一屏：窗口限高，左侧分类列表保留固定底部搜索栏；鼠标滚轮在分类区滚动约 2 行/格，右侧滚动条可拖动/点击。
- 打开建筑页时自动把已选分类滚进视野；搜索输入变化后揭示第一个匹配分类（或仍匹配的已选分类）一次，之后可自由滚动。
- 默认保持建筑详情卡（270px）和分类窗口顶部的 8px 边距在屏幕内。

## 非目标

- **不滚动**中间的建筑图标网格（`GizmoGridDrawer`）。
- **不滚动**左侧详情卡内部的建筑说明；长说明仍按原版 270px 高度规则截断。
- 不支持 1.6；未验证其他 1.7 小版本。

## 兼容性

| 模组 | 状态 | 说明 |
|---|---|---|
| Harmony | 必需 | 运行时提供 `0Harmony`，`About.xml` 已声明 modDependencies |
| Tab-sorting (`Mlie.TabSorting`) | 可选兼容 | 声明 loadAfter；排序、改名、自定义图标及 Hide Empty Tabs 保持生效，不强制依赖 |
| 其他完全替换 `MainTabWindow_Architect` 的模组 | 不保证 | 本模组保留原版 `DoWindowContents`，只临时替换可见分类切片 |

启动时若 1.7 程序集成员与预期不符，`HarmonyPrepare` 会记录错误并跳过补丁，游戏保持原版行为。

## 构建与测试

在本仓库根目录（即包含 `About/` 与 `1.7/` 的模组目录）执行：

```powershell
dotnet run --project Tests/LayoutTests/ArchitectScrollLayoutTests.csproj
dotnet build 1.7/Source/ArchitectCategoryScroll.csproj -c Release -p:GameDir="<RimWorld 安装目录>"
python -m unittest discover -s Tests -v
```

发布产物为 `1.7/Assemblies/ArchitectCategoryScroll.dll`（随源码提交，无 PDB）。游戏目录也可通过环境变量 `RIMWORLD_GAME_DIR` 提供，不在源码中硬编码。

## 游戏内验收

手工验收清单见 [`docs/design-brief.md`](docs/design-brief.md)。构建和静态测试通过不等于游戏内验证通过；发布前需在 1.7.5041 开启 Harmony 实测未溢出、溢出、搜索、分辨率/UI 缩放与 Tab-sorting 兼容场景。

## 存档与卸载

不保存任何状态、不修改 Def 或存档，存档可加可减。卸载后重进游戏恢复原版布局。

## 许可

[MIT](LICENSE) © 2026 Makeshiftname。
