using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace ScoreTracker.Recaps.Infrastructure;

internal sealed class Forms(params Type[] leftOut)
{
    private static readonly IReadOnlyDictionary<Type, string> Collections = new Dictionary<Type, string>
    {
        [typeof(IReadOnlyList<>)] = nameof(Row),
        [typeof(IReadOnlySet<>)] = nameof(Set),
        [typeof(IReadOnlyDictionary<,>)] = nameof(Pairs),
        [typeof(Dictionary<,>)] = nameof(Pairs),
        [typeof(ILookup<,>)] = nameof(Groups)
    };

    private readonly ConcurrentDictionary<Type, Form> _known = new(Plain.All);

    public Form Of(Type type)
    {
        return _known.GetOrAdd(type, FormOf);
    }

    public string ShapeOf(Type whole)
    {
        var shapes = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var left = new Queue<Type>(new[] { whole });
        while (left.TryDequeue(out var type))
            if (shapes.TryAdd(type.ToString(), Of(type).ToString()!))
                foreach (var part in Of(type).Parts) left.Enqueue(part);

        return string.Join('\n', shapes.Select(shape => $"{shape.Key}: {shape.Value}"));
    }

    private Form FormOf(Type type)
    {
        if (type.IsEnum) return Plain.Choice(type);
        if (Nullable.GetUnderlyingType(type) is { } sometimes) return new Sometimes(sometimes, this);
        if (type.IsArray) return Collection(nameof(Row), type.GetElementType()!);
        if (type.IsGenericType && Collections.TryGetValue(type.GetGenericTypeDefinition(), out var collection))
            return Collection(collection, type.GetGenericArguments());
        if (type.IsAbstract || type.IsPrimitive || type is { IsClass: true, Namespace: "System" or "System.Collections.Generic" })
            throw new NotSupportedException($"{type} can't be written down");

        return new Thing(type, leftOut, this);
    }

    private Form Collection(string form, params Type[] parts)
    {
        return (Form)typeof(Forms).GetMethod(form)!.MakeGenericMethod(parts).Invoke(this, null)!;
    }

    public Many<T> Row<T>()
    {
        return new Many<T>(all => (IEnumerable<T>)all, all => all, this);
    }

    public Many<T> Set<T>()
    {
        return new Many<T>(all => (IEnumerable<T>)all, all => all.ToHashSet(), this);
    }

    public Many<KeyValuePair<TKey, TValue>> Pairs<TKey, TValue>() where TKey : notnull
    {
        return new Many<KeyValuePair<TKey, TValue>>(all => (IEnumerable<KeyValuePair<TKey, TValue>>)all,
            all => new Dictionary<TKey, TValue>(all), this);
    }

    public Many<KeyValuePair<TKey, TValue>> Groups<TKey, TValue>()
    {
        return new Many<KeyValuePair<TKey, TValue>>(all => ((ILookup<TKey, TValue>)all)
                .SelectMany(group => group.Select(one => new KeyValuePair<TKey, TValue>(group.Key, one))),
            all => all.ToLookup(one => one.Key, one => one.Value), this);
    }
}

internal sealed class Pen(BinaryWriter to)
{
    private readonly Dictionary<object, int> _things = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<object, int> _words = new();

    public BinaryWriter To { get; } = to;

    public bool MentionsAThingForTheFirstTime(object thing)
    {
        return MentionsForTheFirstTime(thing, _things);
    }

    public bool MentionsAWordForTheFirstTime(object word)
    {
        return MentionsForTheFirstTime(word, _words);
    }

    private bool MentionsForTheFirstTime(object one, Dictionary<object, int> known)
    {
        var isNew = known.TryAdd(one, known.Count + 1);
        To.Write7BitEncodedInt(isNew ? 0 : known[one]);
        return isNew;
    }
}

internal sealed class Eye(BinaryReader from)
{
    private readonly List<object> _things = new();
    private readonly List<object> _words = new();

    public BinaryReader From { get; } = from;

    public object Thing(Type type, Action<object> fill)
    {
        if (From.Read7BitEncodedInt() is > 0 and var place) return _things[place - 1];

        var thing = RuntimeHelpers.GetUninitializedObject(type);
        _things.Add(thing);
        fill(thing);
        return thing;
    }

    public object Word(Func<object> read)
    {
        if (From.Read7BitEncodedInt() is > 0 and var place) return _words[place - 1];

        var word = read();
        _words.Add(word);
        return word;
    }
}

internal abstract class Form
{
    public virtual IEnumerable<Type> Parts => Array.Empty<Type>();

    public abstract void Write(object? value, Pen pen);

    public abstract object? Read(Eye eye);
}

