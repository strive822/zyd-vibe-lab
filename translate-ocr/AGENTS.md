# translate-ocr 项目约定

开发说明以本目录为准，发布使用仓库根目录的 [交付规范](../docs/AGENT_DELIVERY_STANDARD.md)。原始需求在 [需求.md](../docs/translate-ocr/需求.md)。`source/` 保存 WPF 客户端和 OCR 子进程入口。发布 ZIP 只收取自包含结果、使用说明和许可。

## 在 Windows x64 构建

安装 `global.json` 指定的 .NET SDK，使用 Python 3.12 和 PowerShell。从仓库根目录运行下列命令，`$buildRoot` 指向仓库外的空目录。

```powershell
$buildRoot = Join-Path $env:USERPROFILE '.codex/.tmp/translate-ocr-build'
Push-Location translate-ocr
dotnet restore source -r win-x64 --locked-mode -p:SelfContained=true -p:DisableTransitiveFrameworkReferenceDownloads=true --artifacts-path "$buildRoot/obj"
dotnet publish source -c Release -r win-x64 --self-contained --no-restore -p:DisableTransitiveFrameworkReferenceDownloads=true -p:DebugType=None --artifacts-path "$buildRoot/obj" -o "$buildRoot/prepared/translate-ocr"
$sdk = Split-Path (Get-Command dotnet -CommandType Application).Source
$notices = New-Item -ItemType Directory -Force "$buildRoot/prepared/translate-ocr/licenses/dotnet"
Copy-Item "$sdk/LICENSE.txt","$sdk/ThirdPartyNotices.txt" $notices.FullName
Pop-Location
python scripts/package_projects.py --project translate-ocr --prepared "$buildRoot/prepared" --output "$buildRoot/release"
```

首次构建从 NuGet 恢复锁定的 OCR 包及 SDK 对应的自包含运行时。运行版包含 OCR 和 .NET，无需安装 SDK 或额外下载模型。构建产物、个人配置、缓存和验收工作目录留在 Git 外。版本和上游来源以 [upstream.json](upstream.json) 及 NuGet lock 为准。

## 验收

- Windows OCR 回归检查使用 `python translate-ocr/tests/ocr_smoke.py <自包含程序路径>`。测试依赖 Pillow 13.0.0。它用合成混排图验证三个易混编号和中英文文本，并检查字符框。
- 使用便携包在隔离目录实际启动。按 [INSTALL.md](INSTALL.md) 从打开文件、粘贴位图和拖入文件三条路径逐字核对三个编号。补测拍正的印刷文字图片以及同一行中的部分选字。
- 用本地模拟服务记录默认和改动后发出请求的时刻，核对继续输入、清空、旧响应较新响应晚到、纯数字、链接、相同语言和未得到译文。用实际服务复核中译英、英译中和混排，检查否定、币种金额及编号语义。
- 测量完全退出后启动、常驻时快捷键可输入的时间，以及托盘关闭一分钟后的进程私有工作集。自启测试记录设置是否写入和撤销本程序的登录项。用户负责主观判断启动体验。
