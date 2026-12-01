using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SQLite;

namespace SC4CleanitolAvalonia.Services {
    internal class CatalogService : ICatalogService {
        private static readonly HttpClient Client = new HttpClient();
        public static readonly string DatabasePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SC4Cleanitol", "Catalog.db");

        /// <summary>
        /// Gets last updated timestamp of the Catalog database.
        /// </summary>
        /// <remarks>The Catalog API sleeps after periods of inactivity, so try again until a successful response is received..</remarks>
        /// <returns>A <see cref="DateTime"/> indicating the last time the Catalog database was updated.</returns>
        public async Task<DateTime> GetLastUpdateAsync() {
            int maxAttempts = 5;
            int attemptTimeoutMs = 5000;
            int retryDelayMs = 2000;
            string dbstatsEndpoint = "https://sc4proptexturecatalog-production.up.railway.app/api/dbstats";

            for (int attempt = 1; ; attempt++) {
                try {
                    using CancellationTokenSource cts = new CancellationTokenSource(attemptTimeoutMs);
                    using Stream stream = await Client.GetStreamAsync(dbstatsEndpoint, cts.Token);
                    using JsonDocument doc = await JsonDocument.ParseAsync(stream, cancellationToken: cts.Token);
                    JsonElement root = doc.RootElement;
                    JsonElement entry = root.ValueKind == JsonValueKind.Array ? root[0] : root;
                    return entry.GetProperty("UpdatedOn").GetDateTime().ToLocalTime(); //API time is UTC
                } catch (Exception ex) when (attempt < maxAttempts && (ex is HttpRequestException || ex is OperationCanceledException || ex is JsonException)) {
                    await Task.Delay(retryDelayMs);
                }
            }
        }

        /// <summary>
        /// Downloads the Catalog database from Github to <c>%APPDATA%\SC4Cleanitol\Catalog.db</c>.
        /// </summary>
        /// <returns>The file path of the downloaded Catalog database.</returns>
        public async Task<string> DownloadAsync() {
            string dbUrl = "https://raw.githubusercontent.com/noah-severyn/SC4PropTextureCatalog/main/SC4PropTextureCatalogAPI/data/Catalog.db";
            

            Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath)!);
            string tempPath = DatabasePath + ".tmp";
            using (HttpResponseMessage response = await Client.GetAsync(dbUrl, HttpCompletionOption.ResponseHeadersRead)) {
                response.EnsureSuccessStatusCode();
                await using Stream source = await response.Content.ReadAsStreamAsync();

                // Download to a temp file first so a failed download doesn't corrupt an existing database.
                await using FileStream target = File.Create(tempPath);
                await source.CopyToAsync(target);
            }

            File.Move(tempPath, DatabasePath, overwrite: true);
            return DatabasePath;
        }


        /// <summary>
        /// Returns sc4pac packages from a set of scanned files.
        /// </summary>
        /// <param name="files">Dictionary of full file path (key) to file name (value). File names are matched case-insensitively.</param>
        /// <returns>One row per file path/package match; <see cref="QueryResult.PackageName"/> is null if the file is not in any package or not in the catalog.</returns>
        public static Task<List<QueryResult>> QueryAsync(IReadOnlyDictionary<string, string> files) {
            if (!File.Exists(DatabasePath)) {
                throw new FileNotFoundException("Catalog database not found. Please download the database first.");
            }

            const string sql =
                "SELECT f.Name AS FileName, p.Name AS PackageName " +
                "FROM Files f " +
                "LEFT JOIN PackageFiles pf ON pf.FileId = f.Id " +
                "LEFT JOIN Packages p ON p.Id = pf.PackageId " +
                "WHERE f.Name COLLATE NOCASE IN (SELECT value FROM json_each(?))";
            string filesJson = JsonSerializer.Serialize(files.Values.Distinct(StringComparer.OrdinalIgnoreCase));

            // File names are not unique across folders, so one name can map to several paths.
            ILookup<string, string> pathsByName = files.ToLookup(kv => kv.Value, kv => kv.Key, StringComparer.OrdinalIgnoreCase);

            //sqlite-net is synchronous running off the UI thread. A short-lived read-only connection created at the time of each query avoids locking the file, so DownloadAsync can replace it.
            //Also for this reason the connection is not declared as a static const in this class.
            return Task.Run(() => {
                using var connection = new SQLiteConnection(DatabasePath, SQLiteOpenFlags.ReadOnly);
                List<QueryResult> rows = connection.Query<QueryResult>(sql, filesJson);

                List<QueryResult> results = rows
                    .SelectMany(r => pathsByName[r.FileName], (r, path) => new QueryResult { FilePath = path, FileName = r.FileName, PackageName = r.PackageName })
                    .ToList();

                // Files not in the catalog produce no row, so add them back with no package.
                HashSet<string> matchedPaths = new HashSet<string>(results.Select(r => r.FilePath), StringComparer.OrdinalIgnoreCase);
                results.AddRange(files
                    .Where(kv => !matchedPaths.Contains(kv.Key))
                    .Select(kv => new QueryResult { FilePath = kv.Key, FileName = kv.Value }));
                return results;
            });
        }

        public class QueryResult {
            /// <summary>
            /// Full path of the scanned file. Populated by <see cref="QueryAsync"/>.
            /// </summary>
            public string FilePath { get; set; } = string.Empty;
            public string FileName { get; set; } = string.Empty;
            /// <summary>
            /// sc4pac package name, as returned from the database query, or <see langword="null"/> if the package is unknown.
            /// </summary>
            public string? PackageName { get; set; }

            public QueryResult() { }
        }
    }
}
