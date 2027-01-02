using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ResumeConstructor.Core.DAL.Persistence;

namespace ResumeConstructor.Core.IntegrationTests.Persistence;

/// <summary>
/// Reads what the proofs of the bans compare: the EF Core entries of a banned-API list, which the build copies
/// beside the test assembly, and the public methods of the EF Core assemblies that the data access layer uses,
/// with the documentation id that the compiler matches an entry with.
/// </summary>
internal static class BannedEntries
{
    /// <summary>Reads the documentation ids of the EF Core methods that a banned-API list names.</summary>
    /// <param name="listFileName">The file name of the list, beside the test assembly.</param>
    /// <returns>The ids, without their messages, in the order of the list.</returns>
    public static string[] ReadEfCoreIds(string listFileName)
    {
        string path = Path.Combine(path1: AppContext.BaseDirectory, path2: listFileName);
        return [.. File.ReadAllLines(path: path)
                .Where(predicate: line => line.StartsWith(
                        value: EfCoreMethodPrefix,
                        comparisonType: StringComparison.Ordinal))
                .Select(selector: line => line.Split(separator: ';', count: 2)[0])];
    }

    /// <summary>Reads the public methods of the EF Core assemblies that the data access layer references.</summary>
    /// <returns>The methods, each from the type that declares it.</returns>
    public static MethodInfo[] ReadEfCoreMethods()
    {
        return [.. typeof(ResumeDbContext).Assembly.GetReferencedAssemblies()
                .Where(predicate: name => name.Name is not null && name.Name.StartsWith(
                        value: EfCoreNamespace,
                        comparisonType: StringComparison.Ordinal))
                .Select(selector: name => Assembly.Load(assemblyRef: name))
                .SelectMany(selector: assembly => assembly.GetExportedTypes())
                .SelectMany(selector: type => type.GetMethods(bindingAttr: DeclaredPublicMethods))];
    }

    /// <summary>Gives the documentation id of a method, with its type, its name and its whole parameter list.</summary>
    /// <param name="method">The method.</param>
    /// <returns>The id, as an entry of a banned-API list writes it.</returns>
    public static string DocumentationId(MethodInfo method)
    {
        string arity = method.IsGenericMethodDefinition
                ? $"``{method.GetGenericArguments().Length}"
                : string.Empty;
        ParameterInfo[] parameters = method.GetParameters();
        string parameterList = parameters.Length == 0
                ? string.Empty
                : $"({string.Join(separator: ',', values: parameters.Select(selector: TypeIdOfParameter))})";
        return $"M:{method.DeclaringType?.FullName}.{method.Name}{arity}{parameterList}";
    }

    private const string EfCoreNamespace = "Microsoft.EntityFrameworkCore";
    private const string EfCoreMethodPrefix = "M:" + EfCoreNamespace;

    private const BindingFlags DeclaredPublicMethods =
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private static string TypeIdOfParameter(ParameterInfo parameter)
    {
        return TypeId(type: parameter.ParameterType);
    }

    private static string TypeId(Type type)
    {
        if (type.IsGenericMethodParameter)
        {
            return $"``{type.GenericParameterPosition}";
        }

        if (type.IsGenericTypeParameter)
        {
            return $"`{type.GenericParameterPosition}";
        }

        if (type.GetElementType() is Type elementType)
        {
            return TypeId(type: elementType) + (type.IsArray ? "[]" : "@");
        }

        if (!type.IsGenericType)
        {
            return type.FullName ?? type.Name;
        }

        string definition = type.GetGenericTypeDefinition().FullName ?? type.Name;
        IEnumerable<string> arguments = type.GetGenericArguments().Select(selector: TypeId);
        return $"{definition.Split(separator: '`', count: 2)[0]}{{{string.Join(separator: ',', values: arguments)}}}";
    }
}
