using System.Collections.Generic;

using NUnit.Framework;

namespace NuciWeb.HTTP.ArchitectureTests
{
    [TestFixture]
    public sealed class NamingConventionTests
    {
        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenBuiltInAliasesAreUsed(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindBclTypeIdentifiers(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenTypesUsePascalCase(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindNonPascalCaseTypeNames(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenMethodsUsePascalCase(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindNonPascalCaseMethodNames(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenPrivateFieldsAvoidUnderscorePrefixes(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindUnderscorePrivateFields(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenInterfacesUseTheIPrefix(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindInterfacesWithoutPrefix(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenBooleanNamesUsePermittedForms(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindForbiddenBooleanNames(sourcePrefix, source), Is.Empty);
                }
            });
        }
    }
}