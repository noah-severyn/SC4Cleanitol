using csDBPF;
using SQLite;

namespace SC4CleanitolEngine {
    internal static class DatabaseBuilder {

        /// <summary>
        /// Create a SQLite database with a single table of file paths and their TGIs.
        /// </summary>
        /// <typeparam name="T">Object type to add.</typeparam>
        /// <param name="dbPath">Database file path to create</param>
        /// <param name="items">Items to add to the database</param>
        internal static void CreateDb(string dbPath, IEnumerable<KeyValuePair<string, string>> items) {
            File.CreateText(dbPath).Dispose();
            var db = new SQLiteConnection(dbPath);
            db.CreateTable<FileTgiPair>();
            db.RunInTransaction(() => {
                db.InsertAll(items);
            });
        }
    }


    /// <summary>
    /// A pair with a TGI and the file it was found in.
    /// </summary>
    [Table("TGIs")]
    internal class FileTgiPair(string filepath, TGI tgi) {
        public string FilePath { get; set; } = filepath;
        public string Tgi { get; set; } = tgi.ToString();

        public override string ToString() {
            return FilePath + " : " + Tgi;
        }
    }
}
