using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.Loader;

using NuciWeb.HTTP;

using Assembly = System.Reflection.Assembly;

namespace NuciWeb.HTTP.ArchitectureTests
{
    internal static class ProductionArchitecture
    {
        internal static Assembly Assembly { get; } = typeof(HttpClientCreator).Assembly;

        internal static Architecture Model { get; } = new ArchLoader()
            .LoadAssemblies(Assembly)
            .Build();

        internal static IObjectProvider<IType> ProductionTypes { get; } = ArchRuleDefinition.Types()
            .That()
            .ResideInAssembly(Assembly)
            .As("NuciWeb.HTTP production types");
    }
}
