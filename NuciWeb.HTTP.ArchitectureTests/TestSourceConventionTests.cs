using System.Collections.Generic;

using NUnit.Framework;

namespace NuciWeb.HTTP.ArchitectureTests
{
    [TestFixture]
    public sealed class TestSourceConventionTests
    {
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        public void GivenUnitTestSources_WhenChecked_ThenEveryTestUsesTheGivenWhenThenName(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindTestMethodsWithoutGivenWhenThenName(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        public void GivenUnitTestSources_WhenChecked_ThenOnlyTheNUnitConstraintModelIsUsed(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindLegacyAssertions(sourcePrefix, source), Is.Empty);
                    Assert.That(SourceAnalysis.FindRedundantTrueAssertions(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        public void GivenUnitTestSources_WhenChecked_ThenParameterisedTestsDeclareAtLeastTwoCases(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindTestMethodsWithSingleTestCase(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        public void GivenUnitTestSources_WhenChecked_ThenFixturesAreSealed(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindFixtureClassesWithoutSealedModifier(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        public void GivenUnitTestSources_WhenChecked_ThenPrivateStaticHelpersFollowTheTests(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindPrivateStaticHelpersBeforeTests(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        public void GivenUnitTestSources_WhenChecked_ThenNonPublicCodeIsNotReachedByReflection(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindReflectionUsage(sourcePrefix, source), Is.Empty);
                }
            });
        }
    }
}