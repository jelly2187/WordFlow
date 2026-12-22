<p align="center">
  <img src="Assets/WordFlowIcon.transparent.png" width="84" alt="WordFlow 图标">
</p>

<h1 align="center">WordFlow</h1>

<p align="center">
  Windows 划词助手。选中文字，按 <kbd>Alt</kbd> + <kbd>3</kbd>，在屏幕右侧翻译、解释或润色。
</p>

<p align="center">
  <a href="https://github.com/jelly2187/WordFlow/releases/latest"><img alt="最新版本" src="https://img.shields.io/github/v/release/jelly2187/WordFlow?label=release&amp;color=08796e"></a>
  <img alt="Windows 10 / 11 x64" src="https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-0078D4">
  <img alt="WPF · .NET 8" src="https://img.shields.io/badge/WPF-.NET%208-512BD4">
  <a href="LICENSE"><img alt="MIT License" src="https://img.shields.io/badge/license-MIT-08796e"></a>
</p>

<p align="center">
  <a href="https://github.com/jelly2187/WordFlow/releases/latest"><strong>下载最新版</strong></a> ·
  <a href="#快速开始">快速开始</a> ·
  <a href="#常见问题">常见问题</a> ·
  <a href="PROMPTS.md">查看提示词</a> ·
  <a href="https://github.com/jelly2187/WordFlow/issues">反馈问题</a>
</p>

<p align="center">
  <img src="docs/screenshots/panel.png" width="40%" alt="WordFlow 工作窗口：编辑选中的原文，选择翻译、解释或润色，再复制结果">
  <img src="docs/screenshots/settings.png" width="51%" alt="WordFlow 设置：服务商、模型、语言、取词快捷键和不透明度">
</p>

## 功能亮点

- **按需取词**：常驻系统托盘，不监听日常的双击复制。取词后可先修改原文，再决定是否发给 AI。
- **三种处理方式**：翻译时只输出译文，解释时用简短的话说明含义，润色时保留可直接使用的成稿。
- **多种模型**：内置 OpenAI、DeepSeek、通义千问预设，也可接入兼容 Chat Completions 的自定义服务。
- **侧边面板**：从主屏右侧滑入。切到其他窗口时保持展开，再次取词原地更新。只复制结果，不自动回写。
- **可选历史记录**：按原文或结果搜索，查看全文、复制或清空。可关闭后续记录。

## 快速开始

**运行环境：** Windows 10 / 11 x64。独立版无需预装 .NET 或 SDK。使用云端模型需自备对应服务的 API Key。

