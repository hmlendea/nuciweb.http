using System.Collections.Generic;

using NUnit.Framework;

namespace NuciWeb.HTTP.ArchitectureTests
{
    [TestFixture]
    public sealed class TypeDeclarationConventionTests
    {
        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenNoPartialDeclarationsAreUsed(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindPartialDeclarations(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenNoInitOnlyAccessorsAreUsed(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindInitOnlyAccessors(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        public void GivenProductionSources_WhenChecked_ThenEveryEligibleClassIsSealed(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindUnsealedClasses(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        public void GivenProductionSources_WhenChecked_ThenPublicMembersAreDocumented(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindUndocumentedPublicMembers(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        public void GivenProductionSources_WhenChecked_ThenPublicMembersReturnEnumerableContracts(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindPublicCollectionReturns(sourcePrefix, source), Is.Empty);
                }
            });
        }
    }
}