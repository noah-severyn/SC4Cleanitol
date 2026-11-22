using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SC4CleanitolAvalonia.Services {
    internal class CatalogService : ICatalogService {

        private static readonly HttpClient Client = new HttpClient();
        private const string DbstatsEndpoint = "https://sc4proptexturecatalog-production.up.railway.app/api/dbstats";

        private const int MaxAttempts = 5;
        private const int AttemptTimeoutMs = 5000;
        private const int RetryDelayMs = 2000;

        /// <summary>
        /// Gets last updated timestamp of the Catalog database.
        /// </summary>
        /// <remarks>The Catalog API sleeps after periods of inactivity, so try again until a successful response is received..</remarks>
        /// <returns>A <see cref="DateTime"/> parsed from the <c>UpdatedOn</c> field in the response payload.</returns>
        public async Task<DateTime> GetLastUpdateAsync() {
            for (int attempt = 1; ; attempt++) {
                try {
                    using CancellationTokenSource cts = new CancellationTokenSource(AttemptTimeoutMs);
                    using Stream stream = await Client.GetStreamAsync(DbstatsEndpoint, cts.Token);
                    using JsonDocument doc = await JsonDocument.ParseAsync(stream, cancellationToken: cts.Token);
                    JsonElement root = doc.RootElement;
                    JsonElement entry = root.ValueKind == JsonValueKind.Array ? root[0] : root;
                    return entry.GetProperty("UpdatedOn").GetDateTime().ToLocalTime(); //API time is UTC
                } catch (Exception ex) when (attempt < MaxAttempts && (ex is HttpRequestException || ex is OperationCanceledException || ex is JsonException)) {
                    await Task.Delay(RetryDelayMs);
                }
            }
        }


        private const string DatabaseUrl = "https://raw.githubusercontent.com/noah-severyn/SC4PropTextureCatalog/main/SC4PropTextureCatalogAPI/data/Catalog.db";
        public static readonly string DatabasePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SC4Cleanitol", "Catalog.db");
        /// <summary>
        /// Downloads the Catalog database from Github to <c>%APPDATA%\SC4Cleanitol\Catalog.db</c>.
        /// </summary>
        public async Task<string> DownloadAsync() {
            Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath)!);
            string tempPath = DatabasePath + ".tmp";
            using (HttpResponseMessage response = await Client.GetAsync(DatabaseUrl, HttpCompletionOption.ResponseHeadersRead)) {
                response.EnsureSuccessStatusCode();
                await using Stream source = await response.Content.ReadAsStreamAsync();

                // Download to a temp file first so a failed download doesn't corrupt an existing database.
                await using FileStream target = File.Create(tempPath);
                await source.CopyToAsync(target);
            }

            File.Move(tempPath, DatabasePath, overwrite: true);
            return DatabasePath;
        }
    }
}
