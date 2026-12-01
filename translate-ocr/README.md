# Windows 翻译与图片取字

translate-ocr 提供中英自动翻译和本地图片取字。文本停输 1 秒后自动翻译，延迟可在设置中调整。图片可打开、粘贴或拖入，识别后直接在原图上拖选文字，按 `Ctrl+C` 复制。

- 文本可自动选择中译英或外文译简体中文，也可手选中英目标。默认使用 MyMemory 翻译，也支持已有的 OpenAI 兼容 API。
- 本地 PP-OCRv6 识别中英文印刷文字。对条件适合的编号再按原图字形复核 `0/O` 和 `I/1/l`。原图分辨率、字体和成像会影响可辨识性。
- 默认 `Ctrl+Alt+T` 唤起窗口。托盘常驻和登录后自启可分别开启。

[下载、校验和启动](INSTALL.md) · [源码构建与测试](AGENTS.md) · [第三方许可](THIRD_PARTY_NOTICES.md)

## 直接让 Agent 帮你使用

```text
请用 https://github.com/strive822/zyd-vibe-lab 里的 translate-ocr。先读该项目 INSTALL.md，核验 Windows x64 便携包，在独立目录实际启动窗口。用合成文本或图片分别验证自动翻译、原图拖选和剪贴板结果。已有配置和数据留在原目录。需要 API 密钥时由我在设置中填写。
```
