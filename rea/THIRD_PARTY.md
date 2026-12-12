# REA：来源、版本与许可

- 运行包固定为 npm [rea-agents 7.1.0](https://registry.npmjs.org/rea-agents/-/rea-agents-7.1.0.tgz)，字节和 SHA-256 见 assets.json。
- 上游 [rea-agents-7.1.0](https://github.com/morluto/rea/tree/rea-agents-7.1.0) 提交为 `57fb885602b99388366fd3a55d2c0dbf3ac12ac3`，下载包另经 npm SHA-512 完整性校验。上一固定版为 `fc6867c5145d81031fe7637a56b75e4b720f20c9`（7.0.0）。
- MIT；保留 profile/LICENSE 与包内 LICENSE、THIRD_PARTY_NOTICES、licenses。
- 包的 Node engines 为 `^22.23.4 || ^24.22.1 || >=26.12.1`。当前未追踪未发布主线，不自动安装分析引擎或运行 setup。
- 本地修改为固定下载、核验与使用入口；保留 setup 先展示改动计划、保护其他宿主配置和只分析授权目标的边界。
