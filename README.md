# ScreenTranslatorLite

个人自用 Windows 屏幕翻译工具，使用 C# / .NET 6 / WPF。

## 功能

- `F2`：框选区域截图、OCR、DeepSeek 流式翻译。
- `Ctrl + F2`：选择实时监控区域。
- `Esc`：取消框选或关闭结果浮窗。
- OCR 使用本地 `tesseract.exe`。
- 翻译使用 DeepSeek API，模型 `deepseek-v4-flash`，启用 `stream: true`。
- API Key 使用 Windows DPAPI 加密保存。
- 设置、缓存、历史记录保存为本地 JSON / JSONL。
- 默认不保存截图，不上传截图。

## 环境要求

- Windows 10/11。
- .NET 6 SDK。
- Tesseract OCR for Windows。

## 安装 Tesseract

安装后在设置里填写 `tesseract.exe` 路径，例如：

```text
C:\Program Files\Tesseract-OCR\tesseract.exe
```

默认 OCR 语言参数：

```text
eng+jpn+kor+rus
```

请确保对应语言包已安装。

## 运行

```powershell
cd ScreenTranslatorLite
dotnet build
dotnet run
```

启动后先在主窗口配置 DeepSeek API Key 和 Tesseract 路径。

## 使用

1. 启动程序。
2. 填写 DeepSeek API Key，点击“保存设置”。API Key 会写入 `data/key.dat`，内容使用 Windows DPAPI 按当前用户加密。
3. 填写 `tesseract.exe` 路径和 OCR 语言参数。
4. 按 `F2`，拖拽框选屏幕区域。
5. 程序会把截图保存到系统临时目录，调用 Tesseract：

```powershell
tesseract temp.png stdout -l eng+jpn+kor+rus --psm 6
```

6. OCR 文本会发送到 DeepSeek，截图不会上传。
7. 译文以流式方式追加显示在黑底绿字浮窗。
8. 按 `Ctrl + F2` 可选择实时监控区域。内容变化小于阈值时不会重复 OCR；OCR 文本 hash 未变化时不会重复翻译。

## 设置项

- DeepSeek API Key：必填，使用 DPAPI 加密保存。
- Tesseract 路径：默认 `tesseract.exe`。
- OCR 语言参数：默认 `eng+jpn+kor+rus`。
- 实时监控间隔：默认 `400` ms。
- 稳定等待时间：默认 `200` ms。
- 图像变化阈值：默认 `3%`。
- 隐私模式：开启后不写缓存和历史记录。
- 保存历史记录：关闭后不写 `history.jsonl`。

## 本地文件

- `data/settings.json`：普通设置，不含 API Key。
- `data/key.dat`：DPAPI 加密后的 API Key。
- `data/cache.json`：OCR 文本 hash 到译文的缓存。
- `data/history.jsonl`：历史记录，每行一条 JSON。

## 隐私说明

- 截图只写入系统临时目录，用完删除。
- 不上传截图。
- 只把 OCR 识别出的文字发送给 DeepSeek 翻译。
- 开启隐私模式后不写缓存和历史记录。

## 当前实现说明

这是个人自用第一版，只有一个 WPF 主项目。没有 WinUI 3、C++、ONNX、PaddleOCR、SQLite、MSIX 或安装器。
