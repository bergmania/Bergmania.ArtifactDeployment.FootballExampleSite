using System.Reflection;

namespace FootballClub.UnitTests;

/// <summary>
/// A stand-in for an interface with only the members a test needs. Every call goes to the handler, which returns the
/// result (and may set out arguments); anything it doesn't handle returns the default value.
/// </summary>
public class Fake<T> : DispatchProxy where T : class
{
    private Func<MethodInfo, object?[], object?> _handler = (_, _) => null;

    public static T Create(Func<MethodInfo, object?[], object?> handler)
    {
        T proxy = Create<T, Fake<T>>();
        ((Fake<T>)(object)proxy)._handler = handler;
        return proxy;
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        ArgumentNullException.ThrowIfNull(targetMethod);
        object? result = _handler(targetMethod, args ?? []);
        if (result is null && targetMethod.ReturnType.IsValueType && targetMethod.ReturnType != typeof(void))
        {
            return Activator.CreateInstance(targetMethod.ReturnType);
        }

        return result;
    }
}
