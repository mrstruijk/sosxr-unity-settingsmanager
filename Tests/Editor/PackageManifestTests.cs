using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor.Compilation;
using UnityEngine;


namespace SOSXR.SettingsManager.Tests
{
    /// <summary>
    ///     Checks package.json for mistakes that break UPM installs. Works for any package made from this template:
    ///     the package root is found from this test assembly's asmdef.
    /// </summary>
    public class PackageManifestTests
    {
#pragma warning disable 0649 // Fields are filled by JsonUtility.
        [Serializable]
        private class Sample
        {
            public string displayName;
            public string path;
        }


        [Serializable]
        private class Manifest
        {
            public string name;
            public string version;
            public string unity;
            public Sample[] samples;
        }
#pragma warning restore 0649


        private string _root;
        private string _json;
        private Manifest _manifest;


        [OneTimeSetUp]
        public void LoadManifest()
        {
            var assemblyName = typeof(PackageManifestTests).Assembly.GetName().Name;
            var asmdefPath = CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(assemblyName);

            Assert.That(asmdefPath, Is.Not.Null.And.Not.Empty, $"No asmdef found for {assemblyName}.");

            // Installed through UPM, "Packages/..." is a virtual path; use the folder the package really lives in.
            var packageInfo = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(asmdefPath);

            // In Assets: <root>/Tests/Editor/<name>.asmdef
            _root = packageInfo != null
                ? packageInfo.resolvedPath
                : Path.GetFullPath(Path.Combine(Path.GetDirectoryName(asmdefPath)!, "..", ".."));
            var manifestPath = Path.Combine(_root, "package.json");

            Assert.That(File.Exists(manifestPath), Is.True, $"package.json not found at {manifestPath}.");

            _json = File.ReadAllText(manifestPath);
            _manifest = JsonUtility.FromJson<Manifest>(_json);
        }


        [Test]
        public void Name_IsValidUpmName()
        {
            // UPM: lower case, reverse-domain, only a-z 0-9 - _ .
            Assert.That(_manifest.name, Does.Match(@"^[a-z0-9][a-z0-9\-_]*(\.[a-z0-9\-_]+)+$"));
        }


        [Test]
        public void Name_MatchesPackageConstants()
        {
            Assert.That(_manifest.name, Is.EqualTo(PackageConstants.PackageName));
        }


        [Test]
        public void Version_IsSemVer()
        {
            Assert.That(_manifest.version, Does.Match(@"^\d+\.\d+\.\d+(-[0-9A-Za-z\.\-]+)?$"));
        }


        [Test]
        public void Unity_IsSet()
        {
            Assert.That(_manifest.unity, Does.Match(@"^\d{4}\.\d+$"));
        }


        [Test]
        public void DoesNotDependOnDeprecatedTextMeshPro()
        {
            // TextMeshPro is part of com.unity.ugui since Unity 6.
            Assert.That(_json, Does.Not.Contain("com.unity.textmeshpro"));
        }


        [Test]
        public void SamplePaths_Exist()
        {
            if (_manifest.samples == null || _manifest.samples.Length == 0)
            {
                Assert.Pass("No samples declared.");
            }

            var missing = _manifest.samples.Where(s => !Directory.Exists(Path.Combine(_root, s.path ?? string.Empty)))
                                   .Select(s => s.path)
                                   .ToArray();

            Assert.That(missing, Is.Empty, "Sample folders declared in package.json but not found.");
        }


        [Test]
        public void ChangelogUrl_PointsToThisPackage()
        {
            var match = Regex.Match(_json, "\"changelogUrl\"\\s*:\\s*\"([^\"]*)\"");

            if (!match.Success)
            {
                Assert.Pass("No changelogUrl.");
            }

            var repoName = _manifest.name.Split('.').Last();

            Assert.That(match.Groups[1].Value.ToLowerInvariant(), Does.Contain(repoName.ToLowerInvariant()));
        }
    }
}
