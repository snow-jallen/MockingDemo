using System.ComponentModel.DataAnnotations;

namespace CreatureArena.Shared;

public record CreateCreatureRequest(
    [Required] [StringLength(50, MinimumLength = 2)] string Name,
    Species Species);
