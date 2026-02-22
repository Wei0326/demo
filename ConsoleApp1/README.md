# 安全性公告分析工具

這是一個使用 GitHub Copilot SDK for .NET 建立的智能安全性公告分析工具。

## 功能特點

- 🌐 自動下載網頁內容
- 📝 將 HTML 轉換為 Markdown 格式
- 🤖 使用 AI 智能分析安全性資訊
- 📊 自動提取結構化資訊（標題、日期、風險、類型、影響、CVE 識別碼）
- 💾 自動存檔為 Markdown 格式

## 系統需求

- .NET 10.0
- GitHub Copilot 訂閱（Pro、Pro+、Business 或 Enterprise）
- GitHub Copilot CLI（已安裝並認證）

## 安裝相依套件

專案已包含以下 NuGet 套件：

- GitHub.Copilot.SDK (0.1.23)
- HtmlAgilityPack (1.12.4)
- ReverseMarkdown (5.0.0)

## 使用方式

### 方式 1: 命令列參數

```bash
dotnet run https://example.com/security-advisory
```

### 方式 2: 互動式輸入

```bash
dotnet run
```

然後輸入網址：

```
請輸入要分析的網址: https://example.com/security-advisory
```

## 輸出格式

程式會在當前目錄產生檔案：`security_analysis_yyyyMMdd_HHmmss.md`

輸出格式範例：

```
標題：重要安全性更新
發佈日期：2024-01-15
風險：高
類型：遠端程式碼執行
內容：發現一個嚴重的安全性漏洞，允許攻擊者執行任意程式碼
影響：
  1. Windows Server 2019 及更新版本
  2. Windows 10 版本 1809 及更新版本
  3. 所有已啟用相關服務的系統
漏洞識別碼:
  1. CVE-2024-12345
  2. CVE-2024-12346
```

## 專案結構

```
ConsoleApp1/
├── Program.cs                    # 主程式入口
├── WebPageAnalyzer.cs           # 網頁下載與 HTML 轉 Markdown
├── SecurityAnalyzerAgent.cs     # Copilot SDK 整合與內容分析
└── ConsoleApp1.csproj           # 專案設定檔
```

## 技術重點

### 非同步處理

- 所有 I/O 操作都使用 async/await
- 使用 TaskCompletionSource 處理事件驅動的非同步完成
- Task.WhenAny 實現超時機制（120 秒）

### 資源管理

- WebPageAnalyzer 實作 IDisposable 介面
- CopilotSession 使用 DisposeAsync 清理
- Try-catch-finally 確保資源正確釋放

### 事件處理

- 事件處理器在 SendAsync 之前註冊
- 使用 pattern matching 處理不同事件類型
- 支援 AssistantMessageEvent、SessionIdleEvent、SessionErrorEvent

## 錯誤處理

程式包含完整的錯誤處理機制：

- 網址格式驗證
- HTTP 請求錯誤處理
- Copilot SDK 連線錯誤處理
- 檔案寫入錯誤處理
- 超時保護

## 疑難排解

### Copilot CLI 未安裝

確保已安裝 GitHub Copilot CLI：

```bash
copilot --version
```

如果未安裝，請參考 [GitHub Copilot CLI 安裝說明](https://docs.github.com/en/copilot/using-github-copilot/using-github-copilot-cli)。

### 認證問題

確保已使用 GitHub 帳號認證：

```bash
copilot auth login
```

### 分析超時

如果網頁內容很大，可能需要增加超時時間。在 [SecurityAnalyzerAgent.cs](SecurityAnalyzerAgent.cs#L101) 中修改：

```csharp
var timeoutTask = Task.Delay(TimeSpan.FromSeconds(180)); // 增加到 180 秒
```

## 自訂提示詞

如需調整分析結果，可以修改 [SecurityAnalyzerAgent.cs](SecurityAnalyzerAgent.cs) 中的 `BuildAnalysisPrompt` 方法。

## 授權

本專案僅供學習和展示用途。

## 貢獻

歡迎提交問題和改進建議！
