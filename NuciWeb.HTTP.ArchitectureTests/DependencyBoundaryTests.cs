using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;

using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.NUnit;

using NUnit.Framework;

using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace NuciWeb.HTTP.ArchitectureTests
{
    [TestFixture]
    public sealed class DependencyBoundaryTests
    {
        private static readonly string[] TestDependencyMarkers =
        [
            "Tests",
            "NUnit",
            "Moq",
            "ArchUnit",
            "Test.Sdk",
            "testhost",
            "coverlet",
        ];

        [Test]
        public void GivenProductionAssembly_WhenLoaded_ThenOnlyTheProductionAssemblyIsLoaded()
            => Assert.That(
                ProductionArchitecture.Model.Assemblies.Select(assembly => assembly.Name),
                Is.EquivalentTo(new[] { ProductionArchitecture.Assembly.GetName().Name }));

        [Test]
        public void GivenProductionAssembly_WhenLoaded_ThenItExposesTheExpectedPublicTypes()
        {
            string[] typeNames = ProductionArchitecture.Assembly.GetTypes()
                .Where(type => type.IsPublic)
                .Select(GetTypeName)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();

            Assert.That(typeNames, Is.Not.Empty, "The production assembly must expose public types.");
            Assert.That(typeNames, Is.EquivalentTo(new[]
            {
                "NuciWeb.HTTP.HttpClientCreator",
                "NuciWeb.HTTP.IUserAgentFetcher",
                "NuciWeb.HTTP.NetworkUtils",
                "NuciWeb.HTTP.UserAgentFetcher",
            }));
        }

        [Test]
        public void GivenProductionAssembly_WhenChecked_ThenInternalsAreNotExposed()
            => Assert.That(
                ProductionArchitecture.Assembly.GetCustomAttributesData()
                    .Where(attribute => attribute.AttributeType == typeof(InternalsVisibleToAttribute)),
                Is.Empty,
                "The production assembly must not expose internals to friend assemblies.");

        [Test]
        public void GivenProductionAssembly_WhenChecked_ThenTestDependenciesAreAbsent()
        {
            AssemblyName[] references = ProductionArchitecture.Assembly.GetReferencedAssemblies();

            Assert.That(references, Is.Not.Empty, "The production assembly references must be inspected.");
            Assert.That(
                references.Select(GetReferenceName).Where(IsTestDependency),
                Is.Empty,
                "The production assembly must remain independent of test frameworks.");
        }

        [Test]
        public void GivenProductionAssembly_WhenChecked_ThenOnlyAllowedAssembliesAreReferenced()
        {
            string[] allowedAssemblies =
            [
                "System.Runtime",
                "System.Collections",
                "System.Collections.Concurrent",
                "System.Linq",
                "System.Net.Http",
                "System.Net.NetworkInformation",
                "System.Net.Ping",
                "System.Net.NameResolution",
                "System.Net.Primitives",
                "System.Net.Sockets",
                "System.Runtime.InteropServices",
                "System.Text.RegularExpressions",
                "System.Threading",
                "System.Threading.Tasks",
                "System.Threading.Thread",
                "System.Private.Uri",
                "netstandard",
                "NuciExtensions",
            ];

            AssemblyName[] references = ProductionArchitecture.Assembly.GetReferencedAssemblies();

            Assert.That(references, Is.Not.Empty, "The production assembly references must be inspected.");
            Assert.That(
                references.Select(GetReferenceName).Where(reference => !allowedAssemblies.Contains(reference, StringComparer.Ordinal)),
                Is.Empty,
                "The production assembly must only reference the documented assemblies.");
        }

        [TestCase("Microsoft.AspNetCore")]
        [TestCase("Microsoft.EntityFrameworkCore")]
        [TestCase("Microsoft.Extensions.DependencyInjection")]
        [TestCase("Microsoft.Extensions.Logging")]
        [TestCase("Amazon.DynamoDBv2")]
        [TestCase("Dapper")]
        [TestCase("MediatR")]
        [TestCase("NUnit")]
        [TestCase("Moq")]
        [TestCase("ArchUnit")]
        public void GivenProductionAssembly_WhenChecked_ThenForbiddenAssembliesAreAbsent(string forbiddenAssembly)
        {
            AssemblyName[] references = ProductionArchitecture.Assembly.GetReferencedAssemblies();

            Assert.That(
                references.Select(GetReferenceName).Where(reference => reference.Contains(forbiddenAssembly, StringComparison.OrdinalIgnoreCase)),
                Is.Empty,
                $"The production assembly must not reference {forbiddenAssembly}.");
        }

        [Test]
        public void GivenProductionTypes_WhenChecked_ThenTheyResideInTheProductionNamespace()
        {
            AssertHasProductionTypes();

            Types().That().Are(ProductionArchitecture.ProductionTypes).Should()
                .ResideInNamespace("NuciWeb.HTTP")
                .Because("all production types must reside in the NuciWeb.HTTP namespace")
                .Check(ProductionArchitecture.Model);
        }

        [Test]
        public void GivenPublicTypes_WhenChecked_ThenTheyDoNotExposeArchUnitOrNUnit()
        {
            AssertHasProductionTypes();

            IObjectProvider<IType> publicTypes = Types()
                .That()
                .Are(ProductionArchitecture.ProductionTypes)
                .And()
                .ArePublic();

            AssertHasTypes(publicTypes, "the public API surface");

            Types().That().Are(publicTypes).Should().NotDependOnAny(
                Types().That().ResideInNamespace("ArchUnitNET"))
                .Because("the public API must not depend on architecture test infrastructure")
                .Check(ProductionArchitecture.Model);
        }

        [Test]
        public void GivenProductionTypes_WhenChecked_ThenTheHttpClientCreatorUsesTheUserAgentAbstraction()
        {
            IObjectProvider<IType> creator = Types().That().HaveFullName("NuciWeb.HTTP.HttpClientCreator");

            AssertHasTypes(creator, "the client creator boundary");

            Types().That().Are(creator).Should().DependOnAny(
                Types().That().HaveFullName("NuciWeb.HTTP.IUserAgentFetcher"))
                .Because("the client creator must acquire user-agent headers through the abstraction")
                .Check(ProductionArchitecture.Model);
        }

        [Test]
        public void GivenProductionTypes_WhenChecked_ThenTheUserAgentFetcherImplementsTheAbstraction()
        {
            IObjectProvider<IType> fetcher = Types().That().HaveFullName("NuciWeb.HTTP.UserAgentFetcher");

            AssertHasTypes(fetcher, "the user-agent fetcher boundary");

            Type fetcherType = typeof(UserAgentFetcher);

            Assert.That(
                typeof(IUserAgentFetcher).IsAssignableFrom(fetcherType),
                Is.True,
                "UserAgentFetcher must implement the documented abstraction.");
        }

        [Test]
        public void GivenProductionTypes_WhenChecked_ThenNoHttpClientIsConstructedOutsideTheCreatorAndNetworkUtils()
        {
            IObjectProvider<MethodMember> networkMembers = MethodMembers()
                .That()
                .AreDeclaredIn(Types().That().HaveFullName("NuciWeb.HTTP.NetworkUtils"))
                .Or()
                .AreDeclaredIn(Types().That().HaveFullName("NuciWeb.HTTP.HttpClientCreator"));

            AssertHasMembers(networkMembers, "the documented client construction boundary");

            MethodMembers().That().AreDeclaredIn(ProductionArchitecture.ProductionTypes)
                .And().AreNot(networkMembers)
                .Should().NotDependOnAny(
                    Types().That().HaveFullName("System.Net.Http.HttpClient"))
                .Because("HttpClient instances must be created through the documented helpers")
                .Check(ProductionArchitecture.Model);
        }

        [Test]
        public void GivenProductionTypes_WhenChecked_ThenNoTypeIsNestedInTheProductionAssembly()
        {
            Type[] nestedPublicTypes = ProductionArchitecture.Assembly.GetTypes()
                .Where(type => type.IsNested && type.IsNestedPublic)
                .ToArray();

            Assert.That(
                nestedPublicTypes.Select(GetTypeName),
                Is.Empty,
                "The production assembly must not expose nested public types.");
        }

        [Test]
        public void GivenProductionTypes_WhenChecked_ThenEveryPublicClassHasAColocatedInterface()
        {
            Type[] publicInstanceClasses = ProductionArchitecture.Assembly.GetTypes()
                .Where(type => type.IsPublic && type.IsClass && !type.IsAbstract && !type.IsSealed)
                .ToArray();

            foreach (Type type in publicInstanceClasses)
            {
                string expectedInterface = $"NuciWeb.HTTP.I{type.Name}";

                Assert.That(
                    ProductionArchitecture.Assembly.GetType(expectedInterface),
                    Is.Not.Null,
                    $"{GetTypeName(type)} must have a colocated '{expectedInterface}' interface.");
            }
        }

        private static void AssertHasProductionTypes()
            => AssertHasTypes(ProductionArchitecture.ProductionTypes, "the production boundary");

        private static string GetTypeName(Type type)
        {
            if (type.FullName is null)
            {
                return type.Name;
            }

            return type.FullName;
        }

        private static string GetReferenceName(AssemblyName reference)
        {
            if (reference.Name is null)
            {
                return string.Empty;
            }

            return reference.Name;
        }

        private static void AssertHasTypes(
            IObjectProvider<IType> selection,
            string boundaryName)
            => Assert.That(
                selection.GetObjects(ProductionArchitecture.Model),
                Is.Not.Empty,
                $"The {boundaryName} must select production types.");

        private static void AssertHasMembers(
            IObjectProvider<MethodMember> selection,
            string boundaryName)
            => Assert.That(
                selection.GetObjects(ProductionArchitecture.Model),
                Is.Not.Empty,
                $"The {boundaryName} must select production members.");

        private static bool IsTestDependency(string? reference)
        {
            if (reference is null)
            {
                return false;
            }

            return TestDependencyMarkers.Any(marker => reference.Contains(marker, StringComparison.OrdinalIgnoreCase));
        }
    }
}
