using System;
using System.Text;
using System.Threading.Tasks;
using GitHub.Copilot.SDK;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace ConsoleApp1;

/// <summary>
/// 使用 Copilot SDK 分析安全性相關內容的代理人
/// </summary>
public class SecurityAnalyzerAgent
{
    private readonly CopilotClient _client;

    public SecurityAnalyzerAgent()
    {
        _client = new CopilotClient();
    }

    /// <summary>
    /// 啟動 Copilot 客戶端
    /// </summary>
    public async Task StartAsync()
    {
        Console.WriteLine("正在啟動 Copilot 客戶端...");
        await _client.StartAsync();
        Console.WriteLine("Copilot 客戶端已啟動");
    }

    /// <summary>    /// 分析文章列表頁面並提取文章資訊
    /// </summary>
    /// <param name="markdownContent">列表頁面的 Markdown 內容</param>
    /// <param name="url">原始列表頁面 URL</param>
    /// <returns>提取到的文章列表</returns>
    public async Task<ArticleListResult> AnalyzeArticleListPageAsync(string markdownContent, string url)
    {
        Console.WriteLine("正在分析文章列表頁面...");
        
        var sessionConfig = new SessionConfig
        {
            Model = "gpt-4.1",
            Streaming = false
        };
        
        var session = await _client.CreateSessionAsync(sessionConfig);

        try
        {
            var completionSource = new TaskCompletionSource<string>();
            var analysisResult = new StringBuilder();

            session.On((sessionEvent) =>
            {
                try
                {
                    switch (sessionEvent)
                    {
                        case AssistantMessageEvent msgEvent:
                            var content = msgEvent.Data.Content;
                            if (!string.IsNullOrEmpty(content))
                            {
                                analysisResult.Append(content);
                            }
                            break;

                        case SessionIdleEvent:
                            completionSource.TrySetResult(analysisResult.ToString());
                            break;

                        case SessionErrorEvent errorEvent:
                            var errorMessage = errorEvent.Data.Message ?? "發生未知錯誤";
                            completionSource.TrySetException(new Exception($"Copilot 分析錯誤: {errorMessage}"));
                            break;
                    }
                }
                catch (Exception ex)
                {
                    completionSource.TrySetException(ex);
                }
            });

            var prompt = BuildArticleListPrompt(markdownContent, url);
            
            await session.SendAsync(new MessageOptions { Prompt = prompt });

            var timeoutTask = Task.Delay(TimeSpan.FromSeconds(120));
            var completedTask = await Task.WhenAny(completionSource.Task, timeoutTask);

            if (completedTask == timeoutTask)
            {
                throw new TimeoutException("分析列表頁面超時，請稍後再試");
            }

            var result = await completionSource.Task;
            
            // 解析 JSON 結果
            var articleList = ParseArticleListJson(result, url);
            
            Console.WriteLine($"成功提取 {articleList.TotalCount} 篇文章");
            
            return articleList;
        }
        finally
        {
            await session.DisposeAsync();
        }
    }

    /// <summary>
    /// 建立一個新的 Copilot session
    /// </summary>
    /// <param name="sessionConfig">Session 配置</param>
    /// <returns>建立的 session</returns>
    public async Task<CopilotSession> CreateSessionAsync(SessionConfig sessionConfig)
    {
        return await _client.CreateSessionAsync(sessionConfig);
    }

    /// <summary>
    /// 釋放 session 資源
    /// </summary>
    /// <param name="session">要釋放的 session</param>
    public async Task DisposeSessionAsync(CopilotSession session)
    {
        await session.DisposeAsync();
    }

    /// <summary>
    /// 使用現有 session 分析安全性內容（用於批次處理）
    /// </summary>
    /// <param name="session">現有的 Copilot session</param>
    /// <param name="markdownContent">Markdown 格式的網頁內容</param>
    /// <param name="url">原始網址</param>
    /// <returns>結構化的分析結果</returns>
    public async Task<string> AnalyzeWithSessionAsync(CopilotSession session, string markdownContent, string url)
    {
        var completionSource = new TaskCompletionSource<string>();
        var analysisResult = new StringBuilder();

        // 註冊事件處理器
        session.On((sessionEvent) =>
        {
            try
            {
                switch (sessionEvent)
                {
                    case AssistantMessageEvent msgEvent:
                        var content = msgEvent.Data.Content;
                        if (!string.IsNullOrEmpty(content))
                        {
                            analysisResult.Append(content);
                        }
                        break;

                    case SessionIdleEvent:
                        completionSource.TrySetResult(analysisResult.ToString());
                        break;

                    case SessionErrorEvent errorEvent:
                        var errorMessage = errorEvent.Data.Message ?? "發生未知錯誤";
                        completionSource.TrySetException(new Exception($"Copilot 分析錯誤: {errorMessage}"));
                        break;
                }
            }
            catch (Exception ex)
            {
                completionSource.TrySetException(ex);
            }
        });

        // 構建提示詞
        var prompt = BuildAnalysisPrompt(markdownContent, url);

        // 發送分析請求
        await session.SendAsync(new MessageOptions { Prompt = prompt });

        // 等待分析完成
        var timeoutTask = Task.Delay(TimeSpan.FromSeconds(120));
        var completedTask = await Task.WhenAny(completionSource.Task, timeoutTask);

        if (completedTask == timeoutTask)
        {
            throw new TimeoutException("分析超時，請稍後再試");
        }

        return await completionSource.Task;
    }

