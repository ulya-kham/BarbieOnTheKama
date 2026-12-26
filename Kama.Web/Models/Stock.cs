using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Kama;

/// <summary>Позиция инвентаря.</summary>
[Table("inventory")]
[PrimaryKey(nameof(PlayerId), nameof(ItemId))]
public sealed class Stock
{
    /// <summary>Игрок.</summary>
    [Column("player_id")]
    public string PlayerId { get; set; } = "";

    /// <summary>Предмет.</summary>
    [Column("item_id")]
    public int ItemId { get; set; }

    /// <summary>Количество.</summary>
    [Column("quantity")]
    public int Quantity { get; set; }
}
