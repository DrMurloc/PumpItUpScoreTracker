namespace ScoreTracker.Data.Persistence;

[AttributeUsage(AttributeTargets.Class)]
public sealed class PurgeKeyAttribute : Attribute
{
    public PurgeKeyAttribute(string propertyName)
    {
        PropertyName = propertyName;
    }

    public string PropertyName { get; }
}
