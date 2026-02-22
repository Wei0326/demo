using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Linq;
using GitHub.Copilot.SDK;

namespace ConsoleApp1;

/// <summary>
/// 安全性公告分析工具主程式
/// </summary>
internal class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("=== 安全性公告分析工具 ===");
        Console.WriteLine();

        try
        {
            // 選擇分析模式
            Console.WriteLine("請選擇分析模式：");
            Console.WriteLine("1. 單篇文章分析");
            Console.WriteLine("2. 批次文章分析（從列表頁面）");
            Console.Write("請輸入選項 (1 或 2): ");

            var modeInput = Console.ReadLine()?.Trim();
            var isBatchMode = modeInput == "2";

            // 取得網址
            string url;
            if (args.Length > 0)
            {
                url = args[0];
            }
            else
            {
                var urlPrompt = isBatchMode
                    ? "請輸入資安文章列表頁面的網址: "
                    : "請輸入要分析的文章網址: ";
                Console.Write(urlPrompt);
                url = Console.ReadLine()?.Trim() ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(url))
            {
                Console.WriteLine("錯誤：未提供網址");
                return;
            }

            // 驗證網址格式
            if (!Uri.TryCreate(url, UriKind.Absolute, out var validatedUri) ||
                (validatedUri.Scheme != Uri.UriSchemeHttp && validatedUri.Scheme != Uri.UriSchemeHttps))
            {
                Console.WriteLine("錯誤：無效的網址格式");
                return;
            }

            if (isBatchMode)
            {
                await ProcessBatchModeAsync(url);
            }
            else
            {
                await ProcessSingleArticleAsync(url);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine();
            Console.WriteLine($"發生錯誤: {ex.Message}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"詳細資訊: {ex.InnerException.Message}");
            }
            Environment.Exit(1);
        }

        Console.WriteLine();
        Console.WriteLine("按任意鍵結束...");
        Console.ReadKey();
    }

    /// <summary>
    /// 處理單篇文章分析模式
    /// </summary>
    static async Task ProcessSingleArticleAsync(string url)
    {
        Console.WriteLine($"開始分析單篇文章: {url}");
        Console.WriteLine();

        using var webAnalyzer = new WebPageAnalyzer();

        var markdownContent = await webAnalyzer.DownloadAndConvertToMarkdownAsync(url);

        var securityAgent = new SecurityAnalyzerAgent();

        try
        {
            await securityAgent.StartAsync();

            var analysisResult = await securityAgent.AnalyzeSecurityContentAsync(markdownContent, url);

            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var outputFileName = $"security_analysis_{timestamp}.md";
            var outputPath = Path.Combine(Environment.CurrentDirectory, outputFileName);

            await securityAgent.SaveAnalysisResultAsync(analysisResult, outputPath);

            Console.WriteLine();
            Console.WriteLine("=== 分析結果 ===");
            Console.WriteLine(analysisResult);
            Console.WriteLine();
            Console.WriteLine($"結果已儲存至: {outputPath}");
        }
        finally
        {
            await securityAgent.StopAsync();
        }
    }

    /// <summary>
    /// 處理批次文章分析模式
    /// </summary>
    static async Task ProcessBatchModeAsync(string url)
    {
        Console.WriteLine($"開始分析文章列表: {url}");
        Console.WriteLine();

        // 詢問過濾日期
        Console.Write("請輸入過濾日期 (格式: yyyy-MM-dd，例如: 2026-01-01): ");
        var filterDateInput = Console.ReadLine()?.Trim();

        DateTime filterDate;
        if (string.IsNullOrWhiteSpace(filterDateInput))
        {
            // 如果未輸入，使用當前日期前一個月
            filterDate = DateTime.Now.AddMonths(-1);
            Console.WriteLine($"未輸入日期，使用預設值: {filterDate:yyyy-MM-dd}");
        }
        else if (!DateTime.TryParse(filterDateInput, out filterDate))
        {
            Console.WriteLine("錯誤：無效的日期格式");
            return;
        }

        Console.WriteLine($"將只處理 {filterDate:yyyy-MM-dd} 之後發佈的文章");
        Console.WriteLine();

        using var webAnalyzer = new WebPageAnalyzer();
        var securityAgent = new SecurityAnalyzerAgent();

        try
        {
            await securityAgent.StartAsync();

            // 下載並轉換列表頁面
            var listPageMarkdown = await webAnalyzer.DownloadAndConvertToMarkdownAsync(url);

            // 分析列表頁面，提取文章清單
            var articleListResult = await securityAgent.AnalyzeArticleListPageAsync(listPageMarkdown, url);

            Console.WriteLine();
            Console.WriteLine($"頁面標題: {articleListResult.PageTitle}");
            Console.WriteLine($"總共找到 {articleListResult.TotalCount} 篇文章");
            Console.WriteLine();

            // 過濾文章
            var filteredArticles = articleListResult.Articles
                .Where(a => a.IsAfterDate(filterDate))
                .OrderByDescending(a => a.PublishDate)
                .ToList();

            Console.WriteLine($"過濾後符合條件的文章: {filteredArticles.Count} 篇");
            Console.WriteLine();

            if (filteredArticles.Count == 0)
            {
                Console.WriteLine("沒有符合條件的文章需要處理");
                return;
            }

            // 顯示符合條件的文章列表
            Console.WriteLine("符合條件的文章：");
            for (int i = 0; i < filteredArticles.Count; i++)
            {
                Console.WriteLine($"  {i + 1}. {filteredArticles[i]}");
            }
            Console.WriteLine();

            // 確認是否繼續
            Console.Write("是否繼續分析這些文章？(y/n): ");
            var confirm = Console.ReadLine()?.Trim().ToLower();
            if (confirm != "y" && confirm != "yes")
            {
                Console.WriteLine("已取消分析");
                return;
            }

            Console.WriteLine();

            // 批次分析文章並儲存為獨立檔案
            var processedFiles = new List<string>();
            var total = filteredArticles.Count;

            // 建立共用 session 進行批次分析
            Console.WriteLine("正在建立分析 session...");
            var sessionConfig = new SessionConfig
            {
                Hooks = new SessionHooks
                {
                    OnUserPromptSubmitted = (input, invocation) =>
                    {
                        Console.WriteLine($"[{invocation.SessionId}] User: {input.Prompt}");
                        return Task.FromResult<UserPromptSubmittedHookOutput?>(null);
                    },
                },
                Model = "gpt-5 mini",
                Streaming = false
            };
            var session = await securityAgent.CreateSessionAsync(sessionConfig);

            try
            {
                for (int i = 0; i < filteredArticles.Count; i++)
                {
                    var article = filteredArticles[i];
                    var currentNumber = i + 1;

                    Console.WriteLine($"[{currentNumber}/{total}] 正在處理: {article.Title}");
                    Console.WriteLine($"           URL: {article.Url}");

                    try
                    {
                        // 下載並轉換為 Markdown
                        Console.WriteLine("           → 正在下載網頁...");
                        var markdownContent = await webAnalyzer.DownloadAndConvertToMarkdownAsync(article.Url);

                        // 使用共用 session 分析
                        Console.WriteLine("           → 正在分析內容...");
                        var analysisResult = await securityAgent.AnalyzeWithSessionAsync(session, markdownContent, article.Url);

                        // 產生檔名：發布日期+標題
                        var datePrefix = article.PublishDate.HasValue
                            ? article.PublishDate.Value.ToString("yyyy-MM-dd")
                            : "unknown-date";
                        var sanitizedTitle = SanitizeFileName(article.Title);
                        var fileName = $"{datePrefix}_{sanitizedTitle}.md";
                        var filePath = Path.Combine(Environment.CurrentDirectory, fileName);

                        // 儲存分析結果
                        Console.WriteLine("           → 正在儲存結果...");
                        await securityAgent.SaveAnalysisResultAsync(analysisResult, filePath);

                        processedFiles.Add(fileName);
                        Console.WriteLine($"           ✓ 完成，已儲存至: {fileName}");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"           ✗ 錯誤: {ex.Message}");
                    }

                    Console.WriteLine();
                }
            }
            finally
            {
                await securityAgent.DisposeSessionAsync(session);
            }

            // 產生彙總報告
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var summaryFileName = $"_批次分析彙總報告_{timestamp}.md";
            var summaryPath = Path.Combine(Environment.CurrentDirectory, summaryFileName);

            var summaryReport = GenerateSummaryReport(
                articleListResult.PageTitle,
                url,
                filterDate,
                articleListResult.TotalCount,
                filteredArticles.Count,
                processedFiles
            );

            await securityAgent.SaveAnalysisResultAsync(summaryReport, summaryPath);

            Console.WriteLine();
            Console.WriteLine("=== 批次分析完成 ===");
            Console.WriteLine($"處理文章數: {filteredArticles.Count}");
            Console.WriteLine($"成功儲存: {processedFiles.Count} 個檔案");
            Console.WriteLine($"彙總報告: {summaryPath}");
        }
        finally
        {
            await securityAgent.StopAsync();
        }
    }

    /// <summary>
    /// 產生彙總報告
    /// </summary>
    static string GenerateSummaryReport(
        string pageTitle,
        string pageUrl,
        DateTime filterDate,
        int totalArticles,
        int processedArticles,
        List<string> processedFiles)
    {
        var report = new System.Text.StringBuilder();

        report.AppendLine($"# {pageTitle} - 批次分析彙總報告");
        report.AppendLine();
        report.AppendLine($"**來源頁面**: {pageUrl}");
        report.AppendLine($"**分析時間**: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        report.AppendLine($"**過濾日期**: {filterDate:yyyy-MM-dd} 之後");
        report.AppendLine($"**總文章數**: {totalArticles}");
        report.AppendLine($"**處理文章數**: {processedArticles}");
        report.AppendLine($"**成功儲存**: {processedFiles.Count} 個檔案");
        report.AppendLine();
        report.AppendLine("## 已產生的分析檔案");
        report.AppendLine();

        for (int i = 0; i < processedFiles.Count; i++)
        {
            report.AppendLine($"{i + 1}. [{processedFiles[i]}]({processedFiles[i]})");
        }

        report.AppendLine();
        report.AppendLine("---");
        report.AppendLine();
        report.AppendLine("## 說明");
        report.AppendLine();
        report.AppendLine("每篇文章的詳細分析結果已儲存為獨立的 Markdown 檔案，檔名格式為「發布日期_標題.md」。");
        report.AppendLine("請點擊上方連結查看個別文章的分析內容。");

        return report.ToString();
    }

    /// <summary>
    /// 清理檔名中的非法字元
    /// </summary>
    static string SanitizeFileName(string fileName)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitized = string.Join("_", fileName.Split(invalidChars, StringSplitOptions.RemoveEmptyEntries));

        // 限制檔名長度（保留 100 個字元，避免檔名過長）
        if (sanitized.Length > 100)
        {
            sanitized = sanitized.Substring(0, 100);
        }

        return sanitized.Trim();
    }
}
