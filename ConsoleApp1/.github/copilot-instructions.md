# Copilot Instructions

## 專案概覽

.NET 10.0 Console Application — 使用 **GitHub Copilot SDK** 建立的安全性公告分析工具。爬取資安網頁、轉換為 Markdown，再透過 Copilot AI 提取結構化資訊，並輸出為 Markdown 報告檔。

## 架構

| 元件 | 職責 |
|---|---|
| `Program.cs` | 主程式入口；互動式選單（單篇 / 批次模式）、URL 驗證、流程協調 |
| `SecurityAnalyzerAgent.cs` | 封裝 `CopilotClient`；管理 session 生命週期、構建 prompt、解析 AI 回應 |
| `WebPageAnalyzer.cs` | 使用 `HttpClient` + `HtmlAgilityPack` + `ReverseMarkdown` 下載並轉換 HTML → Markdown |
| `ArticleInfo.cs` | 文章 Metadata 模型（標題、URL、日期、摘要） |
| `ArticleListResult.cs` | 文章列表分析結果集合模型 |

## 程式碼風格

- **語言**：C# 10+，啟用 `Nullable enable` 與 `ImplicitUsings enable`
- **非同步**：所有 I/O 一律使用 `async/await`；不使用 `.Result` 或 `.Wait()`
- **資源管理**：實作 `IDisposable`（`WebPageAnalyzer`）或 `DisposeAsync`（`CopilotSession`），搭配 `using` / `try-finally`
- **程式碼註解**：一律使用 **正體中文**，公開成員提供 XML `<summary>` 文件
- 範例參見 [ConsoleApp1/SecurityAnalyzerAgent.cs](ConsoleApp1/SecurityAnalyzerAgent.cs)

## Copilot SDK 使用模式

**Session 生命週期**（關鍵，不可顛倒順序）：

```csharp
await _client.StartAsync();
var session = await _client.CreateSessionAsync(sessionConfig);
session.On((sessionEvent) => { /* 使用 pattern matching 處理事件 */ });
await session.SendAsync(new MessageOptions { Prompt = prompt });
// 等待完成後…
await session.DisposeAsync();
await _client.StopAsync();
```

**非同步事件完成模式**（`TaskCompletionSource` + `Task.WhenAny` 超時）：

```csharp
var completionSource = new TaskCompletionSource<string>();
var result = new StringBuilder();

session.On((e) =>
{
    switch (e)
    {
        case AssistantMessageEvent msg: result.Append(msg.Data.Content); break;
        case SessionIdleEvent: completionSource.TrySetResult(result.ToString()); break;
        case SessionErrorEvent err: completionSource.TrySetException(new Exception(err.Data.Message)); break;
    }
});

await session.SendAsync(new MessageOptions { Prompt = prompt });
var timeoutTask = Task.Delay(TimeSpan.FromSeconds(120));
var done = await Task.WhenAny(completionSource.Task, timeoutTask);
if (done == timeoutTask) throw new TimeoutException("分析超時");
return await completionSource.Task;
```

> **注意**：`session.On()` **必須在** `session.SendAsync()` **之前**呼叫，否則事件可能遺漏。

## 建構與執行

```bash
# 還原相依套件並建構
dotnet build

# 執行（互動式）
dotnet run --project ConsoleApp1

# 執行（帶入 URL 參數）
dotnet run --project ConsoleApp1 -- https://example.com/advisory
```

**前置需求**：
- GitHub Copilot CLI 已安裝：`copilot --version`
- 已完成認證：`copilot auth login`

## 相依套件

| 套件 | 版本 | 用途 |
|---|---|---|
| `GitHub.Copilot.SDK` | 0.1.23 | AI 對話 session 管理 |
| `HtmlAgilityPack` | 1.12.4 | HTML 解析與清理 |
| `ReverseMarkdown` | 5.0.0 | HTML → Markdown 轉換 |

## 慣例

- **模型名稱**：列表分析使用 `gpt-4.1`；單篇 / 批次分析使用 `gpt-5 mini`（見 `SecurityAnalyzerAgent.cs`）
- **Streaming**：目前所有 session 均設為 `Streaming = false`
- **輸出檔案**：單篇分析 → `security_analysis_yyyyMMdd_HHmmss.md`；批次分析 → `日期_標題.md` + `_批次分析彙總報告_時間戳.md`
- **JSON 解析容錯**：AI 回應可能包含 ` ```json ` 程式碼區塊標記，需先 strip 再解析（見 `ParseArticleListJson`）
- **檔名清理**：使用 `Path.GetInvalidFileNameChars()` sanitize，並截斷至 100 字元
