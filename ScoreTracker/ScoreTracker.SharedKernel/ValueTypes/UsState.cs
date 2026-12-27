using ScoreTracker.Domain.Exceptions;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.SharedKernel.ValueTypes;

public sealed record UsState
{
    internal UsState(string code, string name)
    {
        Code = code;
        Name = name;
    }

    public string Code { get; }

    public string Name { get; }

    public static UsState From(string code)
    {
        return Places.States.FirstOrDefault(state => state.Code == code) ?? throw new InvalidStateException(code);
    }

    public override string ToString()
    {
        return Name;
    }
}
