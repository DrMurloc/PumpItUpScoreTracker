using MediatR;
using ScoreTracker.Domain.Models;

namespace ScoreTracker.Application.Commands;

[ExcludeFromCodeCoverage]
public sealed record SetFeatureStateCommand(FeatureToggle Toggle, FeatureState State) : IRequest;
