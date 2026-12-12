# 安装 Agent 技能合集

## 给人：下载和使用

1. 打开 [技能合集 v1.0.0-r7](https://github.com/strive822/zyd-vibe-lab/releases/tag/skills-v1.0.0-r7)，下载 `skills.zip` 和 `SHA256SUMS.txt`。
2. Windows 可用 `Get-FileHash -Algorithm SHA256 skills.zip`，macOS 可用 `shasum -a 256 skills.zip`，Linux 可用 `sha256sum skills.zip`。比对同名文件的 SHA-256 后解压到新目录。
3. 将选用的技能目录整体放入目标宿主使用的技能目录，保留 `SKILL.md` 和引用文件。已有同名技能时先保留旧目录。新开宿主会话，核实技能可选或可调用。
4. `playwright-cli` 需要目标宿主可运行 Playwright CLI。`teach` 显式调用即可独立使用，和 `Humanizer-zh` 一起安装时可在润色已有课文时引用。

5. `clean-agent-tmp` 用于 Windows，固定目录的清理脚本需要 PowerShell 7。`sync-zyd-vibe-lab` 只维护本仓库，发布和部署按本轮或已有授权执行。
6. `rufast-anything` 随 ZIP 提供两个 Windows x64 CLI。安装后可分别运行 `bin/windows-x64/rust-anything.exe --version` 和 `bin/windows-x64/fast-anything.exe --version` 验证。

## 给 Agent：使用或安装

```text
请从 https://github.com/strive822/zyd-vibe-lab 的 skills 项目下载我指定的技能。先读 skills/INSTALL.md 和 releases.json，按固定标签、大小与 SHA-256 校验 ZIP 和校验清单。复用已有的同一份技能，按我要求的宿主和权限安装或试用，报告实际加载结果。
```

保持单个技能目录结构完整。修改现有宿主安装前先核对该宿主的目录与已有版本，保留原件。
