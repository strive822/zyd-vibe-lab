# translate-ocr 安装和验收

## 给人：下载后运行

1. 从 [translate-ocr v0.1.0-r1 Release](https://github.com/strive822/zyd-vibe-lab/releases/tag/translate-ocr-v0.1.0-r1) 下载 `translate-ocr-windows.zip` 和 `SHA256SUMS.txt`。
2. 在下载目录运行 `Get-FileHash -Algorithm SHA256 .\translate-ocr-windows.zip`。确认结果与清单中该文件对应的 SHA-256 相同。
3. 解压到有写权限的新目录，双击其中的 `translate-ocr\TranslateOcr.exe`。便携版面向 Windows x64，内含 .NET 运行时和 OCR 模型。
4. 在「图片取字」打开、粘贴或拖入图片，等状态栏提示后在原图上拖选一段文字，按 `Ctrl+C`。把剪贴板粘贴到文本框，逐字核对 `O0O0`、`I1l` 或 `AB-0O105`。在「文本翻译」输入合成句子，停输约一秒后查看译文。
5. 在「设置」修改停输延迟、服务、快捷键、托盘或开机自启。联网翻译会把原文发给所选服务，图片在本机识别。默认 MyMemory 有公开服务额度。使用自己的兼容 API 时填写 HTTPS 地址、模型和密钥，密钥由当前 Windows 用户的 DPAPI 保护。

更新时先退出正在运行的旧版，再解压到新目录。可复制旧版的 `data/` 保留设置，同一 Windows 用户才能解开密钥。托盘常驻时从图标菜单「退出」。移动或移除旧目录前，先在旧版设置里关闭它的登录自启。

## 给 Agent：核验便携软件

```text
请按 https://github.com/strive822/zyd-vibe-lab 的 translate-ocr/INSTALL.md 验证当前 Windows 便携版。使用 releases.json 中的固定 tag、字节数和 SHA-256，解压到独立目录，走实际窗口和剪贴板验证。我会在需要时自行填写 API 密钥。
```

优先确认已有安装和实际程序路径。测试使用独立目录及合成素材，翻译使用用户允许提交给服务的文本。分别报告下载、窗口启动、识别复制、自动翻译与系统集成；仅在被要求时更改托盘、开机启动或现有实例的持久状态。验收结束正常关闭测试实例。
