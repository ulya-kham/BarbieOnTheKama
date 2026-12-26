using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Kama;

/// <summary>Товар магазина.</summary>
[Table("items")]
[PrimaryKey(nameof(Id))]
public sealed class Item
{
    /// <summary>Код.</summary>
    [Column("id")]
    public int Id { get; set; }

    /// <summary>Тип.</summary>
    [Column("kind")]
    public string Kind { get; set; } = "";

    /// <summary>Название.</summary>
    [Column("name")]
    public string Name { get; set; } = "";

    /// <summary>Описание.</summary>
    [Column("description")]
    public string Description { get; set; } = "";

    /// <summary>Ключ картинки.</summary>
    [Column("image_key")]
    public string ImageKey { get; set; } = "";

    /// <summary>Цена.</summary>
    [Column("price")]
    public decimal Price { get; set; }

    /// <summary>Упаковка.</summary>
    [Column("pack_size")]
    public int PackSize { get; set; }

    /// <summary>На старте.</summary>
    [Column("initial_qty")]
    public int InitialQty { get; set; }

    /// <summary>Уровень.</summary>
    [Column("required_level")]
    public int RequiredLevel { get; set; }
}
