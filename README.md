# NanoProxy

Windows 桌面代理客户端：原生 WinForms 界面 + 内置 [mihomo](https://github.com/MetaCubeX/mihomo) 内核，**单文件 exe**，下载即用。

![首页](docs/ui_home.png)

## 下载

到 [Releases](https://github.com/20030308/NanoProxy/releases/latest) 下载 `NanoProxy.exe`（约 77 MB，自带内核、界面、GeoIP/GeoSite 数据，无需安装 .NET 或其他依赖）。

## 功能

- **订阅链接导入**：粘贴机场订阅 URL，支持 Clash YAML 配置和分享链接（vless / vmess / trojan / ss / hysteria2 / tuic，支持 base64 整包）。导入前用内核 `-t` 校验，成功后自动重启内核生效，旧配置自动备份 `.bak`；订阅自带的规则会被保留（只过滤指向已不存在节点/组的规则）。
- **节点与分流**：6 地区自动测速组（香港 / 日本 / 新加坡 / 美国 / 英国 / 韩国）+ 一键选线；节点列表搜索、地区筛选、测速、手动选择。
- **模式**：规则 / 全局 / TUN（TUN 需要管理员权限，会弹 UAC 提权并创建虚拟网卡）。
- **实时信息**：下载/上传速度曲线、连接数、当前节点延迟、订阅流量与到期时间、节点地区分布。
- **系统代理**：启动时自动设置系统代理 127.0.0.1:7892，退出时还原；支持开机自启。
- **界面**：暗色 Aurora 主题，无边框圆角窗口（四边/四角拖拽缩放、双击标题栏最大化，最小 880×700），自绘控件与国旗，细滚动条，所有页面随窗口尺寸自适应；首页状态卡背景为内嵌的极光动图（40 帧无缝循环）。

## 使用

1. 双击 `NanoProxy.exe`。首次运行会在 `%LOCALAPPDATA%\NanoProxy` 释放内核与数据（写不进时回退到 exe 同级的 `nanoproxy-data`）。
2. 首次启动没有订阅会停在「套餐」页：把订阅链接粘贴进「订阅链接」输入框，点「导入订阅」。
3. 成功后回到首页，点大圆电源按钮开启/关闭系统代理（左下角显示内核运行状态）。
4. 需要 TUN 模式时在首页模式分段点「TUN」，按提示以管理员身份重启。

## 数据位置

- 程序数据：`%LOCALAPPDATA%\NanoProxy`（`nano.yaml` 当前配置、`subscription.txt` 订阅地址与官网、`ui/` 界面、`core.exe`、GeoIP 数据、日志 `launcher.log`）
- 配置文件优先级：exe 同目录存在 `nano.yaml` 时使用它，否则用 `%LOCALAPPDATA%\NanoProxy\nano.yaml`
- 订阅链接只保存在本机 `subscription.txt`，不会上传到任何地方

## 从源码构建

需要 Windows 自带的 .NET Framework 4.x 编译器（`csc.exe`）以及以下外部资源放在源码同目录：

| 文件 | 说明 |
| --- | --- |
| `core.exe` | mihomo 内核（v1.19.35，含 wintun） |
| `ui.tgz` | mihomo 网页面板（external-ui） |
| `geoip.metadb` / `GeoSite.dat` | GeoIP / GeoSite 数据 |
| `hero.gif` | 首页 Hero 背景动图（700×192，40 帧，由 `make_hero_gif.py` 生成） |

运行 `build.bat`，产物在 `dist\NanoProxy.exe`（等价于 README 中的 csc 命令，把上述资源作为 `/res:` 嵌入 exe）。

## 仓库结构

| 文件 | 说明 |
| --- | --- |
| `NanoProxy.cs` | 入口、内核进程管理、系统代理、单实例、TUN、API 封装 |
| `Ui.cs` | 暗色主题与全部自绘控件（HeroPanel / Spark / SearchBox / SlimScroll / FlagBox 等） |
| `Form.cs` | 四个页面：首页 / 节点 / 套餐 / 设置 |
| `Sub.cs` | 订阅下载、Clash YAML 与分享链接解析、配置生成与校验 |
| `blank.yaml` | 空白配置模板（无任何订阅数据，嵌入 exe 作为 `nano.yaml`） |
| `app.asinvoker.manifest` | 应用清单 |
| `build.bat` | 构建脚本 |
| `hero.gif` | 首页 Hero 背景动图（嵌入 exe 资源） |
| `make_hero_gif.py` | 生成 `hero.gif` 的脚本（numpy + Pillow） |
| `docs/` | 截图 |

## 说明

- 内核 [mihomo](https://github.com/MetaCubeX/mihomo) 以 GPL-3.0 发布；本仓库内嵌的是其官方发布的可执行文件。
- 界面数据来自本机 mihomo 外部控制 API（`127.0.0.1:9090`）。

## 更新记录

- **v6.5**（2026-12-15）：修复节点列表鼠标滑动时整表重绘造成的频闪（ListView 开启双缓冲，鼠标悬停只重绘前后两行）；首页状态卡背景改为内嵌极光动图（40 帧、约 5 秒无缝循环），文字与电源按钮对比度保持清晰。
- **v6.4**（2026-12-15）：窗口支持自由缩放（四边/四角拖拽、双击标题栏最大化/还原，最小 880×700）；四个页面布局改为按窗口尺寸自适应（卡片、按钮、列表列宽、地区分布条随宽度伸缩）；修复窄窗口下文字被透明标签遮挡裁切的问题（首页「实时流量 / 2 秒刷新」、订阅流量百分比「4.9%」、套餐页「已用 … / …」与「到期 …」错位重叠）。
- **v6.3**（2026-12-15）：修复节点页「使用选中 / 刷新 / 测速」按钮被上方标题与副标题标签遮挡的问题（按钮上移并与标题行对齐、标题宽度收窄）；修复搜索框与侧栏导航图标（Segoe MDL2 字体） glyph 因绘制矩形过窄、未加 `NoPadding` 被裁掉一半的问题；搜索框占位文字垂直居中。
- **v6.2**（2026-12-15）：修复界面文字被裁切（页面标题、侧栏副标题、「↓ 下载 / ↑ 上传」图例、套餐页大数字）以及「切换节点」按钮遮挡当前节点卡副标题的问题。
- **v6.1**（2026-12-15）：新增订阅链接导入（Clash YAML / 分享链接）、单文件 exe 发布、全新设备首次运行自动释放资源。
