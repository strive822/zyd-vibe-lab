---
name: rufast-anything
description: 对用户选定的项目依次应用 Rust Anything 和 Fast Anything。先完成约定范围内的 Rust 工作并验收，再分析性能热点并验证优化效果。随技能提供 Windows x64 执行工具。
---

# Rufast-Anything

对选定项目按以下顺序执行。用户只要求检查或规划时，仅审查或规划这条流程。

Windows x64 使用本技能自带的 `bin/windows-x64/rust-anything.exe` 和 `bin/windows-x64/fast-anything.exe`。以当前 `SKILL.md` 所在目录解析这两个路径，在目标项目的工作目录中运行。下文和上游指南里的同名命令均指这两个程序。脚本或子进程需要按名称查找命令时，仅在该次执行的进程环境中把内置工具目录置于 PATH 首位。直接调用 CLI 即可使用两阶段流程，无需另装上游 skill 或注册 MCP。

## 1. Rust Anything

读取 [Rust 工作流](references/rust-anything/workflow.md)，根据项目现状和用户目标选择其中适用的方法。保留用户要求的功能、接口和兼容行为。迁移以原实现的行为为基准，按单元核对 `diff` 和 `gate`。整应用迁移还须完成未决义务检查、`app lift` 和整应用回放。上游支持的从零新建流程按用户批准的 CLI 规格运行 `spec check`。

遇到可恢复的问题，依据失败用例或诊断在授权范围内修复并复验。遵守上游由用户批准的事项。只有合理修复仍无法通过，或需要用户作决定时才询问。记录验收证据，选定范围全部通过后直接进入第二阶段。

## 2. Fast Anything

读取 [Fast 工作流](references/fast-anything/workflow.md)，按 Rust 阶段完成后的实际启动方式检查每个约定的运行入口。对受支持的运行时，用代表性负载测量热点，录制真实调用，移植适合的函数，回放验证通过后再启用并测速。

交付 Rust 验收结果、Fast 的单次调用与端到端测量，以及撤销切换的方法。扫描后没有合适热点时，报告扫描结果。上游不支持某个入口（包括纯 Rust 入口）时，记录不适用的依据。缺少工具或负载导致无法测量时，标明未验证。

编译和测量按当前项目核实 Rust 工具链、源语言运行时和项目依赖。其他平台需要该平台对应的 CLI。源码提交、内置文件校验值和许可证见[上游来源](references/sources.md)。