1. 打开 [Releases](https://github.com/jelly2187/WordFlow/releases/latest)，下载 **`WordFlow-版本号-win-x64.zip`**，不要选 GitHub 自动生成的 `Source code`。
2. 解压到固定目录，运行 `WordFlow.exe`。默认不显示主窗口，请在任务栏右侧的系统托盘或隐藏图标中找到 WordFlow。
3. 右键图标，打开 **设置**。选择服务商和模型，填写 API Key，确认目标语言，点击 **保存设置**。
4. 在其他应用里选中一句话，按 <kbd>Alt</kbd> + <kbd>3</kbd>（主键盘数字 3）。确认原文后点击 **翻译**、**解释** 或 **润色**。
5. 点击 **复制结果**，在需要的位置自行粘贴。面板获得焦点时按 <kbd>Esc</kbd> 即可收起。

> 升级时先从托盘退出旧版，再运行新版。配置和历史记录保存在用户目录中。如果程序路径变了且已开启登录启动，请在新版本中重新保存设置。

## 使用与配置

| 操作 | 方式 |
| --- | --- |
| 读取选区 | 默认 `Alt+3`，可在设置中点击「取词快捷键」后直接按新组合 |
| 打开面板并手动输入 | 左键单击托盘图标 |
| 暂停或恢复取词 | 右键托盘图标，选择「暂停快捷键」或「恢复快捷键」 |
| 停止当前请求 | 点击「停止生成」、编辑原文、重新取词或关闭面板 |
| 调整不透明度 | 在设置中拖动滑块实时预览，取消可还原 |
| 完全退出 | 右键托盘图标，选择「退出」 |

### AI 服务

| 服务商 | 基础地址 | 可选模型示例 |
| --- | --- | --- |
| OpenAI | `https://api.openai.com/v1` | `gpt-4o-mini`、`gpt-4.1-mini` |
| DeepSeek | `https://api.deepseek.com` | `deepseek-v4-flash`、`deepseek-v4-pro` |
| 通义千问 | `https://dashscope.aliyuncs.com/compatible-mode/v1` | `qwen-plus`、`qwen-max` |
| 自定义 | HTTPS 基础地址或完整的 `/chat/completions` 地址 | 手动输入服务支持的模型名 |

预设会自动填写地址。模型框支持下拉选择和手动输入，实际可用模型以账户权限为准。本机回环地址可用 HTTP，也可以留空密钥。

**测试连接**会用固定文本 `Hello` 发起一次真实模型请求，可能产生费用。取消已发出的请求不保证免计费。具体的系统提示词见 [PROMPTS.md](PROMPTS.md)。

## 隐私与数据

- **取词与发送分开**：按快捷键取词不会自动提交原文。点击处理按钮后，原文和对应的提示词会发送到所选服务，请先移除敏感内容。
- **剪贴板**：优先通过 Windows UI Automation 读取选区，不修改剪贴板。如果控件未提供选中文本，程序可能向原窗口发送一次 `Ctrl+C`，这会像普通复制一样更新剪贴板。程序不自动粘贴或替换原文。
- **配置**：`%AppData%\WordFlow\settings.json`。API Key 按接口地址分别保存，使用 Windows DPAPI 按当前用户加密。请勿公开配置文件。
- **历史**：`%AppData%\WordFlow\history.json`。默认将原文和结果以**明文**保存在本机，最多 200 条。取消勾选「保留本机历史记录」只停止新增；删除已有内容请在历史窗口选择「清空全部」。

## 常见问题

<details>
<summary>按 Alt+3 没有反应？</summary>

确认没有暂停快捷键，并使用主键盘数字 3。将鼠标悬停在托盘图标上可查看实际生效的组合。升级时会保留已有自定义设置。

启动或恢复时若首选键被占用，程序会依次尝试 `Ctrl+Alt+J`、`Ctrl+Alt+Shift+W`、`Ctrl+Alt+F9`。打开设置并保存可以把当前组合设为首选。也可以自行录入修饰键搭配字母、数字、空格或 F1 至 F11。

</details>

<details>
<summary>面板打开了，为什么原文是空的？</summary>

划词后松开快捷键，等待面板出现，期间不要切换窗口。已识别的密码框不会取词，常见终端会跳过模拟复制。受保护的内容、管理员窗口、远程桌面或不支持复制的控件可能无法读取，可以改为手动粘贴。单次输入上限为 12,000 个 UTF-16 代码单元。

</details>

<details>
<summary>连接失败或模型没有返回内容？</summary>

检查当前服务的密钥、模型名称、账户额度和网络。自定义接口需支持 Chat Completions，并返回非空的 `choices[0].message.content`。换服务地址后，请确认填写了对应的密钥。

</details>

## 本地开发

在 Windows x64 上安装 Git 和 .NET 8 SDK，使用 PowerShell 执行：

```powershell
git clone https://github.com/jelly2187/WordFlow.git
cd WordFlow
dotnet build WordFlow.csproj -c Release
dotnet run --project WordFlow.csproj -c Release
```

### 验证

```powershell
# 临时配置与模拟 HTTP 响应，不调用真实模型
dotnet run --project Tests/WordFlow.Tests.csproj -c Release

# 额外测试窗口、快捷键注册和动画，在 artifacts 下生成截图
dotnet run --project Tests/WordFlow.Tests.csproj -c Release -- --ui

# 在交互式桌面中额外验证 Alt+3 取词
dotnet run --project Tests/WordFlow.Tests.csproj -c Release -- --ui --capture
```

运行取词测试前请退出正在使用相同快捷键的 WordFlow 实例。示例编辑框未获得前台焦点时，测试会跳过按键发送。第三方软件兼容性、多屏缩放和实际模型账户仍需手动验证。

### 构建独立版

首次发布需联网下载微软运行时组件。输出目录为 `artifacts/win-x64`。

```powershell
dotnet publish WordFlow.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -p:DebugType=None `
  --source https://api.nuget.org/v3/index.json -o artifacts/win-x64
```

## 参与项目

欢迎在 [Issues](https://github.com/jelly2187/WordFlow/issues) 提交建议或报告问题。反馈取词问题时，请附上 WordFlow 版本、Windows 版本、目标应用、复现步骤和预期结果。请用示例文本替换私人内容，并遮挡密钥。

提交 Pull Request 时，请说明改动目的和验证方式。涉及界面调整时，请附上不含个人信息的截图。

## 许可证

WordFlow 采用 [MIT 许可证](LICENSE)。
