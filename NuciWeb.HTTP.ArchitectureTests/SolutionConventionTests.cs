using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

using NUnit.Framework;

namespace NuciWeb.HTTP.ArchitectureTests
{
    [TestFixture]
    public sealed class SolutionConventionTests
    {
        private static string SolutionPath => "NuciWeb.HTTP.slnx";

        [Test]
        public void GivenSolution_WhenLoaded_ThenItUsesTheSdkStyleFormat()
        {
            XDocument solution = LoadSolution();

            Assert.That(solution.Root, Is.Not.Null, "The solution file must have a root element.");
            Assert.That(solution.Root!.Name.LocalName, Is.EqualTo("Solution"), "The solution must use the SDK-style <Solution> root element.");
            Assert.That(solution.Root.Attributes(), Is.Empty, "The <Solution> root element must not declare attributes.");
        }

        [Test]
        public void GivenSolution_WhenLoaded_ThenItDeclaresNoXmlDeclarationOrVersion()
        {
            string content = ArchitectureResources.ReadResource(ArchitectureResources.ProjectFilePrefix, SolutionPath);
            XDocument solution = LoadSolution();

            Assert.Multiple(() =>
            {
                Assert.That(content.TrimStart(), Does.Not.StartWith("<?xml"), "The solution must not declare an XML declaration.");
                Assert.That(
                    solution.Descendants().Where(element => element.Name.LocalName == "Version"),
                    Is.Empty,
                    "The solution must not contain a <Version> element.");
            });
        }

        [Test]
        public void GivenSolution_WhenLoaded_ThenEveryProjectDeclaresOnlyItsPath()
        {
            XDocument solution = LoadSolution();

            IEnumerable<XElement> projects = solution.Descendants()
                .Where(element => element.Name.LocalName == "Project")
                .ToArray();

            Assert.That(projects, Is.Not.Empty, "The solution must declare projects.");

            foreach (XElement project in projects)
            {
                Assert.That(
                    project.Attributes().Select(attribute => attribute.Name.LocalName),
                    Is.EqualTo(new[] { "Path" }),
                    "Each <Project> element must declare only the Path attribute.");
            }
        }

        [Test]
        public void GivenSolution_WhenLoaded_ThenTheProjectFoldersMirrorTheProjectNames()
        {
            XDocument solution = LoadSolution();

            foreach (string path in GetProjectPaths(solution))
            {
                string folder = path.Substring(0, path.IndexOf('/'));
                string projectFileName = path.Substring(path.LastIndexOf('/') + 1);
                string projectName = projectFileName.Substring(0, projectFileName.IndexOf(".csproj", System.StringComparison.Ordinal));

                Assert.That(folder, Is.EqualTo(projectName), $"The project folder for '{path}' must be named after the project.");
                Assert.That(folder, Does.Not.Contain("src"), "Projects must not be nested in a 'src' folder.");
            }
        }

        [Test]
        public void GivenSolution_WhenLoaded_ThenTheProjectsAreInTheDocumentedOrder()
        {
            XDocument solution = LoadSolution();

            Assert.That(GetProjectPaths(solution), Is.EqualTo(new[]
            {
                "NuciWeb.HTTP/NuciWeb.HTTP.csproj",
                "NuciWeb.HTTP.ArchitectureTests/NuciWeb.HTTP.ArchitectureTests.csproj",
                "NuciWeb.HTTP.IntegrationTests/NuciWeb.HTTP.IntegrationTests.csproj",
                "NuciWeb.HTTP.UnitTests/NuciWeb.HTTP.UnitTests.csproj",
            }));
        }

        private static XDocument LoadSolution()
            => XDocument.Parse(
                ArchitectureResources.ReadResource(
                    ArchitectureResources.ProjectFilePrefix,
                    SolutionPath));

        private static IReadOnlyList<string> GetProjectPaths(XDocument solution)
        {
            List<string> paths = [];

            foreach (XElement element in solution.Descendants().Where(element => element.Name.LocalName == "Project"))
            {
                XAttribute? path = element.Attribute("Path");

                if (path is not null)
                {
                    paths.Add(path.Value);
                }
            }

            return paths;
        }
    }
}
