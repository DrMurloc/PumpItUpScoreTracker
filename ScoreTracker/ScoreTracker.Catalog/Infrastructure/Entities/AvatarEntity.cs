using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.Catalog.Infrastructure.Entities
{
    internal sealed class AvatarEntity
    {
        [Key] public int Id { get; set; }

        public int GroupId { get; set; }

        public int PictureId { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required] [MaxLength(400)] public string ImageUrl { get; set; } = string.Empty;

        public int Mixes { get; set; }

        public int SortOrder { get; set; }
    }
}
