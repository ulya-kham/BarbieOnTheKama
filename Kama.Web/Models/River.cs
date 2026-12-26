using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Kama;

/// <summary>Водоём.</summary>
[Table("rivers")]
[PrimaryKey(nameof(Id))]
public sealed class River
{
    /// <summary>Код.</summary>
    [Column("id")]
    public int Id { get; set; }

    /// <summary>Название.</summary>
    [Column("name")]
    public string Name { get; set; } = "";

    /// <summary>Описание.</summary>
    [Column("description")]
    public string Description { get; set; } = "";

    /// <summary>Ключ картинки.</summary>
    [Column("image_key")]
    public string ImageKey { get; set; } = "";

    /// <summary>Уровень.</summary>
    [Column("required_level")]
    public int RequiredLevel { get; set; }

    /// <summary>Граница воды.</summary>
    [Column("water_line")]
    public decimal WaterLine { get; set; }

    /// <summary>Открыта.</summary>
    [Column("is_active")]
    public bool IsActive { get; set; }
}
