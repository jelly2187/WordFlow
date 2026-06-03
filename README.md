# WordFlow

WordFlow 是一个 Windows 托盘小工具：在任意应用里选中文本后，连续按两次 `Ctrl+C`，桌面右侧会滑出一个小窗口，用 AI 帮你翻译、解释或润色文本。

它不会自动把结果粘贴回原应用。结果只会在你点击“复制”后写入剪贴板。

## 功能

- 常驻系统托盘，不占用任务栏位置。
- 双击 `Ctrl+C` 读取当前选中文本并弹出处理窗口。
- 支持可配置全局热键，默认 `Ctrl+Alt+W`。
- 支持翻译、解释、润色和复制结果。
- 支持 OpenAI-compatible API。
- 内置 OpenAI、DeepSeek、通义千问服务预设。
- API Key 使用 Windows DPAPI 按当前用户加密保存。
- 保存本机历史记录，方便回看最近结果。
- 支持开机启动、源语言、目标语言和窗口透明度设置。

## 环境要求

- Windows 10 或更高版本
- .NET 8 SDK，用于构建项目

确认 SDK：

```powershell
dotnet --list-sdks
```

## 构建

在项目根目录执行：

```powershell
dotnet build -c Release --configfile NuGet.Config
```

构建产物位于：

```text
bin/Release/net8.0-windows/win-x64/WordFlow.exe
```

## 使用

1. 启动 `WordFlow.exe`。
2. 应用会进入系统托盘。
3. 在任意应用中选中文本。
4. 连续按两次 `Ctrl+C`。
5. WordFlow 会从屏幕右侧滑出。
6. 点击“翻译”、“解释”或“润色”。
7. 点击“复制”把结果复制到剪贴板。
8. 按 `Esc` 或点击右上角关闭按钮隐藏窗口。

## 设置

在托盘图标上右键，点击“设置”。

### AI 服务

先选择服务，再选择模型：

- OpenAI：`https://api.openai.com/v1`
- DeepSeek：`https://api.deepseek.com`
- 通义千问：`https://dashscope.aliyuncs.com/compatible-mode/v1`
- 自定义 OpenAI 兼容接口

DeepSeek、通义千问等同服务下的多个模型在“模型”下拉框中切换，不需要重复填写 Base URL。

### API Key

API Key 只保存在本机用户配置目录中，并使用 Windows DPAPI 加密。配置文件路径：

```text
%AppData%/WordFlow/settings.json
```

### 历史记录

历史记录保存在：

```text
%AppData%/WordFlow/history.json
```

默认最多保留 200 条。

## 交互说明

- 弹窗出现后不会因为点击其他地方而自动关闭。
- 需要隐藏弹窗时，按 `Esc` 或点击右上角关闭按钮。
- WordFlow 不会自动粘贴、替换或回写原应用文本。
- 如果剪贴板暂时被其他应用占用，本次触发可能失败；再次双击 `Ctrl+C` 即可。

## 开发说明

项目使用 WPF/.NET 8，主要结构：

```text
Models/       数据模型
Services/     托盘、热键、剪贴板、AI、配置、历史等服务
ViewModels/   MVVM 视图模型
Views/        WPF 窗口
Assets/       图标资源
```

本项目不依赖第三方 NuGet 包。
