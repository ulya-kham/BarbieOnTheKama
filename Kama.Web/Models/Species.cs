using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Kama;

/// <summary>Вид рыбы.</summary>
[Table("fish_species")]
[PrimaryKey(nameof(Id))]
public sealed class Species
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

    /// <summary>Минимум г.</summary>
    [Column("min_g")]
    public int MinG { get; set; }

    /// <summary>Максимум г.</summary>
    [Column("max_g")]
    public int MaxG { get; set; }

    /// <summary>Зачёт г.</summary>
    [Column("qualifying_g")]
    public int QualifyingG { get; set; }

    /// <summary>Трофей г.</summary>
    [Column("trophy_g")]
    public int TrophyG { get; set; }

    /// <summary>Опыт за грамм.</summary>
    [Column("xp_rate")]
    public decimal XpRate { get; set; }

    /// <summary>Монет за грамм.</summary>
    [Column("money_rate")]
    public decimal MoneyRate { get; set; }

    /// <summary>Сложность.</summary>
    [Column("difficulty")]
    public decimal Difficulty { get; set; }
}
