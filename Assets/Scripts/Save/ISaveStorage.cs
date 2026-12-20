namespace SurfTour.Save
{
    /// <summary>File access seam. Names are relative to Application.persistentDataPath.</summary>
    public interface ISaveStorage
    {
        bool Exists(string name);
        string ReadAllText(string name);
        void WriteAllText(string name, string contents);
        void Copy(string src, string dst, bool overwrite);
        void Delete(string name);
        void Move(string src, string dst);
    }
}