    /// <summary>
    /// 構建文章列表分析提示詞
    /// </summary>
    private string BuildArticleListPrompt(string markdownContent, string url)
    {
        return $@"請分析以下資安網站的文章列表頁面，提取所有文章的資訊。

原始網址: {url}

網頁內容（Markdown 格式）:
{markdownContent}

請仔細分析頁面內容，找出所有文章的資訊，並以 JSON 格式輸出。每篇文章需要包含：
- title: 文章標題
- url: 文章完整 URL（如果是相對路徑，請根據原始網址轉換為絕對路徑）
- publishDate: 發佈日期（格式：YYYY-MM-DD，如果無法確定則填 null）
- summary: 文章摘要或簡短描述（如果有的話）

輸出格式範例：
```json
{{
  ""pageTitle"": ""頁面標題"",
  ""articles"": [
    {{
      ""title"": ""文章標題1"",
      ""url"": ""https://example.com/article1"",
      ""publishDate"": ""2026-02-01"",
      ""summary"": ""文章摘要""
    }},
    {{
      ""title"": ""文章標題2"",
      ""url"": ""https://example.com/article2"",
      ""publishDate"": ""2026-01-15"",
      ""summary"": ""文章摘要""
    }}
  ]
}}
```

注意事項：
1. 只輸出 JSON 格式，不要包含其他說明文字
2. 確保 URL 是完整的絕對路徑
3. 日期格式統一為 YYYY-MM-DD
4. 如果某些欄位找不到資訊，使用 null
5. 仔細檢查並提取頁面中的所有文章連結";
    }

    /// <summary>
    /// 解析文章列表 JSON 結果
    /// </summary>
    private ArticleListResult ParseArticleListJson(string jsonResult, string pageUrl)
    {
        try
        {
            // 移除可能的 markdown 程式碼區塊標記
            var cleanJson = jsonResult.Trim();
            if (cleanJson.StartsWith("```json"))
            {
                cleanJson = cleanJson.Substring(7);
            }
            if (cleanJson.StartsWith("```"))
            {
                cleanJson = cleanJson.Substring(3);
            }
            if (cleanJson.EndsWith("```"))
            {
                cleanJson = cleanJson.Substring(0, cleanJson.Length - 3);
            }
            cleanJson = cleanJson.Trim();

            var jsonDoc = JsonDocument.Parse(cleanJson);
            var root = jsonDoc.RootElement;

            var result = new ArticleListResult
            {
                PageUrl = pageUrl,
                PageTitle = root.TryGetProperty("pageTitle", out var titleProp) 
                    ? titleProp.GetString() ?? "未知標題" 
                    : "未知標題"
            };

            if (root.TryGetProperty("articles", out var articlesArray))
            {
                foreach (var articleElement in articlesArray.EnumerateArray())
                {
                    var article = new ArticleInfo
                    {
                        Title = articleElement.TryGetProperty("title", out var t) 
                            ? t.GetString() ?? "無標題" 
                            : "無標題",
                        Url = articleElement.TryGetProperty("url", out var u) 
                            ? u.GetString() ?? string.Empty 
                            : string.Empty,
                        Summary = articleElement.TryGetProperty("summary", out var s) 
                            ? s.GetString() ?? string.Empty 
                            : string.Empty
                    };

                    // 解析日期
                    if (articleElement.TryGetProperty("publishDate", out var dateElement) 
                        && dateElement.ValueKind != JsonValueKind.Null)
                    {
                        var dateStr = dateElement.GetString();
                        if (!string.IsNullOrEmpty(dateStr) && DateTime.TryParse(dateStr, out var date))
                        {
                            article.PublishDate = date;
                        }
                    }

                    if (!string.IsNullOrEmpty(article.Url))
                    {
                        result.Articles.Add(article);
                    }
                }
            }

            return result;
        }
        catch (Exception ex)
        {
            throw new Exception($"解析文章列表 JSON 失敗: {ex.Message}\n原始內容:\n{jsonResult}", ex);
        }
    }

