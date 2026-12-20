namespace SurfTour.Save
{
    /// <summary>Single in-memory save with dirty tracking (design 13.3).</summary>
    public sealed class SaveManager
    {
        readonly SaveStore store;
        public SaveData Data { get; private set; }
        public bool Dirty { get; private set; }

        public SaveManager(SaveStore store) { this.store = store; Data = SaveData.CreateDefault(); }

        /// <summary>For tests and fallback: in-memory only.</summary>
        public SaveManager(SaveData data) { store = null; Data = data ?? SaveData.CreateDefault(); }

        public void Load()
        {
            if (store == null) return;
            Data = store.Load(out bool rewrite);
            if (rewrite) { Dirty = true; SaveNow(true); }
        }

        public void MarkDirty() { Dirty = true; }

        public bool SaveNow(bool force = false)
        {
            if (!Dirty && !force) return true;
            if (store == null) { Dirty = false; return true; }
            Data.version = SaveData.CurrentVersion;
            bool ok = store.Write(Data);
            if (ok) Dirty = false;
            return ok;
        }
    }
}
