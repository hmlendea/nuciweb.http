using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

using NUnit.Framework;

namespace NuciWeb.HTTP.ArchitectureTests
{
    [TestFixture]
    public sealed class ProjectConventionTests
    {
        private static readonly string[] ProjectPaths =
        [
            "NuciWeb.HTTP/NuciWeb.HTTP.csproj",
            "NuciWeb.HTTP.UnitTests/NuciWeb.HTTP.UnitTests.csproj",
            "NuciWeb.HTTP.ArchitectureTests/NuciWeb.HTTP.ArchitectureTests.csproj",
            "NuciWeb.HTTP.IntegrationTests/NuciWeb.HTTP.IntegrationTests.csproj",
        ];

        [TestCase("NuciWeb.HTTP/NuciWeb.HTTP.csproj")]
        [TestCase("NuciWeb.HTTP.UnitTests/NuciWeb.HTTP.UnitTests.csproj")]
        [TestCase("NuciWeb.HTTP.ArchitectureTests/NuciWeb.HTTP.ArchitectureTests.csproj")]
        [TestCase("NuciWeb.HTTP.IntegrationTests/NuciWeb.HTTP.IntegrationTests.csproj")]
        public void GivenProjects_WhenLoaded_ThenTheTargetFrameworkIsNet10(string projectPath)
        {
            XDocument project = LoadProject(projectPath);

            Assert.That(GetProperty(project, "TargetFramework"), Is.EqualTo("net10.0"), $"{projectPath}: the target framework must be net10.0.");
        }

        [TestCase("NuciWeb.HTTP/NuciWeb.HTTP.csproj")]
        [TestCase("NuciWeb.HTTP.UnitTests/NuciWeb.HTTP.UnitTests.csproj")]
        [TestCase("NuciWeb.HTTP.ArchitectureTests/NuciWeb.HTTP.ArchitectureTests.csproj")]
        [TestCase("NuciWeb.HTTP.IntegrationTests/NuciWeb.HTTP.IntegrationTests.csproj")]
        public void GivenProjects_WhenLoaded_ThenImplicitUsingsAreDisabled(string projectPath)
        {
            XDocument project = LoadProject(projectPath);

            Assert.That(GetProperty(project, "ImplicitUsings"), Is.EqualTo("disable"), $"{projectPath}: implicit usings must be disabled.");
        }

        [TestCase("NuciWeb.HTTP/NuciWeb.HTTP.csproj")]
        [TestCase("NuciWeb.HTTP.UnitTests/NuciWeb.HTTP.UnitTests.csproj")]
        [TestCase("NuciWeb.HTTP.ArchitectureTests/NuciWeb.HTTP.ArchitectureTests.csproj")]
        [TestCase("NuciWeb.HTTP.IntegrationTests/NuciWeb.HTTP.IntegrationTests.csproj")]
        public void GivenProjects_WhenLoaded_ThenTheLatestLanguageVersionIsUsed(string projectPath)
        {
            XDocument project = LoadProject(projectPath);

            Assert.That(GetProperty(project, "LangVersion"), Is.EqualTo("latest"), $"{projectPath}: the latest language version must be used.");
        }

        [TestCase("NuciWeb.HTTP/NuciWeb.HTTP.csproj")]
        [TestCase("NuciWeb.HTTP.UnitTests/NuciWeb.HTTP.UnitTests.csproj")]
        [TestCase("NuciWeb.HTTP.ArchitectureTests/NuciWeb.HTTP.ArchitectureTests.csproj")]
        [TestCase("NuciWeb.HTTP.IntegrationTests/NuciWeb.HTTP.IntegrationTests.csproj")]
        public void GivenProjects_WhenLoaded_ThenNullableReferencesAreEnabled(string projectPath)
        {
            XDocument project = LoadProject(projectPath);

            Assert.That(GetProperty(project, "Nullable"), Is.EqualTo("enable"), $"{projectPath}: nullable references must be enabled.");
        }

        [TestCase("NuciWeb.HTTP.UnitTests/NuciWeb.HTTP.UnitTests.csproj")]
        [TestCase("NuciWeb.HTTP.ArchitectureTests/NuciWeb.HTTP.ArchitectureTests.csproj")]
        [TestCase("NuciWeb.HTTP.IntegrationTests/NuciWeb.HTTP.IntegrationTests.csproj")]
        public void GivenTestProjects_WhenLoaded_ThenTheTestFlagsAreDeclared(string projectPath)
        {
            XDocument project = LoadProject(projectPath);

            Assert.Multiple(() =>
            {
                Assert.That(GetProperty(project, "IsTestProject"), Is.EqualTo("true"), $"{projectPath}: the test project flag must be declared.");
                Assert.That(GetProperty(project, "ExcludeFromCodeCoverage"), Is.EqualTo("true"), $"{projectPath}: the coverage exclusion flag must be declared.");
                Assert.That(GetProperty(project, "IsPackable"), Is.EqualTo("false"), $"{projectPath}: test projects must not be packable.");
            });
        }

