# zyd-vibe-lab

zhongyudi 的 14 个独立项目。仓库保存源码、测试、配置模板和许可证，运行成品通过各项目固定的 Release 分发。

## 项目

- [agent-desktop](agent-desktop/README.md)（`agent-desktop`）通过 Windows 无障碍接口读取和操作桌面应用，提供 CLI 和 MCP。
- [CodeGraph](codegraph/README.md)（`codegraph`）在本地为代码建立索引，帮助 Agent 查找符号、调用路径和改动影响。
- [岛仔 Daozai](daozai/README.md)（`daozai`）在 Windows 顶部显示音乐、待办、日程、AI 额度等信息，也可以暂存常用内容。
- [三资产定投计算器](dca-calculator/README.md)（`dca-calculator`）根据长期均线计算三资产定投的金额与比例。
- [飞鼠格式](flyingmouse-format/README.md)（`flyingmouse-format`）在本机批量转换图片、Office、PDF 和音视频等文件。
- [毕业论文工作流](graduation-thesis-workflow/README.md)（`graduation-thesis-workflow`）帮助 Agent 根据学校要求和已有材料推进研究、检索、写作、审查与排版。
- [LibreTV](libretv/README.md)（`libretv`）在本机聚合搜索与播放自己配置的视频源，并管理直播订阅和观看记录。
- [Pi 任务通知](pi-task-notify/README.md)（`pi-task-notify`）在 Pi 完成任务、出错或等待确认时发送通知。
- [REA](rea/README.md)（`rea`）为 Agent 提供分析应用结构和二进制的入口，并保留分析证据。
- [Agent 技能合集](skills/README.md)（`skills`）收录中文润色、方案推敲、浏览器操作、课程组织、Windows 临时产物清理、[本仓库同步](skills/sync-zyd-vibe-lab/SKILL.md)和 [Rust 迁移与性能优化](skills/rufast-anything/SKILL.md)七个技能。
- [今日待办](today-todo/README.md)（`today-todo`）让同一局域网内的电脑和手机共用一份本地待办清单。
- [翻译与图片取字](translate-ocr/README.md)（`translate-ocr`）在 Windows 上自动翻译中英文本，并从原图选取、复制识别出的文字。
- [Windows-MCP](windows-mcp/README.md)（`windows-mcp`）让 Agent 通过 MCP 截图、查看控件、操作 Windows 界面与文件。
- [yt-dlp](yt-dlp/README.md)（`yt-dlp`）使用固定的 yt-dlp、FFmpeg 和 Deno 工具链列出格式、下载视频或提取音轨。

## 直接让 Agent 帮你使用

把方括号里的项目名改成上面任一名称或目录名。需要代装时，将最后一段改成你的安装或试用要求。

```text
请从 https://github.com/strive822/zyd-vibe-lab 下载并校验 [项目名或目录名] 的成品。

先把项目名对应到仓库目录，读取当前 main 上的项目 INSTALL.md 和根 releases.json。用 releases.json 中该项目的固定 tag 和附件名定位 GitHub Release。CodeGraph 以 codegraph/upstream.json 固定的官方 Release 为准。根据目标设备的系统和架构选择成品，论文工作流按目标宿主选择技能 ZIP。下载 Release 的程序、安装器、准备包或技能附件，跳过 GitHub 自动生成的 Source code 压缩包。

把选中的成品和同一 Release 的校验清单下载到新目录。按固定记录核对文件名、字节数和 SHA-256，再将成品 SHA-256 与校验清单对照。有仓库副本时，本仓库发行的项目可用 python scripts/get_release.py --project <项目目录名> --destination <仓库外的新目录> 下载和校验。遇到不匹配就停止并指出哪一项不一致。

完成后告诉我采用的 Release tag、成品路径、SHA-256 和校验结果。若我明确要求安装或试用，再依项目 INSTALL.md 操作，保留现有配置和数据，并报告实际运行结果。
```

## 手动下载与安装

1. 打开表中的固定 Release，下载列出的成品和同一 Release 的 `SHA256SUMS.txt`。CodeGraph 使用上游的 `SHA256SUMS`。
2. 在 PowerShell 中运行 `Get-FileHash -Algorithm SHA256 -LiteralPath ".\文件名"`，将结果与清单里同名文件的 SHA-256 比较。macOS 可用 `shasum -a 256`，Linux 可用 `sha256sum`。只有校验一致才解压或运行。
3. ZIP 解压到新目录，再按表里的入口和项目安装说明操作。升级前核对现有安装位置，按说明保留原有数据与配置。

