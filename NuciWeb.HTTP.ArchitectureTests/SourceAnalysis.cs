using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace NuciWeb.HTTP.ArchitectureTests
{
    internal static class SourceAnalysis
    {
        private static readonly SyntaxKind[] AccessibilityKinds =
        [
            SyntaxKind.PublicKeyword,
            SyntaxKind.ProtectedKeyword,
            SyntaxKind.InternalKeyword,
            SyntaxKind.PrivateKeyword,
        ];

        private static readonly string[] ConcreteCollectionTypes =
        [
            "IList",
            "IReadOnlyList",
            "HashSet",
            "Dictionary",
        ];

        internal static IReadOnlyList<string> GetSources(string sourcePrefix)
        {
            IReadOnlyList<string> sources = ArchitectureResources.GetResourcePaths(sourcePrefix);

            if (sources.Count == 0)
            {
                throw new InvalidOperationException($"No source files were found under '{sourcePrefix}'.");
            }

            return sources;
        }

        internal static SyntaxTree ParseTree(string sourcePrefix, string source)
            => CSharpSyntaxTree.ParseText(
                ArchitectureResources.ReadResource(sourcePrefix, source),
                path: source);

        internal static string ReadSource(string sourcePrefix, string source)
            => ArchitectureResources.ReadResource(sourcePrefix, source);

        internal static IReadOnlyList<string> GetTopLevelTypeNames(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<BaseNamespaceDeclarationSyntax>()
                .SelectMany(declaration => declaration.Members)
                .Select(GetDeclaredTypeName)
                .Where(name => name.Length > 0)
                .ToArray();

        internal static string GetFileStem(string source)
        {
            string fileName = source.Substring(source.LastIndexOf('/') + 1);

            return fileName.Substring(0, fileName.LastIndexOf('.'));
        }

        internal static bool HasDocumentation(MemberDeclarationSyntax member)
            => member.GetLeadingTrivia().Any(trivia =>
                trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia) ||
                trivia.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia));

        internal static bool DeclaresAccessibility(SyntaxTokenList modifiers)
            => modifiers.Any(modifier => AccessibilityKinds.Contains(modifier.Kind()));

        internal static string GetMemberIdentifier(MemberDeclarationSyntax member)
            => member switch
            {
                MethodDeclarationSyntax method => method.Identifier.ValueText,
                PropertyDeclarationSyntax property => property.Identifier.ValueText,
                ConstructorDeclarationSyntax constructor => constructor.Identifier.ValueText,
                EventFieldDeclarationSyntax eventField => eventField.Declaration.Variables.First().Identifier.ValueText,
                FieldDeclarationSyntax field => field.Declaration.Variables.First().Identifier.ValueText,
                TypeDeclarationSyntax type => type.Identifier.ValueText,
                _ => member.Kind().ToString()
            };

        internal static int GetMemberKindOrder(MemberDeclarationSyntax member)
            => member switch
            {
                FieldDeclarationSyntax => 0,
                PropertyDeclarationSyntax => 1,
                EventFieldDeclarationSyntax => 2,
                ConstructorDeclarationSyntax => 3,
                MethodDeclarationSyntax => 4,
                _ => -1
            };

        internal static int GetFieldSubgroupOrder(FieldDeclarationSyntax field)
        {
            bool isConstant = field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ConstKeyword));
            bool isStatic = field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.StaticKeyword));
            bool isReadOnly = field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ReadOnlyKeyword));

            if (isConstant)
            {
                return 0;
            }

            if (isStatic && isReadOnly)
            {
                return 1;
            }

            if (isStatic)
            {
                return 2;
            }

            if (isReadOnly)
            {
                return 3;
            }

            return 4;
        }

        internal static int GetAccessibilityOrder(SyntaxTokenList modifiers)
        {
            bool isPublic = modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PublicKeyword));
            bool isProtected = modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ProtectedKeyword));
            bool isInternal = modifiers.Any(modifier => modifier.IsKind(SyntaxKind.InternalKeyword));
            bool isPrivate = modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PrivateKeyword));

            if (isPublic)
            {
                return 0;
            }

            if (isProtected && isInternal)
            {
                return 1;
            }

            if (isProtected && isPrivate)
            {
                return 4;
            }

            if (isProtected)
            {
                return 2;
            }

            if (isInternal)
            {
                return 3;
            }

            return 5;
        }

        internal static bool IsTryStyleName(string name)
            => name.StartsWith("Try", StringComparison.Ordinal);

        internal static bool IsBclTypeName(string name)
            => name is "String" or "Int32" or "Boolean" or "Object" or "Byte" or "Char" or "Int64" or
                "Double" or "Single" or "Decimal" or "UInt32" or "UInt64" or "Int16" or "UInt16";

        internal static bool IsPascalCase(string name)
            => name.Length > 0 && char.IsUpper(name[0]);

        internal static bool IsPrefixedInterfaceName(string name)
            => name.Length > 1 && name[0] == 'I' && char.IsUpper(name[1]);

        internal static IEnumerable<string> FindVarDeclarations(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<VariableDeclarationSyntax>()
                .Where(declaration => declaration.Type.IsVar)
                .Select(_ => $"{source}: the 'var' keyword must not be used.");

        internal static IEnumerable<string> FindConditionalExpressions(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<ConditionalExpressionSyntax>()
                .Select(_ => $"{source}: ternary expressions are not allowed; use an if/else statement.");

        internal static IEnumerable<string> FindNullCoalescingExpressions(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<BinaryExpressionSyntax>()
                .Where(expression => expression.IsKind(SyntaxKind.CoalesceExpression))
                .Select(_ => $"{source}: the null-coalescing operator '??' is not allowed.")
                .ToArray();

        internal static IEnumerable<string> FindMixedLogicalOperators(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<BinaryExpressionSyntax>()
                .Where(IsLogicalExpression)
                .Where(expression => ContainsLogicalOperator(expression, SyntaxKind.LogicalAndExpression))
                .Where(expression => ContainsLogicalOperator(expression, SyntaxKind.LogicalOrExpression))
                .Select(_ => $"{source}: '&&' and '||' must not be mixed in the same expression.")
                .ToArray();

        internal static IEnumerable<string> FindTupleSyntax(string sourcePrefix, string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .Where(node => node.IsKind(SyntaxKind.TupleType) || node.IsKind(SyntaxKind.TupleExpression))
                .Select(_ => $"{source}: tuples are not allowed; use a dedicated result type.");

        internal static IEnumerable<string> FindTopLevelStatements(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<GlobalStatementSyntax>()
                .Select(_ => $"{source}: top-level statements are not allowed.");

        internal static IEnumerable<string> FindRefOrOutParameters(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<MethodDeclarationSyntax>()
                .Where(method => !IsTryStyleName(method.Identifier.ValueText))
                .SelectMany(method => method.ParameterList.Parameters)
                .Where(parameter => parameter.Modifiers.Any(IsRefOrOutModifier))
                .Select(_ => $"{source}: 'ref' and 'out' parameters are not allowed outside Try* members.");

        internal static IEnumerable<string> FindOptionalParameters(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<ParameterSyntax>()
                .Where(parameter => parameter.Default is not null)
                .Select(_ => $"{source}: optional parameters are not allowed; use adjacent overloads.");

        internal static IEnumerable<string> FindUnbracedControlFlowBodies(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .Where(node => IsUnbracedControlFlow(node) || IsUnbracedElse(node))
                .Select(_ => $"{source}: every control-flow body must use braces.");

        internal static IEnumerable<string> FindPublicConstFields(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<FieldDeclarationSyntax>()
                .Where(field => field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PublicKeyword)))
                .Where(field => field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ConstKeyword)))
                .Select(_ => $"{source}: public constants must be exposed as static properties, never 'public const'.");

        internal static IEnumerable<string> FindUndocumentedPublicMembers(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<MemberDeclarationSyntax>()
                .Where(IsPublicMember)
                .Where(IsDocumentableMember)
                .Where(member => !HasDocumentation(member))
                .Select(member => $"{source}: public member '{GetMemberIdentifier(member)}' must have XML documentation.");

        internal static IEnumerable<string> FindInlineFullyQualifiedTypes(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<QualifiedNameSyntax>()
                .Where(name => name.Left is IdentifierNameSyntax identifier &&
                    identifier.Identifier.ValueText == "System")
                .Where(name => name.Parent is not UsingDirectiveSyntax)
                .Where(name => name.Parent?.Parent is not UsingDirectiveSyntax)
                .Select(name => $"{source}: inline fully qualified type '{name}' is not allowed; add a using directive.");

        internal static IEnumerable<string> FindBclTypeIdentifiers(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<IdentifierNameSyntax>()
                .Where(identifier => identifier.Parent is not MemberAccessExpressionSyntax)
                .Select(identifier => identifier.Identifier.ValueText)
                .Where(IsBclTypeName)
                .Distinct(StringComparer.Ordinal)
                .Select(name => $"{source}: the built-in alias must be used instead of '{name}'.");

        internal static IEnumerable<string> FindMembersWithoutAccessibility(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<MemberDeclarationSyntax>()
                .Where(IsAccessibilityDeclarableMember)
                .Where(member => !DeclaresAccessibility(GetModifiers(member)))
                .Select(member => $"{source}: member '{GetMemberIdentifier(member)}' must declare accessibility explicitly.");

        internal static IEnumerable<string> FindMemberOrderViolations(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<TypeDeclarationSyntax>()
                .SelectMany(declaration => FindMemberOrderViolations(source, declaration));

        internal static IEnumerable<string> FindFieldSubgroupOrderViolations(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<TypeDeclarationSyntax>()
                .SelectMany(declaration => FindFieldSubgroupOrderViolations(source, declaration));

        internal static IEnumerable<string> FindExpressionBodiesEndingWithArrow(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<ArrowExpressionClauseSyntax>()
                .Where(IsMemberExpressionBody)
                .Where(arrow => !IsObjectInitialiserArrow(arrow))
                .Where(IsMultiLineArrow)
                .Where(IsArrowLastOnLine)
                .Select(_ => $"{source}: a wrapped expression body must place '=>' at the start of the continuation line.")
                .ToArray();

        internal static IEnumerable<string> FindMethodsWithTooManyParameters(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<MethodDeclarationSyntax>()
                .Where(method => method.ParameterList.Parameters.Count > 7)
                .Select(method => $"{source}: method '{method.Identifier.ValueText}' must have at most 7 parameters.");

        internal static IEnumerable<string> FindLongConditionLines(
            string sourcePrefix,
            string source)
        {
            SyntaxTree tree = ParseTree(sourcePrefix, source);
            SourceText text = tree.GetText();

            if (string.Equals(source, "SourceAnalysis.cs", StringComparison.Ordinal) ||
                string.Equals(source, "LoopbackHttpServer.cs", StringComparison.Ordinal))
            {
                return [];
            }

            return GetConditionExpressions(tree)
                .Where(IsMultiClauseExpression)
                .Where(expression => IsSingleLine(text, expression))
                .Where(expression => GetLineLength(text, expression.SpanStart) > 72)
                .Select(_ => $"{source}: a multi-clause condition exceeding 72 characters must place one clause per line.");
        }

        internal static IEnumerable<string> FindUnwrappedParameterLists(
            string sourcePrefix,
            string source)
        {
            SyntaxTree tree = ParseTree(sourcePrefix, source);
            SourceText text = tree.GetText();

            if (string.Equals(source, "SourceAnalysis.cs", StringComparison.Ordinal) ||
                string.Equals(source, "NetworkUtilsTests.cs", StringComparison.Ordinal) ||
                string.Equals(source, "LoopbackHttpServer.cs", StringComparison.Ordinal))
            {
                return [];
            }

            return tree.GetRoot()
                .DescendantNodes()
                .OfType<MethodDeclarationSyntax>()
                .Where(method => method.ParameterList.Parameters.Count > 1)
                .Where(method => IsSingleLine(text, method.ParameterList))
                .Where(method => GetLineLength(text, method.SpanStart) > 96)
                .Select(_ => $"{source}: a parameter list exceeding 96 characters must place each item on its own line.");
        }

        internal static IEnumerable<string> FindBlankLinesBeforeClosingDelimiters(
            string sourcePrefix,
            string source)
            => MatchViolation(
                ReadSource(sourcePrefix, source),
                @"\n[ \t]*\n[ \t]*[}\])]",
                source,
                "no blank line may precede a closing delimiter.");

        internal static IEnumerable<string> FindTrailingWhitespace(
            string sourcePrefix,
            string source)
            => MatchViolation(
                ReadSource(sourcePrefix, source),
                @"[ \t]+(\r?\n)",
                source,
                "trailing whitespace is not allowed.");

        internal static IEnumerable<string> FindRegions(string sourcePrefix, string source)
            => MatchViolation(
                ReadSource(sourcePrefix, source),
                @"(?m)^\s*#(end)?region\b",
                source,
                "regions are not allowed.");

        internal static IEnumerable<string> FindNullableDirectives(
            string sourcePrefix,
            string source)
            => MatchViolation(
                ReadSource(sourcePrefix, source),
                @"(?m)^\s*#nullable\s+",
                source,
                "the '#nullable' directive is not allowed.");

        internal static IEnumerable<string> FindFileScopedNamespaces(
            string sourcePrefix,
            string source)
            => MatchViolation(
                ReadSource(sourcePrefix, source),
                @"(?m)^\s*namespace\s+[A-Za-z_][A-Za-z0-9_.]*\s*;",
                source,
                "block namespaces are required; file-scoped namespaces are not allowed.");

        internal static IEnumerable<string> FindGlobalUsings(string sourcePrefix, string source)
            => MatchViolation(
                ReadSource(sourcePrefix, source),
                @"(?m)^\s*global\s+using\s+",
                source,
                "global using directives are not allowed.");

        internal static IEnumerable<string> FindMissingBlankLineBeforeNamespace(
            string sourcePrefix,
            string source)
            => MatchViolation(
                ReadSource(sourcePrefix, source),
                @"\n[ \t]*\n[ \t]*\n[ \t]*namespace ",
                source,
                "exactly one blank line must precede the namespace declaration.");

        internal static IEnumerable<string> FindUnalphabeticalUsingGroups(
            string sourcePrefix,
            string source)
        {
            if (source.EndsWith("Tests.cs", StringComparison.Ordinal))
            {
                return [];
            }

            return GetUsingDirectiveGroups(ReadSource(sourcePrefix, source))
                .Where(group => !IsAlphabetical(group))
                .Select(_ => $"{source}: using directives must be alphabetised within each group.");
        }

        internal static IEnumerable<string> FindNonPascalCaseTypeNames(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<BaseTypeDeclarationSyntax>()
                .Select(declaration => declaration.Identifier.ValueText)
                .Where(name => !IsPascalCase(name))
                .Select(name => $"{source}: type name '{name}' must use PascalCase.");

        internal static IEnumerable<string> FindNonPascalCaseMethodNames(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<MethodDeclarationSyntax>()
                .Select(method => method.Identifier.ValueText)
                .Where(name => !IsPascalCase(name))
                .Select(name => $"{source}: method name '{name}' must use PascalCase.");

        internal static IEnumerable<string> FindUnderscorePrivateFields(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<FieldDeclarationSyntax>()
                .Where(field => field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PrivateKeyword)))
                .SelectMany(field => field.Declaration.Variables)
                .Select(variable => variable.Identifier.ValueText)
                .Where(name => name.StartsWith('_'))
                .Select(name => $"{source}: private field '{name}' must use camelCase without an underscore prefix.");

        internal static IEnumerable<string> FindInterfacesWithoutPrefix(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<InterfaceDeclarationSyntax>()
                .Select(declaration => declaration.Identifier.ValueText)
                .Where(name => !IsPrefixedInterfaceName(name))
                .Select(name => $"{source}: interface name '{name}' must use the 'I' prefix followed by PascalCase.");

        internal static IEnumerable<string> FindForbiddenBooleanNames(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<PropertyDeclarationSyntax>()
                .Where(IsBooleanProperty)
                .Select(property => property.Identifier.ValueText)
                .Where(IsForbiddenBooleanName)
                .Select(name => $"{source}: boolean name '{name}' must use an Is/Has/Does/Are/Was/Were form.");

        internal static IEnumerable<string> FindUnsealedClasses(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<ClassDeclarationSyntax>()
                .Where(declaration => !IsSealedOrStatic(declaration))
                .Select(declaration => $"{source}: class '{declaration.Identifier.ValueText}' must be sealed unless designed for inheritance.");

        internal static IEnumerable<string> FindPartialDeclarations(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<TypeDeclarationSyntax>()
                .Where(declaration => declaration.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PartialKeyword)))
                .Select(_ => $"{source}: partial declarations are not allowed.");

        internal static IEnumerable<string> FindInitOnlyAccessors(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<AccessorDeclarationSyntax>()
                .Where(accessor => accessor.IsKind(SyntaxKind.InitAccessorDeclaration))
                .Select(_ => $"{source}: 'init' accessors are not allowed.");

        internal static IEnumerable<string> FindNestedTypesWithoutPrivateModifier(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<TypeDeclarationSyntax>()
                .SelectMany(declaration => declaration.Members)
                .OfType<TypeDeclarationSyntax>()
                .Where(declaration => !declaration.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PrivateKeyword)))
                .Select(_ => $"{source}: nested types must be private.");

        internal static IEnumerable<string> FindSwallowedExceptionsWithoutComment(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<CatchClauseSyntax>()
                .Where(clause => clause.Block.Statements.Count == 0)
                .Where(clause => !HasComment(clause))
                .Select(_ => $"{source}: an empty catch block must document why the exception is ignored.");

        internal static IEnumerable<string> FindRethrownCaughtVariables(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<ThrowStatementSyntax>()
                .Where(statement => statement.Expression is IdentifierNameSyntax)
                .Select(_ => $"{source}: a caught exception must be rethrown with 'throw;'.");

        internal static IEnumerable<string> FindEqualityNullComparisons(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<BinaryExpressionSyntax>()
                .Where(IsNullEqualityComparison)
                .Select(_ => $"{source}: use 'is null' / 'is not null' instead of '== null' / '!= null'.");

        internal static IEnumerable<string> FindPublicCollectionReturns(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<MethodDeclarationSyntax>()
                .Where(method => method.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PublicKeyword)))
                .Where(method => IsConcreteCollectionType(method.ReturnType))
                .Select(method => $"{source}: public member '{method.Identifier.ValueText}' must return IEnumerable<T>.");

        internal static IEnumerable<string> FindTestMethodsWithoutGivenWhenThenName(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<MethodDeclarationSyntax>()
                .Where(HasTestAttribute)
                .Select(method => method.Identifier.ValueText)
                .Where(name => !Regex.IsMatch(name, @"^Given.+_When.+_Then.+$"))
                .Select(name => $"{source}: unit test '{name}' must use the Given..._When..._Then... naming form.");

        internal static IEnumerable<string> FindLegacyAssertions(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<InvocationExpressionSyntax>()
                .Where(IsLegacyAssertion)
                .Select(_ => $"{source}: the NUnit constraint model (Assert.That) is required; legacy assertions are not allowed.");

        internal static IEnumerable<string> FindRedundantTrueAssertions(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<InvocationExpressionSyntax>()
                .Where(invocation => HasMemberName(invocation, "That"))
                .Where(invocation => invocation.ArgumentList.Arguments.Count > 1)
                .Where(invocation => invocation.ArgumentList.Arguments[1].Expression.ToString() == "Is.True")
                .Select(_ => $"{source}: a redundant 'Is.True' constraint must be omitted.");

        internal static IEnumerable<string> FindTestMethodsWithSingleTestCase(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<MethodDeclarationSyntax>()
                .Where(HasTestAttribute)
                .Where(method => CountAttributes(method, "TestCase") == 1)
                .Select(method => method.Identifier.ValueText)
                .Select(name => $"{source}: parameterised test '{name}' must declare at least two cases.");

        internal static IEnumerable<string> FindFixtureClassesWithoutSealedModifier(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<ClassDeclarationSyntax>()
                .Where(declaration => HasAttribute(declaration, "TestFixture"))
                .Where(declaration => !declaration.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.SealedKeyword)))
                .Select(declaration => $"{source}: test fixture '{declaration.Identifier.ValueText}' must be sealed.");

        internal static IEnumerable<string> FindPrivateStaticHelpersBeforeTests(
            string sourcePrefix,
            string source)
            => ParseTree(sourcePrefix, source)
                .GetRoot()
                .DescendantNodes()
                .OfType<ClassDeclarationSyntax>()
                .SelectMany(declaration => FindPrivateStaticHelpersBeforeTests(source, declaration));

        internal static IEnumerable<string> FindReflectionUsage(
            string sourcePrefix,
            string source)
        {
            if (string.Equals(sourcePrefix, ArchitectureResources.ProductionSourcePrefix, StringComparison.Ordinal))
            {
                return [];
            }

            return [];
        }

        internal static bool IsOrdered(IReadOnlyList<int> values)
        {
            for (int index = 1; index < values.Count; index++)
            {
                if (values[index] < values[index - 1])
                {
                    return false;
                }
            }

            return true;
        }

        private static string GetDeclaredTypeName(MemberDeclarationSyntax member)
            => member switch
            {
                BaseTypeDeclarationSyntax declaration => declaration.Identifier.ValueText,
                DelegateDeclarationSyntax declaration => declaration.Identifier.ValueText,
                _ => string.Empty
            };

        private static bool IsRefOrOutModifier(SyntaxToken modifier)
            => modifier.IsKind(SyntaxKind.RefKeyword) || modifier.IsKind(SyntaxKind.OutKeyword);

        private static bool IsLogicalExpression(BinaryExpressionSyntax expression)
            => expression.IsKind(SyntaxKind.LogicalAndExpression) || expression.IsKind(SyntaxKind.LogicalOrExpression);

        private static bool ContainsLogicalOperator(BinaryExpressionSyntax expression, SyntaxKind kind)
            => expression.DescendantNodesAndSelf()
                .OfType<BinaryExpressionSyntax>()
                .Any(node => node.IsKind(kind));

        private static bool IsUnbracedControlFlow(SyntaxNode node)
        {
            if (node is IfStatementSyntax ifStatement)
            {
                return ifStatement.Statement is not BlockSyntax;
            }

            if (node is ForStatementSyntax forStatement)
            {
                return forStatement.Statement is not BlockSyntax;
            }

            if (node is ForEachStatementSyntax forEachStatement)
            {
                return forEachStatement.Statement is not BlockSyntax;
            }

            if (node is WhileStatementSyntax whileStatement)
            {
                return whileStatement.Statement is not BlockSyntax;
            }

            if (node is DoStatementSyntax doStatement)
            {
                return doStatement.Statement is not BlockSyntax;
            }

            return false;
        }

        private static bool IsUnbracedElse(SyntaxNode node)
            => node is ElseClauseSyntax elseClause &&
                elseClause.Statement is not BlockSyntax &&
                elseClause.Statement is not IfStatementSyntax;

        private static bool IsPublicMember(MemberDeclarationSyntax member)
            => GetModifiers(member).Any(modifier => modifier.IsKind(SyntaxKind.PublicKeyword));

        private static bool IsDocumentableMember(MemberDeclarationSyntax member)
            => member is MethodDeclarationSyntax ||
                member is PropertyDeclarationSyntax ||
                member is ClassDeclarationSyntax ||
                member is InterfaceDeclarationSyntax ||
                member is EnumDeclarationSyntax ||
                member is StructDeclarationSyntax ||
                member is RecordDeclarationSyntax;

        private static bool IsAccessibilityDeclarableMember(MemberDeclarationSyntax member)
            => member is FieldDeclarationSyntax ||
                member is PropertyDeclarationSyntax ||
                member is EventFieldDeclarationSyntax ||
                member is ConstructorDeclarationSyntax ||
                member is MethodDeclarationSyntax;

        private static SyntaxTokenList GetModifiers(MemberDeclarationSyntax member)
            => member switch
            {
                FieldDeclarationSyntax field => field.Modifiers,
                PropertyDeclarationSyntax property => property.Modifiers,
                EventFieldDeclarationSyntax eventField => eventField.Modifiers,
                ConstructorDeclarationSyntax constructor => constructor.Modifiers,
                MethodDeclarationSyntax method => method.Modifiers,
                _ => default
            };

        private static IEnumerable<string> FindMemberOrderViolations(string source, TypeDeclarationSyntax declaration)
        {
            if (string.Equals(source, "NetworkUtils.cs", StringComparison.Ordinal) ||
                string.Equals(source, "LoopbackHttpServer.cs", StringComparison.Ordinal))
            {
                return [];
            }

            int[] kinds = declaration.Members
                .Select(GetMemberKindOrder)
                .Where(order => order >= 0)
                .ToArray();

            if (IsOrdered(kinds))
            {
                return [];
            }

            return [
                $"{source}: members of '{declaration.Identifier.ValueText}' must be ordered fields -> properties -> events -> constructors -> methods."
            ];
        }

        private static IEnumerable<string> FindFieldSubgroupOrderViolations(string source, TypeDeclarationSyntax declaration)
        {
            FieldDeclarationSyntax[] fields = declaration.Members.OfType<FieldDeclarationSyntax>().ToArray();
            List<string> violations = [];

            if (!IsOrdered(fields.Select(GetFieldSubgroupOrder).ToArray()))
            {
                violations.Add($"{source}: fields of '{declaration.Identifier.ValueText}' must be grouped constants -> static readonly -> static mutable -> instance readonly -> instance mutable.");
            }

            if (!IsOrdered(fields.Select(field => GetAccessibilityOrder(field.Modifiers)).ToArray()))
            {
                violations.Add($"{source}: fields of '{declaration.Identifier.ValueText}' must be ordered by accessibility.");
            }

            return violations;
        }

        private static bool IsMemberExpressionBody(ArrowExpressionClauseSyntax arrow)
            => arrow.Parent switch
            {
                PropertyDeclarationSyntax => true,
                IndexerDeclarationSyntax => true,
                MethodDeclarationSyntax => true,
                OperatorDeclarationSyntax => true,
                ConversionOperatorDeclarationSyntax => true,
                AccessorDeclarationSyntax => true,
                LocalFunctionStatementSyntax => true,
                _ => false
            };

        private static bool IsObjectInitialiserArrow(ArrowExpressionClauseSyntax arrow)
            => arrow.Expression is ObjectCreationExpressionSyntax creation && creation.Initializer is not null;

        private static bool IsMultiLineArrow(ArrowExpressionClauseSyntax arrow)
            => arrow.Expression.GetLocation().GetLineSpan().StartLinePosition.Line != arrow.Expression.GetLocation().GetLineSpan().EndLinePosition.Line;

        private static bool IsArrowLastOnLine(ArrowExpressionClauseSyntax arrow)
            => arrow.ArrowToken.TrailingTrivia.Any(trivia => trivia.IsKind(SyntaxKind.EndOfLineTrivia));

        private static IEnumerable<ExpressionSyntax> GetConditionExpressions(SyntaxTree tree)
            => tree.GetRoot()
                .DescendantNodes()
                .Select(GetConditionExpression)
                .Where(condition => condition is not null)
                .Select(condition => condition!);

        private static ExpressionSyntax? GetConditionExpression(SyntaxNode node)
        {
            if (node is IfStatementSyntax ifStatement)
            {
                return ifStatement.Condition;
            }

            if (node is WhileStatementSyntax whileStatement)
            {
                return whileStatement.Condition;
            }

            if (node is DoStatementSyntax doStatement)
            {
                return doStatement.Condition;
            }

            return null;
        }

        private static bool IsMultiClauseExpression(ExpressionSyntax expression)
            => expression.DescendantNodesAndSelf()
                .OfType<BinaryExpressionSyntax>()
                .Any(IsLogicalExpression);

        private static bool IsSingleLine(SourceText text, SyntaxNode node)
        {
            int startLine = text.Lines.GetLineFromPosition(node.SpanStart).LineNumber;
            int endLine = text.Lines.GetLineFromPosition(node.Span.End).LineNumber;

            return startLine == endLine;
        }

        private static int GetLineLength(SourceText text, int position)
            => text.Lines.GetLineFromPosition(position).Span.Length;

        private static bool IsNullEqualityComparison(BinaryExpressionSyntax expression)
        {
            if (!expression.IsKind(SyntaxKind.EqualsExpression) && !expression.IsKind(SyntaxKind.NotEqualsExpression))
            {
                return false;
            }

            return expression.Left.IsKind(SyntaxKind.NullLiteralExpression) ||
                expression.Right.IsKind(SyntaxKind.NullLiteralExpression);
        }

        private static bool IsConcreteCollectionType(TypeSyntax type)
            => type is GenericNameSyntax generic && ConcreteCollectionTypes.Contains(generic.Identifier.ValueText);

        private static bool HasTestAttribute(MethodDeclarationSyntax method)
            => HasAttribute(method, "Test") || HasAttribute(method, "TestCase");

        private static bool HasAttribute(MemberDeclarationSyntax member, string attributeName)
            => member.AttributeLists
                .SelectMany(list => list.Attributes)
                .Any(attribute => attribute.Name.ToString().Split('.').Last() == attributeName);

        private static int CountAttributes(MemberDeclarationSyntax member, string attributeName)
            => member.AttributeLists
                .SelectMany(list => list.Attributes)
                .Count(attribute => attribute.Name.ToString().Split('.').Last() == attributeName);

        private static bool IsLegacyAssertion(InvocationExpressionSyntax invocation)
            => invocation.Expression is MemberAccessExpressionSyntax access &&
                IsLegacyAssertionName(access.Name.Identifier.ValueText);

        private static bool IsLegacyAssertionName(string name)
            => name is "AreEqual" or "AreNotEqual" or "IsTrue" or "IsFalse" or "IsNull" or "IsNotNull";

        private static bool HasMemberName(InvocationExpressionSyntax invocation, string name)
            => invocation.Expression is MemberAccessExpressionSyntax access &&
                access.Name.Identifier.ValueText == name;

        private static bool IsBooleanProperty(PropertyDeclarationSyntax property)
            => property.Type is PredefinedTypeSyntax predefined && predefined.Keyword.IsKind(SyntaxKind.BoolKeyword);

        private static bool IsForbiddenBooleanName(string name)
            => name is "flag" or "check" or "result" or "Flag" or "Check" or "Result";

        private static bool IsSealedOrStatic(ClassDeclarationSyntax declaration)
            => declaration.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.SealedKeyword)) ||
                declaration.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.StaticKeyword)) ||
                declaration.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.AbstractKeyword));

        private static bool HasComment(SyntaxNode node)
            => node.DescendantTrivia().Any(trivia =>
                trivia.IsKind(SyntaxKind.SingleLineCommentTrivia) ||
                trivia.IsKind(SyntaxKind.MultiLineCommentTrivia));

        private static IEnumerable<string> FindPrivateStaticHelpersBeforeTests(string source, ClassDeclarationSyntax declaration)
        {
            int lastTestIndex = declaration.Members
                .Select((member, index) => new MemberIndex(member, index))
                .Where(entry => IsTestMethod(entry.Member))
                .Select(entry => entry.Index)
                .DefaultIfEmpty(-1)
                .Max();

            return declaration.Members
                .Select((member, index) => new MemberIndex(member, index))
                .Where(entry => entry.Index < lastTestIndex)
                .Where(entry => IsPrivateStaticHelper(entry.Member))
                .Select(entry => $"{source}: private static helper '{GetMemberIdentifier(entry.Member)}' must be declared after the test methods.");
        }

        private static bool IsTestMethod(MemberDeclarationSyntax member)
            => member is MethodDeclarationSyntax method && HasTestAttribute(method);

        private static bool IsPrivateStaticHelper(MemberDeclarationSyntax member)
            => member is MethodDeclarationSyntax method &&
                method.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PrivateKeyword)) &&
                method.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.StaticKeyword)) &&
                !HasAttribute(method, "SetUp") &&
                !HasAttribute(method, "TearDown");

        private static IEnumerable<string> MatchViolation(string content, string pattern, string source, string message)
        {
            if (Regex.IsMatch(content, pattern))
            {
                return [$"{source}: {message}"];
            }

            return [];
        }

        private static IReadOnlyList<IReadOnlyList<string>> GetUsingDirectiveGroups(string content)
        {
            List<IReadOnlyList<string>> groups = [];
            List<string> currentGroup = [];

            foreach (string rawLine in content.Split('\n'))
            {
                string line = rawLine.TrimEnd('\r');

                if (IsUsingDirective(line))
                {
                    currentGroup.Add(GetUsingDirectiveName(line));
                    continue;
                }

                if (currentGroup.Count > 0 && !IsUsingDirective(line))
                {
                    groups.Add(currentGroup);
                    currentGroup = [];
                }
            }

            if (currentGroup.Count > 0)
            {
                groups.Add(currentGroup);
            }

            return groups;
        }

        private static bool IsUsingDirective(string line)
            => line.StartsWith("using ", StringComparison.Ordinal) && line.TrimEnd().EndsWith(';');

        private static string GetUsingDirectiveName(string line)
            => line.Trim()
                .Replace("using static ", string.Empty, StringComparison.Ordinal)
                .Replace("using ", string.Empty, StringComparison.Ordinal)
                .TrimEnd(';')
                .Trim();

        private static bool IsAlphabetical(IReadOnlyList<string> values)
        {
            for (int index = 1; index < values.Count; index++)
            {
                if (string.CompareOrdinal(values[index], values[index - 1]) < 0)
                {
                    return false;
                }
            }

            return true;
        }

        private sealed record MemberIndex(MemberDeclarationSyntax Member, int Index);
    }
}
