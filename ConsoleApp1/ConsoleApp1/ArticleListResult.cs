using System.Collections.Generic;

namespace ConsoleApp1;

/// <summary>
/// 文章列表分析結果
/// </summary>
public class ArticleListResult
{
    /// <summary>
    /// 列表頁面標題
    /// </summary>
    public string PageTitle { get; set; } = string.Empty;

    /// <summary>
    /// 列表頁面 URL
    /// </summary>
    public string PageUrl { get; set; } = string.Empty;

    /// <summary>
    /// 提取到的文章列表
    /// </summary>
    public List<ArticleInfo> Articles { get; set; } = new();

    /// <summary>
    /// 總文章數量
    /// </summary>
    public int TotalCount => Articles.Count;
}
