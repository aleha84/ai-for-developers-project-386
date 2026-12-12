using System.Reflection;

namespace CallCalendar.Api.Tests;

public sealed class LayerBoundaryTests
{
    private const string ApiNamespace = "CallCalendar.Api";
    private const string BllNamespace = "CallCalendar.Bll";
    private const string DalNamespace = "CallCalendar.Dal";

    private static readonly Assembly ApplicationAssembly = typeof(Program).Assembly;

    [Fact]
    public void ApiPublicSurfaceDoesNotReferenceDal()
    {
        AssertPublicSurfaceHasNoTypesFrom(ApiNamespace, DalNamespace);
    }

    [Fact]
    public void BllPublicSurfaceDoesNotReferenceDalOrApi()
    {
        AssertPublicSurfaceHasNoTypesFrom(BllNamespace, DalNamespace, ApiNamespace);
    }

    [Fact]
    public void DalPublicSurfaceDoesNotReferenceBllOrApi()
    {
        AssertPublicSurfaceHasNoTypesFrom(DalNamespace, BllNamespace, ApiNamespace);
    }

    private static void AssertPublicSurfaceHasNoTypesFrom(
        string surfaceNamespace,
        params string[] forbiddenNamespaces)
    {
        var violations = PublicTypesIn(surfaceNamespace)
            .SelectMany(type => ReferencedTypes(type)
                .Where(referenced => forbiddenNamespaces.Any(
                    forbidden => IsInNamespace(referenced, forbidden)))
                .Select(referenced => $"{type.FullName} -> {referenced.FullName}"))
            .ToArray();

        Assert.True(
            violations.Length == 0,
            $"Public surface of {surfaceNamespace} references forbidden layers:{Environment.NewLine}"
                + string.Join(Environment.NewLine, violations));
    }

    private static IEnumerable<Type> PublicTypesIn(string namespaceName)
    {
        return ApplicationAssembly.GetExportedTypes()
            .Where(type => IsInNamespace(type, namespaceName));
    }

    private static bool IsInNamespace(Type type, string namespaceName)
    {
        return type.Namespace == namespaceName
            || (type.Namespace?.StartsWith(namespaceName + ".", StringComparison.Ordinal) ?? false);
    }

    private static HashSet<Type> ReferencedTypes(Type type)
    {
        var collected = new HashSet<Type>();
        Collect(type, collected);
        return collected;
    }

    private static void Collect(Type type, ISet<Type> collected)
    {
        if (type.IsGenericParameter || !collected.Add(type))
        {
            return;
        }

        if (type.HasElementType && type.GetElementType() is { } elementType)
        {
            Collect(elementType, collected);
        }

        if (type.IsGenericType)
        {
            foreach (var argument in type.GetGenericArguments())
            {
                Collect(argument, collected);
            }
        }

        if (type.BaseType is { } baseType)
        {
            Collect(baseType, collected);
        }

        foreach (var @interface in type.GetInterfaces())
        {
            Collect(@interface, collected);
        }

        const BindingFlags PublicMembers =
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        foreach (var method in type.GetMethods(PublicMembers))
        {
            Collect(method.ReturnType, collected);
            foreach (var parameter in method.GetParameters())
            {
                Collect(parameter.ParameterType, collected);
            }
        }

        foreach (var constructor in type.GetConstructors(BindingFlags.Public | BindingFlags.Instance))
        {
            foreach (var parameter in constructor.GetParameters())
            {
                Collect(parameter.ParameterType, collected);
            }
        }

        foreach (var property in type.GetProperties(PublicMembers))
        {
            Collect(property.PropertyType, collected);
        }

        foreach (var field in type.GetFields(PublicMembers))
        {
            Collect(field.FieldType, collected);
        }

        foreach (var eventInfo in type.GetEvents(PublicMembers))
        {
            if (eventInfo.EventHandlerType is { } handlerType)
            {
                Collect(handlerType, collected);
            }
        }
    }
}
