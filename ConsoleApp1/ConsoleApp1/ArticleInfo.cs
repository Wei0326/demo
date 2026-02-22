using System;

namespace ConsoleApp1;

/// <summary>
/// 代表一篇文章的資訊
/// </summary>
public class ArticleInfo
{
    /// <summary>
    /// 文章標題
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// 文章 URL
    /// </summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// 發佈日期
    /// </summary>
    public DateTime? PublishDate { get; set; }

    /// <summary>
    /// 文章摘要或簡短描述
    /// </summary>
    public string Summary { get; set; } = string.Empty;

    /// <summary>
    /// 判斷文章是否在指定日期之後發佈
    /// </summary>
    /// <param name="filterDate">過濾日期</param>
    /// <returns>如果文章日期在篩選日期之後（或相等）則回傳 true</returns>
    public bool IsAfterDate(DateTime filterDate)
    {
        if (!PublishDate.HasValue)
        {
            // 如果沒有日期資訊，保守起見包含這篇文章
            return true;
        }

        return PublishDate.Value.Date >= filterDate.Date;
    }

    public override string ToString()
    {
        var dateStr = PublishDate.HasValue 
            ? PublishDate.Value.ToString("yyyy-MM-dd") 
            : "日期未知";
        
        return $"[{dateStr}] {Title}";
    }
}
