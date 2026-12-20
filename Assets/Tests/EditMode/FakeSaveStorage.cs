using System;
using System.Collections.Generic;
using System.IO;
using SurfTour.Save;

namespace SurfTour.Tests
{
    /// <summary>In-memory ISaveStorage that can throw on a chosen call.</summary>
    public sealed class FakeSaveStorage : ISaveStorage
    {
        public readonly Dictionary<string, string> Files = new Dictionary<string, string>();
        public string ThrowOn;

        void Check(string op) { if (ThrowOn == op) throw new IOException("fake " + op + " failure"); }

        public bool Exists(string name) { Check("Exists"); return Files.ContainsKey(name); }
        public string ReadAllText(string name)
        {
            Check("ReadAllText");
            if (!Files.TryGetValue(name, out var s)) throw new FileNotFoundException(name);
            return s;
        }
        public void WriteAllText(string name, string contents) { Check("WriteAllText"); Files[name] = contents; }
        public void Copy(string src, string dst, bool overwrite)
        {
            Check("Copy");
            if (!overwrite && Files.ContainsKey(dst)) throw new IOException("exists");
            Files[dst] = Files[src];
        }
        public void Delete(string name) { Check("Delete"); Files.Remove(name); }
        public void Move(string src, string dst)
        {
            Check("Move");
            if (Files.ContainsKey(dst)) throw new IOException("exists");
            Files[dst] = Files[src]; Files.Remove(src);
        }
    }
}
