using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Kama;

/// <summary>Привлекательность наживки.</summary>
[Table("bait_preferences")]
[PrimaryKey(nameof(FishId), nameof(BaitId))]
public sealed class Preference
{
    /// <summary>Вид.</summary>
    [Column("fish_id")]
    public int FishId { get; set; }

    /// <summary>Наживка.</summary>
    [Column("bait_id")]
    public int BaitId { get; set; }

    /// <summary>Привлекательность.</summary>
    [Column("affinity")]
    public int Affinity { get; set; }
}
