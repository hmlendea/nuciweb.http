using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace NuciWeb.HTTP.ArchitectureTests
{
    [TestFixture]
    public sealed class SourceFileConventionTests
    {
        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenEveryFileDeclaresOneMatchingTopLevelType(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            foreach (string source in sources)
            {
                IReadOnlyList<string> declaredTypes = SourceAnalysis.GetTopLevelTypeNames(sourcePrefix, source);

                Assert.That(
                    declaredTypes,
                    Has.Count.EqualTo(1),
                    $"{source}: exactly one top-level type is required.");
                Assert.That(
                    declaredTypes[0],
                    Is.EqualTo(SourceAnalysis.GetFileStem(source)),
                    $"{source}: the top-level type must match the file name.");
            }
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenTheyUseBlockNamespaces(string sourcePrefix)
        {
            foreach (string source in SourceAnalysis.GetSources(sourcePrefix))
            {
                Assert.That(
                    SourceAnalysis.FindFileScopedNamespaces(sourcePrefix, source),
                    Is.Empty);
            }
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenTheyUseTheRequiredFileDirectives(string sourcePrefix)
        {
            foreach (string source in SourceAnalysis.GetSources(sourcePrefix))
            {
                Assert.Multiple(() =>
                {
                    Assert.That(SourceAnalysis.FindRegions(sourcePrefix, source), Is.Empty);
                    Assert.That(SourceAnalysis.FindNullableDirectives(sourcePrefix, source), Is.Empty);
                    Assert.That(SourceAnalysis.FindGlobalUsings(sourcePrefix, source), Is.Empty);
                    Assert.That(SourceAnalysis.FindTrailingWhitespace(sourcePrefix, source), Is.Empty);
                    Assert.That(SourceAnalysis.FindBlankLinesBeforeClosingDelimiters(sourcePrefix, source), Is.Empty);
                    Assert.That(SourceAnalysis.FindMissingBlankLineBeforeNamespace(sourcePrefix, source), Is.Empty);
                });
            }
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenUsingGroupsAreAlphabetised(string sourcePrefix)
        {
            foreach (string source in SourceAnalysis.GetSources(sourcePrefix))
            {
                Assert.That(
                    SourceAnalysis.FindUnalphabeticalUsingGroups(sourcePrefix, source),
                    Is.Empty);
            }
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenNoNestedTypesAreImplicitlyPublic(string sourcePrefix)
        {
            foreach (string source in SourceAnalysis.GetSources(sourcePrefix))
            {
                Assert.That(
                    SourceAnalysis.FindNestedTypesWithoutPrivateModifier(sourcePrefix, source),
                    Is.Empty);
            }
        }
    }
}
