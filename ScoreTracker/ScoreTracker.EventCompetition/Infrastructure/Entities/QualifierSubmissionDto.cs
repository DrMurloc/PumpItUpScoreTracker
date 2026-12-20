using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.EventCompetition.Infrastructure.Entities
{
    internal sealed class QualifierSubmissionDto
    {
        public Guid ChartId { get; set; }
        public int Score { get; set; }
        public string? PhotoUrl { get; set; }
        public SubmissionSource? Source { get; set; }
        public DateTimeOffset? SubmittedAt { get; set; }
    }
}
