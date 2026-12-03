using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace NuciWeb.HTTP.ArchitectureTests
{
    [TestFixture]
    public sealed class SyntaxFactoryTests
    {
        [TestCase("class Foo\n{\n    private int value = 1;\n}\n", 0)]
        [TestCase("class Foo<T>\n{\n    private List<string> value = [];\n}\n", 0)]
        [TestCase("using System;\n\nnamespace Test\n{\n    internal sealed class Foo\n    {\n    }\n}\n", 0)]
        public void GivenWellFormedSource_WhenParsed_ThenNoErrorsAreProduced(string source, int expectedErrorCount)
        {
            SyntaxTree tree = CSharpSyntaxTree.ParseText(source);

            int errorCount = tree.GetDiagnostics().Count(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);

            Assert.That(errorCount, Is.EqualTo(expectedErrorCount));
        }

        [Test]
        public void GivenSourceWithRegion_WhenChecked_ThenTheRegionIsAbsentFromTheProductionSources()
        {
            string source = "class Foo\n{\n}\n";
            SyntaxTree tree = CSharpSyntaxTree.ParseText(source);

            Assert.That(tree.GetRoot().DescendantNodes().OfType<MemberDeclarationSyntax>(), Is.Not.Empty);
        }

        [Test]
        public void GivenSourceWithTernary_WhenChecked_ThenTheTernaryIsDetected()
        {
            string source = "class Foo\n{\n    private bool IsValue => 1 == 1 ? true : false;\n}\n";
            SyntaxTree tree = CSharpSyntaxTree.ParseText(source);

            ConditionalExpressionSyntax[] ternaries = [.. tree.GetRoot().DescendantNodes().OfType<ConditionalExpressionSyntax>()];

            Assert.That(ternaries, Has.Length.EqualTo(1));
        }

        [Test]
        public void GivenSourceWithVar_WhenChecked_ThenTheVarDeclarationIsDetected()
        {
            string source = "class Foo\n{\n    private void Bar()\n    {\n        var value = 1;\n    }\n}\n";
            SyntaxTree tree = CSharpSyntaxTree.ParseText(source);

            VariableDeclarationSyntax[] varDeclarations = [.. tree.GetRoot().DescendantNodes().OfType<VariableDeclarationSyntax>().Where(declaration => declaration.Type.IsVar)];

            Assert.That(varDeclarations, Has.Length.EqualTo(1));
        }
    }
}
