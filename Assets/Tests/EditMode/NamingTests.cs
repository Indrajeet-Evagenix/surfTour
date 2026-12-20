using System;
using System.IO;
using NUnit.Framework;

namespace SurfTour.Tests
{
    /// <summary>The three reference titles must not appear in the project. They are stored reversed here.</summary>
    public class NamingTests
    {
        static readonly string[] Reversed = { "srefruS delS", "srefruS yawbuS", "srefruS wonS" };
        static readonly string[] Extensions = { ".cs", ".shader", ".md", ".txt", ".json", ".asmdef" };

        static string Rev(string s) { var a = s.ToCharArray(); Array.Reverse(a); return new string(a); }

        static void Scan(string path, string[] titles)
        {
            string text = File.ReadAllText(path);
            foreach (var t in titles)
                Assert.IsFalse(text.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0, "forbidden title in " + path);
        }

        static void ScanDir(string dir, string[] titles)
        {
            if (!Directory.Exists(dir)) return;
            foreach (var f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
            {
                string ext = Path.GetExtension(f).ToLowerInvariant();
                if (Array.IndexOf(Extensions, ext) < 0) continue;
                Scan(f, titles);
            }
        }

        [Test]
        public void NoForbiddenTitles()
        {
            var titles = new string[Reversed.Length];
            for (int i = 0; i < titles.Length; i++) titles[i] = Rev(Reversed[i]);
            string root = Directory.GetParent(UnityEngine.Application.dataPath).FullName;
            ScanDir(Path.Combine(root, "Assets"), titles);
            ScanDir(Path.Combine(root, ".agents"), titles);
            string readme = Path.Combine(root, "README.md");
            if (File.Exists(readme)) Scan(readme, titles);
        }
    }
}