internal sealed class Plain(string name, Action<object, Pen> write, Func<Eye, object> read) : Form
{
    public static readonly IReadOnlyDictionary<Type, Form> All = new Dictionary<Type, Form>
    {
        [typeof(bool)] = new Plain("bool", (value, pen) => pen.To.Write((bool)value), eye => eye.From.ReadBoolean()),
        [typeof(int)] = new Plain("int", (value, pen) => pen.To.Write7BitEncodedInt((int)value), eye => eye.From.Read7BitEncodedInt()),
        [typeof(long)] = new Plain("long", (value, pen) => pen.To.Write((long)value), eye => eye.From.ReadInt64()),
        [typeof(double)] = new Plain("double", (value, pen) => pen.To.Write((double)value), eye => eye.From.ReadDouble()),
        [typeof(decimal)] = new Plain("decimal", (value, pen) => pen.To.Write((decimal)value), eye => eye.From.ReadDecimal()),
        [typeof(DateOnly)] = new Plain("day", (value, pen) => pen.To.Write7BitEncodedInt(((DateOnly)value).DayNumber),
            eye => DateOnly.FromDayNumber(eye.From.Read7BitEncodedInt())),
        [typeof(DateTimeOffset)] = new Plain("moment", (value, pen) =>
        {
            pen.To.Write(((DateTimeOffset)value).Ticks);
            pen.To.Write7BitEncodedInt((int)((DateTimeOffset)value).Offset.TotalMinutes);
        }, eye => new DateTimeOffset(eye.From.ReadInt64(), TimeSpan.FromMinutes(eye.From.Read7BitEncodedInt()))),
        [typeof(Guid)] = new Plain("id", (value, pen) =>
        {
            if (pen.MentionsAWordForTheFirstTime(value)) pen.To.Write(((Guid)value).ToByteArray());
        }, eye => eye.Word(() => new Guid(eye.From.ReadBytes(16)))),
        [typeof(string)] = new Plain("text", (value, pen) =>
        {
            if (pen.MentionsAWordForTheFirstTime(value)) pen.To.Write((string)value);
        }, eye => eye.Word(eye.From.ReadString))
    };

    public static Form Choice(Type type)
    {
        return new Plain(string.Join(", ", Enum.GetValues(type).Cast<object>().Select(one => $"{one} {Convert.ToInt32(one)}")),
            (value, pen) => pen.To.Write7BitEncodedInt(Convert.ToInt32(value)),
            eye => Enum.ToObject(type, eye.From.Read7BitEncodedInt()));
    }

    public override void Write(object? value, Pen pen)
    {
        write(value!, pen);
    }

    public override object Read(Eye eye)
    {
        return read(eye);
    }

    public override string ToString()
    {
        return name;
    }
}

internal sealed class Sometimes(Type type, Forms forms) : Form
{
    public override IEnumerable<Type> Parts => new[] { type };

    public override void Write(object? value, Pen pen)
    {
        pen.To.Write(value != null);
        if (value != null) forms.Of(type).Write(value, pen);
    }

    public override object? Read(Eye eye)
    {
        return eye.From.ReadBoolean() ? forms.Of(type).Read(eye) : null;
    }
}

internal sealed class Many<T>(Func<object, IEnumerable<T>> take, Func<T[], object> make, Forms forms) : Form
{
    public override IEnumerable<Type> Parts => new[] { typeof(T) };

    public override void Write(object? value, Pen pen)
    {
        var all = value == null ? null : take(value).ToArray();
        pen.To.Write7BitEncodedInt(all?.Length ?? -1);
        var form = forms.Of(typeof(T));
        foreach (var one in all ?? Array.Empty<T>()) form.Write(one, pen);
    }

    public override object? Read(Eye eye)
    {
        var many = eye.From.Read7BitEncodedInt();
        if (many < 0) return null;

        var all = new T[many];
        var form = forms.Of(typeof(T));
        for (var i = 0; i < many; i++) all[i] = (T)form.Read(eye)!;
        return make(all);
    }
}

internal sealed class Thing(Type type, IReadOnlyCollection<Type> leftOut, Forms forms) : Form
{
    private readonly FieldInfo[] _fields = FieldsOf(type).Where(field => !leftOut.Contains(field.FieldType)).ToArray();

    public override IEnumerable<Type> Parts => _fields.Select(one => one.FieldType);

    public override void Write(object? value, Pen pen)
    {
        if (!type.IsValueType)
        {
            pen.To.Write(value != null);
            if (value == null || !pen.MentionsAThingForTheFirstTime(value)) return;
        }

        foreach (var field in _fields) forms.Of(field.FieldType).Write(field.GetValue(value), pen);
    }

    public override object? Read(Eye eye)
    {
        if (!type.IsValueType) return eye.From.ReadBoolean() ? eye.Thing(type, thing => Fill(thing, eye)) : null;

        var value = RuntimeHelpers.GetUninitializedObject(type);
        Fill(value, eye);
        return value;
    }

    public override string ToString()
    {
        return string.Join(", ", _fields.Select(field => $"{field.FieldType} {field.Name}"));
    }

    private void Fill(object thing, Eye eye)
    {
        foreach (var field in _fields) field.SetValue(thing, forms.Of(field.FieldType).Read(eye));
    }

    private static IEnumerable<FieldInfo> FieldsOf(Type type)
    {
        for (var one = type; one != null && one != typeof(object); one = one.BaseType)
            foreach (var field in one.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                yield return field;
    }
}
