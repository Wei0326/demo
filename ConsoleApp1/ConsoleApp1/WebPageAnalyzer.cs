using System.Net.Http;
using System.Threading.Tasks;
using HtmlAgilityPack;
using ReverseMarkdown;

namespace ConsoleApp1;

/// <summary>
/// 負責下載網頁並轉換為 Markdown 格式
/// </summary>
public class WebPageAnalyzer : IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly Converter _markdownConverter;
    private bool _disposed = false;

    public WebPageAnalyzer()
    {
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
        
        // 設定 ReverseMarkdown 轉換器選項
        var config = new ReverseMarkdown.Config
        {
            UnknownTags = ReverseMarkdown.Config.UnknownTagsOption.Bypass,
            GithubFlavored = true,
            RemoveComments = true,
            SmartHrefHandling = true,
            // 啟用列表項目轉換
            ListBulletChar = '-'
        };
        _markdownConverter = new Converter(config);
    }

    /// <summary>
    /// 下載網頁並轉換為 Markdown 格式
    /// </summary>
    /// <param name="url">網頁網址</param>
    /// <returns>Markdown 格式的網頁內容</returns>
    public async Task<string> DownloadAndConvertToMarkdownAsync(string url)
    {
        try
        {
            Console.WriteLine($"正在下載網頁: {url}");
            // 下載 HTML 內容
            var html = await _httpClient.GetStringAsync(url);
            
            Console.WriteLine("正在轉換為 Markdown 格式...");
            
            // 使用 HtmlAgilityPack 清理 HTML
            var htmlDoc = new HtmlDocument();
            htmlDoc.LoadHtml(html);
            
            // 移除不需要的標籤（script, style 等）
            RemoveUnwantedNodes(htmlDoc);
            
            // 轉換為 Markdown
            var markdown = _markdownConverter.Convert(htmlDoc.DocumentNode.OuterHtml);
            
            Console.WriteLine("轉換完成");
            
            return markdown;
        }
        catch (HttpRequestException ex)
        {
            throw new Exception($"下載網頁時發生錯誤: {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            throw new Exception($"轉換網頁時發生錯誤: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// 移除不需要的 HTML 節點
    /// </summary>
    private void RemoveUnwantedNodes(HtmlDocument doc)
    {
        // 移除 script 標籤
        var scripts = doc.DocumentNode.SelectNodes("//script");
        if (scripts != null)
        {
            foreach (var script in scripts)
            {
                script.Remove();
            }
        }

        // 移除 style 標籤
        var styles = doc.DocumentNode.SelectNodes("//style");
        if (styles != null)
        {
            foreach (var style in styles)
            {
                style.Remove();
            }
        }

        // 移除註解
        var comments = doc.DocumentNode.SelectNodes("//comment()");
        if (comments != null)
        {
            foreach (var comment in comments)
            {
                comment.Remove();
            }
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                _httpClient?.Dispose();
            }
            _disposed = true;
        }
    }
}
