using System.IO;
using UnityEngine;

namespace SurfTour.Save
{
    public sealed class FileSaveStorage : ISaveStorage
    {
        readonly string root;

        public FileSaveStorage() : this(Application.persistentDataPath) { }
        public FileSaveStorage(string root) { this.root = root; }

        string P(string name) => Path.Combine(root, name);

        public bool Exists(string name) => File.Exists(P(name));
        public string ReadAllText(string name) => File.ReadAllText(P(name));
        public void WriteAllText(string name, string contents) => File.WriteAllText(P(name), contents);
        public void Copy(string src, string dst, bool overwrite) => File.Copy(P(src), P(dst), overwrite);
        public void Delete(string name) => File.Delete(P(name));
        public void Move(string src, string dst) => File.Move(P(src), P(dst));
    }
}