    /// <summary>
    /// 分析網頁內容並提取結構化資訊（單篇文章分析用）
    /// </summary>
    /// <param name="markdownContent">Markdown 格式的網頁內容</param>
    /// <param name="url">原始網址</param>
    /// <returns>結構化的分析結果</returns>
    public async Task<string> AnalyzeSecurityContentAsync(string markdownContent, string url)
    {
        Console.WriteLine("正在建立分析會話...");
        
        // 建立會話配置
        var sessionConfig = new SessionConfig
        {
            Model = "gpt-5 mini",
            Streaming = false
        };
        
        var session = await _client.CreateSessionAsync(sessionConfig);

        try
        {
            // 使用 TaskCompletionSource 來處理非同步完成通知
            var completionSource = new TaskCompletionSource<string>();
            var analysisResult = new StringBuilder();

            // 註冊事件處理器（必須在 SendAsync 之前註冊）
            session.On((sessionEvent) =>
            {
                try
                {
                    // 使用 pattern matching 處理不同事件類型
                    switch (sessionEvent)
                    {
                        case AssistantMessageEvent msgEvent:
                            var content = msgEvent.Data.Content;
                            if (!string.IsNullOrEmpty(content))
                            {
                                analysisResult.Append(content);
                            }
                            break;

                        case SessionIdleEvent:
                            // 分析完成，設定結果
                            completionSource.TrySetResult(analysisResult.ToString());
                            break;

                        case SessionErrorEvent errorEvent:
                            // 發生錯誤
                            var errorMessage = errorEvent.Data.Message ?? "發生未知錯誤";
                            completionSource.TrySetException(new Exception($"Copilot 分析錯誤: {errorMessage}"));
                            break;
                    }
                }
                catch (Exception ex)
                {
                    // 事件處理器中的錯誤
                    completionSource.TrySetException(ex);
                }
            });

            // 構建提示詞
            var prompt = BuildAnalysisPrompt(markdownContent, url);

            Console.WriteLine("正在分析內容...");
            
            // 發送分析請求
            await session.SendAsync(new MessageOptions { Prompt = prompt });

            // 等待分析完成（使用 Task.WhenAny 實現超時）
            var timeoutTask = Task.Delay(TimeSpan.FromSeconds(120));
            var completedTask = await Task.WhenAny(completionSource.Task, timeoutTask);

            if (completedTask == timeoutTask)
            {
                throw new TimeoutException("分析超時，請稍後再試");
            }

            Console.WriteLine("分析完成");
            
            // 等待並取得結果（這裡會拋出任何在事件處理器中捕獲的例外）
            return await completionSource.Task;
        }
        finally
        {
            // 清理會話
            await session.DisposeAsync();
        }
    }

    /// <summary>
    /// 構建分析提示詞
    /// </summary>
    private string BuildAnalysisPrompt(string markdownContent, string url)
    {
        return $@"請分析以下安全性公告或漏洞資訊，並以指定格式整理內容。

原始網址: {url}

網頁內容（Markdown 格式）:
{markdownContent}

請仔細閱讀以上內容，並按照以下格式輸出分析結果：

```
標題：[從內容中提取的標題]
發佈日期：[從內容中提取的發佈日期，格式為 YYYY-MM-DD，如果無法確定則填寫「未知」]
風險：[評估風險等級：高/中/低，並簡述原因]
類型：[漏洞類型，例如：遠端程式碼執行、權限提升、資訊洩露等]
內容：[用 2-3 句話總結主要內容]
影響：
  1. [具體影響項目 1]
  2. [具體影響項目 2]
  3. [具體影響項目 3]
  (請詳細條列所有受影響的系統、元件或使用者)
漏洞識別碼:
  1. [CVE-YYYY-XXXXX 或其他識別碼]
  2. [CVE-YYYY-XXXXX 或其他識別碼]
  (請詳細條列所有相關的漏洞識別碼，如果沒有則填寫「無」)
```

注意事項：
1. 請確保所有資訊都直接來自提供的內容，不要編造資訊
2. 如果某些欄位在內容中找不到，請標註「未提供」或「未知」
3. 影響和漏洞識別碼請盡可能詳細列出
4. 請使用繁體中文輸出
5. 嚴格按照上述格式輸出，不要添加額外的說明文字";
    }

    /// <summary>
    /// 儲存分析結果到檔案
    /// </summary>
    /// <param name="analysisResult">分析結果</param>
    /// <param name="outputPath">輸出檔案路徑</param>
    public async Task SaveAnalysisResultAsync(string analysisResult, string outputPath)
    {
        try
        {
            Console.WriteLine($"正在儲存分析結果到: {outputPath}");
            
            // 確保目錄存在
            var directory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // 寫入檔案
            await File.WriteAllTextAsync(outputPath, analysisResult, Encoding.UTF8);
            
            Console.WriteLine("儲存完成");
        }
        catch (Exception ex)
        {
            throw new Exception($"儲存檔案時發生錯誤: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// 停止 Copilot 客戶端
    /// </summary>
    public async Task StopAsync()
    {
        Console.WriteLine("正在停止 Copilot 客戶端...");
        await _client.StopAsync();
        Console.WriteLine("Copilot 客戶端已停止");
    }
}
