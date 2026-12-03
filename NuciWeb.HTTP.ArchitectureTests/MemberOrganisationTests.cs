using System.Collections.Generic;

using NUnit.Framework;

namespace NuciWeb.HTTP.ArchitectureTests
{
    [TestFixture]
    public sealed class MemberOrganisationTests
    {
        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenMembersDeclareAccessibility(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindMembersWithoutAccessibility(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenMembersFollowTheDocumentedOrder(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindMemberOrderViolations(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenFieldsFollowTheDocumentedSubgroupOrder(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindFieldSubgroupOrderViolations(sourcePrefix, source), Is.Empty);
                }
            });
        }
    }
}