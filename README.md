# zyd-vibe-lab

zhongyudi 的 13 个独立项目。仓库保存源码、测试、配置模板、锁文件与许可证。CodeGraph 使用上游官方 Release，其余项目的成品使用本仓库 GitHub Release。Git 提交与标签保留，本仓库为每个自发成品的项目保留当前一版 Release。

## 项目与下载

| 项目 | 用途 | 源码 | 成品形式 | 给人 / 给 Agent | 下载 |
| --- | --- | --- | --- | --- | --- |
| [agent-desktop](agent-desktop/README.md) | 通过无障碍接口操作桌面应用 | [上游源码](agent-desktop/source/) | Windows x64 CLI 和 MCP 便携包 | [安装与验证](agent-desktop/INSTALL.md) | [Release](https://github.com/strive822/zyd-vibe-lab/releases/tag/agent-desktop-v1.3.1-r1) |
| [CodeGraph](codegraph/README.md) | 本地代码知识图谱与 Agent MCP | [上游源码](codegraph/source/) | Windows CLI 和 MCP 便携包 | [安装与验证](codegraph/INSTALL.md) | [上游 Release](https://github.com/colbymchenry/codegraph/releases/tag/v1.6.6) |
| [岛仔 Daozai](daozai/README.md) | Windows 顶部信息岛 | [Rust 应用源码](daozai/src/) | Windows 安装器 | [安装与验证](daozai/INSTALL.md) | [Release](https://github.com/strive822/zyd-vibe-lab/releases/tag/daozai-v0.6.66-r4) |
| [三资产定投计算器](dca-calculator/README.md) | 三资产定投权重计算 | [前后端源码](dca-calculator/) | 网页启动包（前端已构建） | [安装与验证](dca-calculator/INSTALL.md) | [Release](https://github.com/strive822/zyd-vibe-lab/releases/tag/dca-calculator-v1.0.0-r2) |
| [飞鼠格式](flyingmouse-format/README.md) | 离线文件格式转换 | [应用源码](flyingmouse-format/) | 官方安装器联网安装入口 | [安装与验证](flyingmouse-format/INSTALL.md) | [Release](https://github.com/strive822/zyd-vibe-lab/releases/tag/flyingmouse-format-v0.8.3-r1) |
| [毕业论文工作流](graduation-thesis-workflow/README.md) | 论文研究、写作与交付工作流 | [技能与脚本](graduation-thesis-workflow/) | Codex / Claude Code / Pi / WorkBuddy 技能包 | [安装与验证](graduation-thesis-workflow/INSTALL.md) | [Release](https://github.com/strive822/zyd-vibe-lab/releases/tag/graduation-thesis-workflow-v0.5.0-r1) |
| [LibreTV](libretv/README.md) | 视频聚合搜索与播放 | [应用源码](libretv/source/) | 网页生产运行包 | [安装与验证](libretv/INSTALL.md) | [Release](https://github.com/strive822/zyd-vibe-lab/releases/tag/libretv-v2.24.0-r2) |
| [Pi 任务通知](pi-task-notify/README.md) | Pi 完成、出错与等待通知 | [扩展源码](pi-task-notify/extensions/) | Pi 宿主扩展包 | [安装与验证](pi-task-notify/INSTALL.md) | [Release](https://github.com/strive822/zyd-vibe-lab/releases/tag/pi-task-notify-v0.2.0-r1) |
| [REA](rea/README.md) | Agent 逆向分析工具入口 | [准备脚本与上游锁](rea/) | 固定版本 CLI 联网准备包 | [安装与验证](rea/INSTALL.md) | [Release](https://github.com/strive822/zyd-vibe-lab/releases/tag/rea-v6.10.1-r1) |
| [今日待办](today-todo/README.md) | 电脑与手机共用待办清单 | [应用源码](today-todo/) | 零依赖 Node 网页启动包 | [安装与验证](today-todo/INSTALL.md) | [Release](https://github.com/strive822/zyd-vibe-lab/releases/tag/today-todo-v1.0.0-r1) |
| [翻译与图片取字](translate-ocr/README.md) | 中英自动翻译与原图拖选复制 | [WPF 应用源码](translate-ocr/source/) | Windows x64 便携包 | [安装与验证](translate-ocr/INSTALL.md) | [Release](https://github.com/strive822/zyd-vibe-lab/releases/tag/translate-ocr-v0.1.0-r1) |
| [Windows-MCP](windows-mcp/README.md) | Agent 的 Windows 桌面与文件操作 | [准备脚本与上游锁](windows-mcp/) | MCP 服务联网准备包 | [安装与验证](windows-mcp/INSTALL.md) | [Release](https://github.com/strive822/zyd-vibe-lab/releases/tag/windows-mcp-v0.9.0-r2) |
| [yt-dlp](yt-dlp/README.md) | 视频与音频下载 | [准备脚本与上游锁](yt-dlp/) | CLI 工具链联网准备包 | [安装与验证](yt-dlp/INSTALL.md) | [Release](https://github.com/strive822/zyd-vibe-lab/releases/tag/yt-dlp-v2026.11.23-r2) |

yt-dlp、Windows-MCP、REA 的本地准备代码与固定上游来源保存在对应目录；完整上游项目按锁定来源取得。其他项目在仓库内保存应用、技能或扩展源码。各项目的 INSTALL.md 都含“给人”和“给 Agent”两部分。

## 按需求选择

| 想做什么 | 项目与具体入口 |
| --- | --- |
| 通过无障碍接口读取和操作桌面应用 | [agent-desktop](agent-desktop/README.md)，支持 CLI 和 Codex MCP。 |
| 让 Agent 查代码符号、调用路径和改动影响 | [CodeGraph](codegraph/README.md)，支持 CLI 和 MCP。 |
| 桌面常驻信息、专注、饮水与轻量收集 | [岛仔功能一览](daozai/README.md#功能一览)：音乐歌词、待办、日历邮件、三类内容暂存、AI 额度和系统提示。 |
| 对照长期均线计算三资产投入比例 | [定投计算器](dca-calculator/README.md#你会得到什么)：SMA800、两套模型和金额分摊，展示来源与时间，不执行交易。 |
| 把图片、Office、PDF 或音视频转成另一种格式 | [飞鼠格式](flyingmouse-format/README.md#功能导航与本仓库交付范围)：本地转换、批量队列、PDF/OCR、命令行与 Agent 入口。 |
| 从学校要求和真实材料开始推进毕业论文 | [论文工作流](graduation-thesis-workflow/README.md#从材料到交付的工作过程)：访谈、研究设计、检索、写作审查、润色和排版交付。 |
| 聚合搜索与播放自己配置的视频来源 | [LibreTV](libretv/README.md#功能一览)：点播、剧集、历史、跳过片段及直播订阅，本机运行。 |
| Pi 在后台完成、出错或等确认时提醒 | [Pi 任务通知](pi-task-notify/README.md#使用场景与控制入口)：三档模式、长任务心跳、多项目通知。 |
| 理解已有应用的实现并保留证据 | [REA](rea/README.md#功能与使用范围)：JS/Electron、原生二进制等分析入口，按目标准备相应引擎。 |
| 电脑与手机在同一局域网共用清单 | [今日待办](today-todo/README.md#功能一览与使用边界)：多行添加、编辑、完成、删除撤销与本地保存。 |
| 粘贴文本后自动翻译，或在原图上拖选文字 | [翻译与图片取字](translate-ocr/README.md)，支持可调停输延迟和本地中英 OCR。 |
| 让 Agent 操作 Windows 现有软件 | [Windows-MCP](windows-mcp/README.md#能让-agent-做什么)：截图、控件树、鼠标键盘、窗口与文件工具，需接入宿主。 |
| 取得链接对应的视频、音频或格式清单 | [yt-dlp](yt-dlp/README.md#功能与常见用法)：格式选择、音轨提取、FFmpeg 后处理与固定工具链。 |

每个项目页分别说明功能、典型用法、环境要求和边界。应用、扩展、技能和联网准备包采用各自的安装方式；“下载成功”“环境准备好”“宿主已接入”“真实任务通过”分别核验。

## 直接让 Agent 帮你使用

先选项目，把对应提示词交给你常用的 Agent。它可以按实际能力选择本机命令、浏览器、桌面、MCP 或直接读取技能。云端和本机处于不同设备时，由有访问权限的设备完成本机操作。[通用安装与操作入口](INSTALL.md#按-agent-能力选择入口)

**agent-desktop**

```text
请用 https://github.com/strive822/zyd-vibe-lab 里的 agent-desktop。先读该项目 INSTALL.md，核验 Windows x64 成品。能执行命令时用 --version 与只读 list-windows。只有我要求且客户端能运行本机 stdio 时才接入 MCP。
```

**CodeGraph**

```text
请用 https://github.com/strive822/zyd-vibe-lab 里的 codegraph 查询我指定的代码。先读该项目 INSTALL.md，复用已核验的同版本 CLI 或下载固定官方包。可直接用 CLI 查询已建索引项目，需要新增索引或接入 MCP 时按我给出的授权执行。
```

**岛仔 Daozai**

```text
请用 https://github.com/strive822/zyd-vibe-lab 里的 daozai。先读该项目 INSTALL.md。先核对已装个人版和路径。需要安装时校验固定 Release，再从开始菜单启动，用顶部信息岛和单一进程验收。可通过桌面操作或指导我完成界面步骤。
```

**三资产定投计算器**

```text
请用 https://github.com/strive822/zyd-vibe-lab 里的 dca-calculator。先读该项目 INSTALL.md。从固定 Release 校验成品，复用已有实例或按说明启动。本机打开计算器，核对 /api/health 后再用我提供的参数做计算。
```

**飞鼠格式**

```text
请用 https://github.com/strive822/zyd-vibe-lab 里的 flyingmouse-format。先读该项目 INSTALL.md。复用现有安装，在界面转换或直接用 FlyingMouse Format.exe --cli。先查支持的目标格式，再把结果输出到新目录并保留原文件。
```

**毕业论文工作流**

```text
请用 https://github.com/strive822/zyd-vibe-lab 里的 graduation-thesis-workflow。先读该项目 INSTALL.md。按宿主导入已校验的技能包。没有专用包或技能入口时，直接读取解压后的 graduation-thesis/SKILL.md。已有论文从原项目续做，引用文献先查权威出处。
```

**LibreTV**

```text
请用 https://github.com/strive822/zyd-vibe-lab 里的 libretv。先读该项目 INSTALL.md。校验固定运行包，按本机实际端口打开页面并读取 /api/status。已有密码和设置继续使用，实际播放只用我授权的来源。
```

**Pi 任务通知**

```text
请用 https://github.com/strive822/zyd-vibe-lab 里的 pi-task-notify。先读该项目 INSTALL.md。确认本机有 Pi，在 Pi 中用 pi -e 临时加载已校验的扩展，再用 /notify-test 验证通知。需要持久安装时按我给出的授权执行。
```

**REA**

```text
请用 https://github.com/strive822/zyd-vibe-lab 里的 rea。先读该项目 INSTALL.md。先核验固定 npm 包，并通过项目说明的 --help 路径验证 CLI。只在我明确要求时配置宿主或准备所需引擎。
```

**今日待办**

```text
请用 https://github.com/strive822/zyd-vibe-lab 里的 today-todo。先读该项目 INSTALL.md。复用已有服务或按说明启动 start.bat，先用 GET /api/health 确认可用。按我的要求查看或更新待办，验证写入和重启时用隔离数据。
```

**翻译与图片取字**

```text
请用 https://github.com/strive822/zyd-vibe-lab 里的 translate-ocr。先读该项目 INSTALL.md，核验并运行 Windows 便携版，用合成素材验证停输自动翻译和原图拖选复制。
```

**Windows-MCP**

```text
请用 https://github.com/strive822/zyd-vibe-lab 里的 windows-mcp。先读该项目 INSTALL.md。从 Windows 端准备并安装已核验的运行包。仅在我要求接入时将 app/start.cmd 注册为本机 stdio 服务，并在目标会话核对可用工具。
```

**yt-dlp**

```text
请用 https://github.com/strive822/zyd-vibe-lab 里的 yt-dlp。先读该项目 INSTALL.md。校验固定版本工具链。先在 app/ 检查 yt-dlp.exe --version，再按需求列出有权处理的链接格式或下载到新目录。
```

## 开发与维护

开发才需要取得源码。机器可读的固定版本、附件大小和 SHA-256 见 [releases.json](releases.json)。有仓库副本的 Agent 可运行 `python scripts/get_release.py --project <项目名> --destination <仓库外的新下载目录>`；输出 JSON，下载并核验，不安装或启动。

`python scripts/agent_entry_policy.py`、`python -m unittest discover -s scripts/tests -v`、`python scripts/check_repository.py` 是根检查。打包命令与发布顺序见 [交付规范](docs/AGENT_DELIVERY_STANDARD.md)。构建缓存和下载的程序不进 Git。

计算器只做计算，不执行交易。论文工作流不保证毕业或检测分数。第三方内容保持原许可证与署名，具体来源见各项目 THIRD_PARTY / LICENSE。
