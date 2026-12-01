# 我的 REA 使用入口

保留 rea-agents 7.0.0 npm 发布包使用方式。当前没有已确认的个性化 Agent 接入配置，因此恢复只准备包和说明，不自动执行 setup 或安装分析引擎。

在包含已校验 tgz 的新 `app/` 目录中，用 Windows PowerShell 解包并查看帮助。

```powershell
tar.exe -xf ./rea-agents-7.0.0.tgz
node.exe ./package/scripts/rea.mjs --help
```

需要接入宿主时，可运行 setup 向导，先查看宿主配置和引擎安装计划，再由用户确认。

```powershell
npm.cmd exec --package="./rea-agents-7.0.0.tgz" -- rea setup
```

Node 版本须满足 `^22.23.4 || ^24.22.1 || >=26.12.1`。WSL 使用对应环境中的 Node/npm 和配置。实际分析能力以所选引擎与目标验证为准。

保留包内 LICENSE、THIRD_PARTY_NOTICES 和 licenses。当前 npm 包的构建来源为 `fc6867c5145d81031fe7637a56b75e4b720f20c9`，字节数与 SHA-256 见资产锁。

仅分析有权处理的目标；区分观察、推断和未知项；保留证据出处。不要自动安装/升级无关 Node、Java、Ghidra 或其他引擎，不宣称具备未实测的原生反编译能力。