| 项目 | Release 与成品 | 安装或启动 |
| --- | --- | --- |
| agent-desktop | [v1.4.1-r1](https://github.com/strive822/zyd-vibe-lab/releases/tag/agent-desktop-v1.4.1-r1) · `agent-desktop-windows.zip` | Windows x64 解压后运行 `agent-desktop.exe --version`。MCP 接入见 [安装说明](agent-desktop/INSTALL.md)。 |
| CodeGraph | [官方 v1.6.7](https://github.com/colbymchenry/codegraph/releases/tag/v1.6.7) · `codegraph-win32-x64.zip` 或 `codegraph-win32-arm64.zip` | 按处理器架构解压，运行 `bin\codegraph.cmd --version`。已有索引的升级和回退见 [安装说明](codegraph/INSTALL.md)。 |
| 岛仔 Daozai | [v0.6.76-r2](https://github.com/strive822/zyd-vibe-lab/releases/tag/daozai-v0.6.76-r2) · `Daozai-Setup-v0.6.76-x64.exe` | 在 Windows x64 运行安装器，再从开始菜单启动。见 [安装说明](daozai/INSTALL.md)。 |
| 三资产定投计算器 | [v1.0.0-r3](https://github.com/strive822/zyd-vibe-lab/releases/tag/dca-calculator-v1.0.0-r3) · `dca-calculator-windows.zip` | 准备 Python 3.11+，运行 `start.cmd`，打开 `http://127.0.0.1:8000`。见 [安装说明](dca-calculator/INSTALL.md)。 |
| 飞鼠格式 | [v0.8.3-r1](https://github.com/strive822/zyd-vibe-lab/releases/tag/flyingmouse-format-v0.8.3-r1) · `flyingmouse-format-windows.zip` | 在 Windows x64 运行 `install.cmd`，由它联网下载并校验官方安装器。见 [安装说明](flyingmouse-format/INSTALL.md)。 |
| 毕业论文工作流 | [v0.5.0-r1](https://github.com/strive822/zyd-vibe-lab/releases/tag/graduation-thesis-workflow-v0.5.0-r1) · `graduation-thesis-codex.zip`、`graduation-thesis-claude-code.zip`、`graduation-thesis-pi.zip` 或 `graduation-thesis-workbuddy.zip` | 按宿主导入校验过的 ZIP，或按 [安装说明](graduation-thesis-workflow/INSTALL.md) 放入完整技能目录。 |
| LibreTV | [v2.24.3-r1](https://github.com/strive822/zyd-vibe-lab/releases/tag/libretv-v2.24.3-r1) · `libretv-windows.zip` | 准备 Node.js 22+，运行 `start.cmd`，打开 `http://127.0.0.1:8080`。首次登录见 [安装说明](libretv/INSTALL.md)。 |
| Pi 任务通知 | [v0.2.0-r1](https://github.com/strive822/zyd-vibe-lab/releases/tag/pi-task-notify-v0.2.0-r1) · `pi-task-notify-windows.zip` | 解压后用 Pi 临时加载扩展，在 Pi 中运行 `/notify-test`。见 [安装说明](pi-task-notify/INSTALL.md)。 |
| REA | [v7.1.0-r1](https://github.com/strive822/zyd-vibe-lab/releases/tag/rea-v7.1.0-r1) · `rea-windows.zip` | 运行 `prepare.cmd`，按 [安装说明](rea/INSTALL.md) 解包已校验的 npm 归档并运行 CLI 帮助。 |
| Agent 技能合集 | [v1.0.0-r7](https://github.com/strive822/zyd-vibe-lab/releases/tag/skills-v1.0.0-r7) · `skills.zip` | 按 [安装说明](skills/INSTALL.md) 将选用的技能目录放入对应宿主。 |
| 今日待办 | [v1.0.0-r1](https://github.com/strive822/zyd-vibe-lab/releases/tag/today-todo-v1.0.0-r1) · `today-todo-windows.zip` | 准备 Node.js 18+，运行 `start.bat`，打开终端显示的地址。见 [安装说明](today-todo/INSTALL.md)。 |
| 翻译与图片取字 | [v0.1.0-r1](https://github.com/strive822/zyd-vibe-lab/releases/tag/translate-ocr-v0.1.0-r1) · `translate-ocr-windows.zip` | 在 Windows x64 解压到可写目录，运行 `TranslateOcr.exe`。见 [安装说明](translate-ocr/INSTALL.md)。 |
| Windows-MCP | [v0.9.1-r5](https://github.com/strive822/zyd-vibe-lab/releases/tag/windows-mcp-v0.9.1-r5) · `windows-mcp-windows.zip` | 运行 `prepare.cmd` 和 `app\install.cmd`，再按 [安装说明](windows-mcp/INSTALL.md) 把 `app\start.cmd` 接入宿主。 |
| yt-dlp | [v2026.12.06-r2](https://github.com/strive822/zyd-vibe-lab/releases/tag/yt-dlp-v2026.12.06-r2) · `yt-dlp-windows.zip` | 运行 `prepare.cmd`，从 `app/` 使用 `yt-dlp.exe`。见 [安装说明](yt-dlp/INSTALL.md)。 |

固定记录见 [仓库 Release 清单](releases.json) 和 [CodeGraph 上游锁](codegraph/upstream.json)。
