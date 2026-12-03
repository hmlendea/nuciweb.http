using System;
using System.Collections.Generic;
using System.Linq;

using NUnit.Framework;

namespace NuciWeb.HTTP.ArchitectureTests
{
    [TestFixture]
    public sealed class ArchitectureSuiteIntegrityTests
    {
        [Test]
        public void GivenEmbeddedSources_WhenLoaded_ThenAllThreeSourceSetsArePresent()
        {
            Assert.Multiple(() =>
            {
                Assert.That(
                    ArchitectureResources.GetResourcePaths(ArchitectureResources.ProductionSourcePrefix),
                    Is.Not.Empty,
                    "No production sources were embedded.");
                Assert.That(
                    ArchitectureResources.GetResourcePaths(ArchitectureResources.UnitTestSourcePrefix),
                    Is.Not.Empty,
                    "No unit test sources were embedded.");
                Assert.That(
                    ArchitectureResources.GetResourcePaths(ArchitectureResources.ArchitectureTestSourcePrefix),
                    Is.Not.Empty,
                    "No architecture test sources were embedded.");
                Assert.That(
                    ArchitectureResources.GetResourcePaths(ArchitectureResources.IntegrationTestSourcePrefix),
                    Is.Not.Empty,
                    "No integration test sources were embedded.");
            });
        }

        [Test]
        public void GivenEmbeddedResources_WhenLoaded_ThenEverySourceIsABlockNamespaceCSharpFile()
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(ArchitectureResources.ProductionSourcePrefix);

            Assert.That(
                sources.Where(source => !source.EndsWith(".cs", StringComparison.Ordinal)),
                Is.Empty,
                "Only C# production sources may be embedded.");
        }

        [Test]
        public void GivenEmbeddedProjectFiles_WhenLoaded_ThenAllProjectsAndTheSolutionArePresent()
        {
            Assert.Multiple(() =>
            {
                Assert.That(
                    ArchitectureResources.ReadResource(ArchitectureResources.ProjectFilePrefix, "NuciWeb.HTTP.slnx"),
                    Is.Not.Empty);
                Assert.That(
                    ArchitectureResources.ReadResource(ArchitectureResources.ProjectFilePrefix, "NuciWeb.HTTP/NuciWeb.HTTP.csproj"),
                    Is.Not.Empty);
                Assert.That(
                    ArchitectureResources.ReadResource(ArchitectureResources.ProjectFilePrefix, "NuciWeb.HTTP.UnitTests/NuciWeb.HTTP.UnitTests.csproj"),
                    Is.Not.Empty);
                Assert.That(
                    ArchitectureResources.ReadResource(ArchitectureResources.ProjectFilePrefix, "NuciWeb.HTTP.ArchitectureTests/NuciWeb.HTTP.ArchitectureTests.csproj"),
                    Is.Not.Empty);
                Assert.That(
                    ArchitectureResources.ReadResource(ArchitectureResources.ProjectFilePrefix, "NuciWeb.HTTP.IntegrationTests/NuciWeb.HTTP.IntegrationTests.csproj"),
                    Is.Not.Empty);
            });
        }

        [Test]
        public void GivenMissingResource_WhenRead_ThenItThrows()
            => Assert.Throws<InvalidOperationException>(
                () => ArchitectureResources.ReadResource(
                    ArchitectureResources.ProjectFilePrefix,
                    "NuciWeb.HTTP.DoesNotExist.csproj"));

        [Test]
        public void GivenUnknownPrefix_WhenRead_ThenItThrows()
            => Assert.Throws<InvalidOperationException>(
                () => ArchitectureResources.ReadResource(
                    "DoesNotExist/",
                    "Missing.cs"));
    }
}