        [TestCase("NuciWeb.HTTP/NuciWeb.HTTP.csproj")]
        [TestCase("NuciWeb.HTTP.UnitTests/NuciWeb.HTTP.UnitTests.csproj")]
        [TestCase("NuciWeb.HTTP.ArchitectureTests/NuciWeb.HTTP.ArchitectureTests.csproj")]
        [TestCase("NuciWeb.HTTP.IntegrationTests/NuciWeb.HTTP.IntegrationTests.csproj")]
        public void GivenProjects_WhenLoaded_ThenPackageReferencesAreAlphabetical(string projectPath)
        {
            XDocument project = LoadProject(projectPath);

            string[] packages = project.Descendants("PackageReference")
                .Select(reference => GetAttributeValue(reference, "Include"))
                .ToArray();

            Assert.That(packages, Is.Not.Empty, $"{projectPath}: no package references were found.");
            Assert.That(
                packages,
                Is.EqualTo(packages.OrderBy(package => package, System.StringComparer.Ordinal).ToArray()),
                $"{projectPath}: package references must be ordered alphabetically.");
        }

        [Test]
        public void GivenAllProjects_WhenLoaded_ThenEveryProjectDeclaresThePackableFlag()
        {
            Assert.Multiple(() =>
            {
                foreach (string projectPath in ProjectPaths)
                {
                    XDocument project = LoadProject(projectPath);
                    string isPackable = GetProperty(project, "IsPackable");

                    Assert.That(isPackable, Is.Not.Empty, $"{projectPath}: the packable flag must be declared explicitly.");
                }
            });
        }

        [Test]
        public void GivenProductionProject_WhenLoaded_ThenItIsPackable()
        {
            XDocument project = LoadProject("NuciWeb.HTTP/NuciWeb.HTTP.csproj");

            Assert.That(
                GetProperty(project, "IsPackable"),
                Is.EqualTo("true"),
                "The production project is published as a NuGet package and must be packable.");
        }

        [Test]
        public void GivenProductionProject_WhenLoaded_ThenItDoesNotReferenceTestProjects()
        {
            XDocument project = LoadProject("NuciWeb.HTTP/NuciWeb.HTTP.csproj");

            Assert.That(
                GetProjectReferences(project).Where(reference => reference.Contains("Tests", System.StringComparison.OrdinalIgnoreCase)),
                Is.Empty,
                "The production project must not reference test projects.");
        }

        [Test]
        public void GivenProductionProject_WhenLoaded_ThenItDoesNotDeclareFriendAssemblies()
        {
            XDocument project = LoadProject("NuciWeb.HTTP/NuciWeb.HTTP.csproj");

            Assert.That(
                project.Descendants().Where(element =>
                    element.Name.LocalName == "InternalsVisibleTo" ||
                    element.Attribute("Include")?.Value == "System.Runtime.CompilerServices.InternalsVisibleToAttribute"),
                Is.Empty,
                "The production project must not declare InternalsVisibleTo.");
        }

        [Test]
        public void GivenUnitTestProject_WhenLoaded_ThenItReferencesTheProductionProject()
        {
            XDocument project = LoadProject("NuciWeb.HTTP.UnitTests/NuciWeb.HTTP.UnitTests.csproj");

            Assert.That(
                GetProjectReferences(project),
                Has.Some.EqualTo("../NuciWeb.HTTP/NuciWeb.HTTP.csproj"),
                "The unit test project must reference the production project.");
        }

        [Test]
        public void GivenIntegrationTestProject_WhenLoaded_ThenItReferencesTheProductionProject()
        {
            XDocument project = LoadProject("NuciWeb.HTTP.IntegrationTests/NuciWeb.HTTP.IntegrationTests.csproj");

            Assert.That(
                GetProjectReferences(project),
                Has.Some.EqualTo("../NuciWeb.HTTP/NuciWeb.HTTP.csproj"),
                "The integration test project must reference the production project.");
        }

        [Test]
        public void GivenArchitectureTestProject_WhenLoaded_ThenItReferencesTheProductionProject()
        {
            XDocument project = LoadProject("NuciWeb.HTTP.ArchitectureTests/NuciWeb.HTTP.ArchitectureTests.csproj");

            Assert.That(
                GetProjectReferences(project),
                Has.Some.EqualTo("../NuciWeb.HTTP/NuciWeb.HTTP.csproj"),
                "The architecture test project must reference the production project.");
        }

        private static XDocument LoadProject(string relativePath)
            => XDocument.Parse(
                ArchitectureResources.ReadResource(
                    ArchitectureResources.ProjectFilePrefix,
                    relativePath));

        private static string[] GetProjectReferences(XDocument project)
            => project.Descendants("ProjectReference")
                .Select(reference => GetAttributeValue(reference, "Include").Replace('\\', '/'))
                .ToArray();

        private static string GetAttributeValue(XElement element, string attributeName)
        {
            XAttribute? attribute = element.Attribute(attributeName);

            if (attribute is null)
            {
                return string.Empty;
            }

            return attribute.Value;
        }

        private static string GetProperty(XDocument project, string name)
        {
            XElement? element = project.Descendants()
                .FirstOrDefault(candidate => candidate.Name.LocalName == name);

            if (element is null)
            {
                return string.Empty;
            }

            return element.Value;
        }
    }
}
