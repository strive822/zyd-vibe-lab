# 来源、许可与个人修改

| 内容 | 固定来源 | 处理 |
| --- | --- | --- |
| 岛仔 Daozai | [Renly1994/xiaotang-daozai](https://github.com/Renly1994/xiaotang-daozai/tree/7df9a1db849df8ad086c5dd05014edc05b0cac18)，v0.6.77 commit `7df9a1db849df8ad086c5dd05014edc05b0cac18` | MIT，保留原作者“小唐的Token and Daozai contributors”及 [LICENSE](LICENSE)；个人整合源快照 `07022995c16ab65353c11d38b61e1120ce5c18ef`，本仓库按目录跟踪后续修改 |
| AI 品牌图标 | Lobe Icons commit `ea434b96e75813517b377825e01c0df61dee8836`，`packages/static-svg/icons/zai.svg` 等 | MIT，出处与许可见 [图标说明](assets/ai-icons/README.md) |
| 本地 vendor 补丁与其他素材 | eframe、egui 和 egui-wgpu 0.31.1、imap 2.4.1、imap-proto 0.10.2、ureq 2.12.1 | 保留原 license；见 [依赖说明](docs/DEPENDENCIES.md)、[第三方声明](THIRD_PARTY_NOTICES.txt) 和各 vendor 目录 |

个人修改包含八家额度整合、暂存站修复、整岛拖动、顶栏信息入口、饮水/待办/日历显示及 GLM Z 标修正。具体行为与验证边界见 [交付记录](docs/RELEASE-0.6.50-personal.md)。README/INSTALL 与恢复脚本是本合集的使用入口，不将第三方项目冒充为自研项目；版权与商标仍归各权利人。

新增恢复脚本、包装测试及使用入口文档采用 MIT，Copyright (c) 2026 zhongyudi；原项目和第三方许可不变。

未复制本机真实配置、凭据、审查副本、临时日志或含本机路径的交接文档。原应用内作者支持入口及素材保持上游内容。

原生拖入使用现有锁定依赖 windows-rs 0.58.0（MIT / Apache-2.0），按 Microsoft 的 [Shell 数据格式](https://learn.microsoft.com/en-us/windows/win32/shell/clipboard) 和 [RegisterDragDrop](https://learn.microsoft.com/en-us/windows/win32/api/ole2/nf-ole2-registerdragdrop) 协议实现；支持 CF_HDROP、Unicode、PNG/DIB/位图与 FileGroupDescriptorW/FileContents。参考了 winit 0.30.13 的 `src/platform_impl/windows/drop_handler.rs` 的接口边界（MIT / Apache-2.0），没有复制其代码或修改全局依赖缓存。实现位于 `src/native_drop.rs`，替换只需撤销窗口注册并恢复 winit 的拖放开关。

文件夹仍走暂存站原有缩略图队列。隔离候选从 [上游 1287316](https://github.com/Renly1994/xiaotang-daozai/commit/12873165fa22651261c8360220aba7288c81ade6) 三方合入 src/icons.rs 的文件夹系统图标修复，沿用本项目 MIT LICENSE。当时的完整上游基线为 v0.6.50。

### r8 部分同步

从 [上游 1c7702f](https://github.com/Renly1994/xiaotang-daozai/commit/1c7702f41547b3147e85be7022ce21dcbb4ff72b) 单独合入静止播放图标的绘制修复及光栅回归用例。当时的完整上游基线为 v0.6.50。随后在 v0.6.65 基线上继续维护个人功能。

### v0.6.65-r2 个人差异

个人版移除了上游 v0.6.65 的 `src/clipboard.rs` 历史记录模块、设置入口和暂存站剪贴板分栏。后续合入上游改动时继续排除这项功能。暂存收集和「已复制」提示仍由 `src/collect.rs` 提供。旧设置键自动忽略，已保存的 `clipboard.json` 留在原处供回退。回归测试覆盖两个界面入口、旧历史文件保留、暂存收集和复制提示。

### v0.6.66 个人版合入

上一完整基线为 v0.6.65（`11c52336d594d24bebc1bec865ab375626ca1e0f`）。新版设置仍保留个人暂存、日历图标偏好、位置和独立邮件/额度开关。暂存设置接入「待办与暂存」的新布局，排除 `src/extras.rs` 中重引入的剪贴板历史入口、`src/main.rs` 中对应的后台启动和 `src/ui_tests.rs` 中旧历史分栏用例。沿用现有个人更新入口，只接入 30 秒重复检查间隔与网络错误分类。原生滚轮交接与 60 帧动画改动接入既有停靠、穿透键及原生拖放。顶部极简细条继续接受收起态横拖和双击右键居中，排除上游在该位置的自动穿透；侧边极简细条保留上游自动穿透。新增 `vendor/egui-wgpu` 来源为上述固定上游树，双许可证沿用同版 egui。

### v0.6.66-r5 日照修复

从上游提交 `6a5abe051fbc3f369c2ec2c875b5b42ec835a25b` 独立纳入 `src/weather_ui.rs` 的夏令时回拨处理及测试。个人版 0.6.66 的天气页用该时间计算日照倒计时和昼夜条。上游完整同步基线仍为 v0.6.66。

### v0.6.74-r1

- 完整上游目标为 `5cf28e37b3f9b70b10c970c0ce01e6bb0b99ad3f`。保留个人暂存索引、收集和拖放入口、更新通知及个人版交付边界。上游 ZCode 改用 GLM 套餐 Key 的路径，旧账号仍可保留原设置并重新连接。
- 旧 WorkBuddy 手动请求头及 GLM、DeepSeek 密钥继续由原来的本机安全存储读取。手动重连先验证服务响应再保存；账号切换与删除先记录需清理的旧凭据引用。

### v0.6.75-r1

- 上一完整基线为 v0.6.74（5cf28e37b3f9b70b10c970c0ce01e6bb0b99ad3f）。当前基线为 v0.6.75（8f8652d648d8b944fd3d4bf24fa0371b3a643a63）。合入自定义穿透键、游戏全屏隐藏、页框交互、托盘入口、通知与无线接收器更新。
- 保留个人暂存索引、原生拖放和旧账号凭据兼容。延续 v0.6.65-r2 的剪贴板历史排除约定，合入独立的托盘入口。
- 用户已确认纳入划词、指定额度账号读取、数据提交、启动已选应用四项插件能力。实际授权由用户在宿主逐项选择，插件声明不能使这些权限自动生效。
- HTTPS 插件沿用公网访问范围。划词限于焦点控件，已获授权的应用文件发生变化后须重新授权。宿主在连接建立后核对授权状态，并独立保存服务端接受提交的结果。

### v0.6.75-r2 旧版交互恢复

以 `ff8f9ecd` 的个人版入口和交互用例为依据，恢复按常驻图标展开目标模块、按账号图标选择额度、暂存站与其他常驻入口、排序兼容以及日历图标选项。使用当前布局、插件入口和页框动画。保留上游可配置穿透键作为统一设置，拖放继续走原生投放和穿透路径。

### v0.6.76-r1

- 从 8f8652d648d8b944fd3d4bf24fa0371b3a643a63 升级到 b3df39ee4a176d1000a89a543469a4443e7f17fd。待办原位编辑、呼出快捷键、CalDAV 只读同步和本地 MCP 使用上游实现。保留常驻入口、额度账号直达、日历图标、双击右键居中、旧账号兼容及原生拖放。
- 沿用个人版对独立剪贴板历史的排除。新任务日历服务独立于上游剪贴板监听，保留暂存站收集。圣诞桌面组件来源与 Apache-2.0 许可见 [上游记录](vendor/xiaotang-xmas/UPSTREAM.md)。
- MCP 配置复制沿用岛内复制标记，避免再次进入暂存。Antigravity 优先使用上游分组，旧缓存仍展示不可用窗口，写入时保留旧版可读字段。

### v0.6.76-r2

个人交互调整。收起、展开过渡和展开后的空白区域都可拖岛。按下时区分控件与空白区域，沿用上游跨屏停靠、日期时间把手和位置保存逻辑。

### v0.6.77-r1

- 合入时光岛、宠物动画、温度采集器、插件文件授权和暂存工具。新增识别与文字处理使用个人版暂存卡片，保留原拖出格式和采集开关，不新增剪贴板历史。依赖许可见 THIRD_PARTY_NOTICES.txt。
