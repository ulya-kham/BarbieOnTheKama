using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Kama;

/// <summary>Игровой профиль.</summary>
[Table("players")]
[PrimaryKey(nameof(UserId))]
public sealed class Player
{
    /// <summary>Код аккаунта.</summary>
    [Column("user_id")]
    public string UserId { get; set; } = "";

    /// <summary>Опыт.</summary>
    [Column("total_xp")]
    public decimal TotalXp { get; set; }

    /// <summary>Баланс.</summary>
    [Column("balance")]
    public decimal Balance { get; set; }

    /// <summary>Версия.</summary>
    [Column("version")]
    public long Version { get; set; }
}
