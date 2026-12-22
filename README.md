# WordFlow 1.0.2

Windows 10/11 x64 托盘工具，用于翻译、解释和润色选中的文字。默认按一次 **Alt+3** 取词。普通复制完全交给原应用；WordFlow 不监控 Ctrl+C，只在取词需要时尝试复制，不自动粘贴或替换原文。

## 开始使用

1. 先从托盘退出旧版本。解压独立版到固定目录，双击 `WordFlow.exe`。独立版不要求预装 .NET 或 SDK。主面板默认隐藏，在任务栏右侧的隐藏图标中可找到 WordFlow。
2. 右键托盘图标，打开「设置」。选择服务商和模型，填写自己的 API Key。「测试连接」会向当前服务发送一次内容为 Hello 的模型请求，可能产生费用。点击「保存设置」。
3. 在其他应用中选中文字，按 **Alt+3**。使用主键盘数字 3，不是小键盘。已有自定义组合会沿用，如需更改请打开设置。主屏右侧面板打开后，检查或修改原文，点击「翻译」「解释」或「润色」。
4. 点击「复制结果」后自行粘贴。点击其他窗口不会收起面板。在面板获得焦点时按 Esc，或点击右上角关闭。关闭会取消当前请求，左键托盘图标可重新打开面板。

## 取词与快捷键

- 划词后按一次快捷键，选区会自动填入原文框。优先通过 Windows UI Automation 直接读取，不动剪贴板。部分控件不公开文本时，会在松开修饰键后尝试向原窗口发送一次 Ctrl+C；这与普通复制一样会更新系统剪贴板。仅接收来自原应用的新文本，不清空剪贴板，也不会自动粘贴。
- 前台已切换时中止取词。已识别的密码框不取词，常见终端跳过模拟复制。受保护的内容、管理员窗口、远程桌面或不支持复制的软件可能无法读取。
- 在「设置 → 取词快捷键」中点击输入框，直接按新组合。支持 Ctrl、Alt、Shift、Win 搭配字母、数字、空格或 F1 至 F11。保留常用编辑快捷键。暂停期间不占用热键。
- 启动或恢复时若首选快捷键已被占用，依次尝试 `Ctrl+Alt+J`、`Ctrl+Alt+Shift+W`、`Ctrl+Alt+F9`。将鼠标悬停在托盘图标上可查看生效的组合。打开设置并保存可将备用键设为首选，否则下次启动会重试原组合。手动修改为已占用的组合时会提示冲突并保留当前可用的快捷键。
- 面板在主屏工作区内滑入，跟随系统动画偏好。重复取词原地更新。输入上限为 12,000 个 UTF-16 代码单元。编辑原文、取新词或停止生成会取消旧请求，不保证已发送的请求不计费。
- 设置内可选或输入源语言与目标语言、连续调节面板不透明度（实时预览，取消还原）、切换登录启动。移动新版程序后，保持开机启动勾选并重新保存设置，即可更新启动路径。

## 服务与数据

内置 OpenAI、DeepSeek 和通义千问。选好服务商后，在模型框中切换同一服务下的模型，也可以输入账户可用的其他模型名。自定义服务使用 OpenAI 兼容 Chat Completions，填写 HTTPS 基础地址或完整的 `/chat/completions` 地址。本机回环地址可用 HTTP，也可以留空密钥。

- 只有点击处理操作后，原文才会发到配置的 AI 服务。敏感资料请先脱敏。切换地址不会沿用其他接口的密钥。
- 配置保存在 `%AppData%\WordFlow\settings.json`。API Key 使用 Windows DPAPI 按当前用户加密。旧版单一密钥按原地址迁移。不要分享配置文件。
- 完成的原文与结果默认以**明文**保存在 `%AppData%\WordFlow\history.json`，最多 200 条。可关闭「保留本机历史记录」，已有记录不会自动删除。历史窗口支持搜索、查看全文、复制和清空全部。
- 已在运行时再次启动会提示从托盘打开。要完全退出请使用托盘右键菜单「退出」。

应用使用的三条 AI 提示词及角色、图标绘图提示词见 [PROMPTS.md](PROMPTS.md)。

## 开发和验证

在 Windows x64 和 .NET 8 SDK 下从项目根目录执行：

```powershell
dotnet build WordFlow.csproj -c Release
dotnet run --project Tests/WordFlow.Tests.csproj -c Release
dotnet run --project Tests/WordFlow.Tests.csproj -c Release -- --ui
```

普通测试使用临时配置与模拟 HTTP 响应。UI 测试会短暂显示示例窗口、注册和释放测试热键，并在 `artifacts` 下生成截图。前台取词用例需要交互式桌面。额外传入 `--ui --capture` 可测试 Alt+3 按键链路，测试仅在示例编辑框处于前台时发送按键。真实第三方应用、不同缩放比例的多屏环境和实际模型账号仍需人工验收。

生成压缩单文件独立版（首次需联网下载微软运行时组件）：

```powershell
dotnet publish WordFlow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None --source https://api.nuget.org/v3/index.json -o artifacts/WordFlow-1.0.2-win-x64
```
