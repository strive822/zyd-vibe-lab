# Agent 技能合集

七个技能目录在 Git 中保存源文件。各目录的说明、署名和已有许可随源文件保留。按宿主实际读取的结构交付技能。

按 [Rufast 上游来源](rufast-anything/references/sources.md)取得两个 Windows x64 CLI，放入仓库外的 `prepared/skills/bin/windows-x64/`。从仓库根运行 `python scripts/package_projects.py --project skills --prepared <prepared目录> --output <仓库外目录>` 构建 ZIP，打包时核对两个 CLI 的 SHA-256。提交前运行仓库根的入口、包边界及源码检查。
