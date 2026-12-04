# Windows 安装线索

这些是定位起点。执行时核对实际入口、版本和项目当期安装说明。

- **岛仔（daozai）**：检查 `%LOCALAPPDATA%/Programs/Daozai/daozai.exe` 和实际快捷方式。用个人版交付记录、安装说明和成品哈希区分同版本的不同修订。常规升级按用户已有授权执行，保留安装前备份及定制功能验收；确实只能由用户验证的交互单独记录待验收。
- **飞鼠（flyingmouse-format）**：检查 `%LOCALAPPDATA%/Programs/FlyingMouse Format/FlyingMouse Format.exe` 和快捷方式。历史上现装曾落后于仓库。分清官方原版安装器、本仓库的下载校验入口和将来可能定制的应用本体；核对安装产物是否包含应保留的功能。沿用已核实的安装渠道。
- **Windows-MCP（windows-mcp）**：检查 Codex 的 `~/.codex/windows-mcp/start.cmd`、Pi 的 `~/Tools/Windows-MCP/start.cmd`、实际宿主指向和相应 venv。已有安装可能是 editable 包，通过启动脚本引用源码目录。先准备独立候选，保留启动参数及环境，按实际宿主验证版本与工具接通。下载或恢复源码只证明准备完成。
- **LibreTV（libretv）**：找实际 standalone 启动入口、工作目录和监听。保留现有私有 `.env.local` 与配置；隔离验证时使用测试配置。仓库的恢复脚本用于准备源码。
- **REA（rea）**：区分 npm 包缓存、可执行入口、宿主 setup 与实际工具接通。按项目锁定制品和已核实的宿主路径验证。
- **yt-dlp**：核对真实调用的二进制或便携启动入口及其配置，区分 PATH 命中的同名程序与本仓库的便携包。核对配套 FFmpeg、Deno 及自己的启动配置。
- **CodeGraph（codegraph）**：检查 `%LOCALAPPDATA%/codegraph/current/bin/codegraph.cmd` 的实际目标、用户 PATH，以及 Codex、Pi、DeepSeek Harness 的实际注册和运行进程。分别核验固定的官方包、启动入口和重连后的宿主查询。
- **agent-desktop**：检查 `%LOCALAPPDATA%/Programs/agent-desktop/`、`~/Tools/agent-desktop/agent-desktop/` 和实际的 MCP 注册。稳定运行包的版本和哈希按 `upstream.json` 的发行包记录核对，源码开发快照的提交单独核对。
