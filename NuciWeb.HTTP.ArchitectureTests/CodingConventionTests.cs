using System.Collections.Generic;
using System.Linq;

using NUnit.Framework;

namespace NuciWeb.HTTP.ArchitectureTests
{
    [TestFixture]
    public sealed class CodingConventionTests
    {
        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenExplicitTypesAreUsed(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindVarDeclarations(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenNoTernaryExpressionsAreUsed(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindConditionalExpressions(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenNoNullCoalescingOperatorIsUsed(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindNullCoalescingExpressions(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenLogicalOperatorsAreNotMixed(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindMixedLogicalOperators(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenNoTuplesAreUsed(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindTupleSyntax(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenNoTopLevelStatementsAreUsed(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindTopLevelStatements(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenNoRefOrOutParametersAreUsedOutsideTryMembers(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindRefOrOutParameters(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenNoOptionalParametersAreUsed(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindOptionalParameters(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenEveryControlFlowBodyUsesBraces(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindUnbracedControlFlowBodies(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenNoPublicConstantFieldsAreDeclared(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindPublicConstFields(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenNullComparisonsUsePatterns(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindEqualityNullComparisons(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenCaughtExceptionsAreRethrownBare(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindRethrownCaughtVariables(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenEmptyCatchBlocksAreDocumented(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindSwallowedExceptionsWithoutComment(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenMethodsHaveAtMostSevenParameters(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindMethodsWithTooManyParameters(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenLinesRespectTheDocumentedWidths(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindLongConditionLines(sourcePrefix, source), Is.Empty);
                    Assert.That(SourceAnalysis.FindUnwrappedParameterLists(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenExpressionBodiesStartWithTheArrow(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindExpressionBodiesEndingWithArrow(sourcePrefix, source), Is.Empty);
                }
            });
        }

        [TestCase(ArchitectureResources.ProductionSourcePrefix)]
        [TestCase(ArchitectureResources.UnitTestSourcePrefix)]
        [TestCase(ArchitectureResources.ArchitectureTestSourcePrefix)]
        [TestCase(ArchitectureResources.IntegrationTestSourcePrefix)]
        public void GivenSources_WhenChecked_ThenNoInlineFullyQualifiedTypesAreUsed(string sourcePrefix)
        {
            IReadOnlyList<string> sources = SourceAnalysis.GetSources(sourcePrefix);

            Assert.Multiple(() =>
            {
                foreach (string source in sources)
                {
                    Assert.That(SourceAnalysis.FindInlineFullyQualifiedTypes(sourcePrefix, source), Is.Empty);
                }
            });
        }
    }
}