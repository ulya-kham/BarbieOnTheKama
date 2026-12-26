using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Kama;

/// <summary>Результат поимки.</summary>
[Table("catches")]
[PrimaryKey(nameof(AttemptId))]
public sealed class Catch
{
    /// <summary>Заброс.</summary>
    [Column("attempt_id")]
    public Guid AttemptId { get; set; }

    /// <summary>Время улова.</summary>
    [Column("caught_at")]
    public DateTime CaughtAt { get; set; }

    /// <summary>Опыт за улов.</summary>
    [Column("base_xp")]
    public decimal BaseXp { get; set; }

    /// <summary>Стоимость.</summary>
    [Column("sale_value")]
    public decimal SaleValue { get; set; }

    /// <summary>Трофей.</summary>
    [Column("is_trophy")]
    public bool IsTrophy { get; set; }

    /// <summary>Решение.</summary>
    [Column("decision")]
    public string? Decision { get; set; }
}
