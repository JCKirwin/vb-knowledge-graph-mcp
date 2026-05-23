using Microsoft.Data.Sqlite;
using Xunit;
using VbKnowledgeGraph;

namespace VbKnowledgeGraph.Tests;

public class SqliteStoreTests : IDisposable
{
    private readonly string _dbPath;

    public SqliteStoreTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"vbkg-store-{Guid.NewGuid():N}.db");
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { if (File.Exists(_dbPath)) File.Delete(_dbPath); } catch { }
        try { if (File.Exists(_dbPath + "-wal")) File.Delete(_dbPath + "-wal"); } catch { }
        try { if (File.Exists(_dbPath + "-shm")) File.Delete(_dbPath + "-shm"); } catch { }
    }

    [Fact]
    public void Constructor_CreatesSchemaWithoutError()
    {
        using var store = new SqliteStore(_dbPath);

        var tables = store.Query("SELECT name FROM sqlite_master WHERE type='table' ORDER BY name");
        var tableNames = tables.Select(r => (string)r["name"]!).ToList();

        Assert.Contains("files", tableNames);
        Assert.Contains("symbols", tableNames);
        Assert.Contains("edges", tableNames);
        Assert.Contains("imports", tableNames);
        Assert.Contains("bridge_mappings", tableNames);
    }

    [Fact]
    public void InsertFile_ReturnsPositiveId()
    {
        using var store = new SqliteStore(_dbPath);

        var id = store.InsertFile("test.vb", DateTime.UtcNow.ToString("o"), "abc123", 100);

        Assert.True(id > 0);
    }

    [Fact]
    public void InsertFile_UpsertOnConflict()
    {
        using var store = new SqliteStore(_dbPath);

        var id1 = store.InsertFile("test.vb", "2026-01-01", "hash1", 100);
        var id2 = store.InsertFile("test.vb", "2026-01-02", "hash2", 200);

        Assert.Equal(id1, id2);

        var hash = store.GetFileHash("test.vb");
        Assert.Equal("hash2", hash);
    }

    [Fact]
    public void GetFileHash_ReturnsNullForMissingFile()
    {
        using var store = new SqliteStore(_dbPath);

        var hash = store.GetFileHash("nonexistent.vb");

        Assert.Null(hash);
    }

    [Fact]
    public void InsertSymbol_RoundTripsViaQuery()
    {
        using var store = new SqliteStore(_dbPath);
        var fileId = store.InsertFile("test.vb", DateTime.UtcNow.ToString("o"));

        var symbolId = store.InsertSymbol(
            fileId, "Class", "MyClass", "Namespace.MyClass",
            "Namespace", "Public Class MyClass", null,
            "Public", null, 1, 10, null);

        Assert.True(symbolId > 0);

        var results = store.Query(
            "SELECT kind, name, qualified_name FROM symbols WHERE id = @id",
            ("@id", symbolId));

        Assert.Single(results);
        Assert.Equal("Class", results[0]["kind"]);
        Assert.Equal("MyClass", results[0]["name"]);
        Assert.Equal("Namespace.MyClass", results[0]["qualified_name"]);
    }

    [Fact]
    public void InsertEdge_RoundTripsViaQuery()
    {
        using var store = new SqliteStore(_dbPath);
        var fileId = store.InsertFile("test.vb", DateTime.UtcNow.ToString("o"));
        var symbolId = store.InsertSymbol(fileId, "Class", "Child", "Child",
            null, null, null, "Public", null, 1, 5, null);

        store.InsertEdge(symbolId, "Parent", "Inherits");

        var edges = store.Query(
            "SELECT target_name, kind FROM edges WHERE source_id = @sid",
            ("@sid", symbolId));

        Assert.Single(edges);
        Assert.Equal("Parent", edges[0]["target_name"]);
        Assert.Equal("Inherits", edges[0]["kind"]);
    }

    [Fact]
    public void InsertImport_RoundTripsViaQuery()
    {
        using var store = new SqliteStore(_dbPath);
        var fileId = store.InsertFile("test.vb", DateTime.UtcNow.ToString("o"));

        store.InsertImport(fileId, "System.Text");

        var imports = store.Query(
            "SELECT namespace FROM imports WHERE file_id = @fid",
            ("@fid", fileId));

        Assert.Single(imports);
        Assert.Equal("System.Text", imports[0]["namespace"]);
    }

    [Fact]
    public void ClearAll_RemovesAllData()
    {
        using var store = new SqliteStore(_dbPath);
        var fileId = store.InsertFile("test.vb", DateTime.UtcNow.ToString("o"));
        store.InsertSymbol(fileId, "Class", "Test", "Test",
            null, null, null, "Public", null, 1, 5, null);

        store.ClearAll();

        var files = store.Query("SELECT COUNT(*) as cnt FROM files");
        Assert.Equal(0L, Convert.ToInt64(files[0]["cnt"]));
    }

    [Fact]
    public void Query_WithParameters_FiltersCorrectly()
    {
        using var store = new SqliteStore(_dbPath);
        var fileId = store.InsertFile("test.vb", DateTime.UtcNow.ToString("o"));
        store.InsertSymbol(fileId, "Class", "Alpha", "Alpha",
            null, null, null, "Public", null, 1, 5, null);
        store.InsertSymbol(fileId, "Module", "Beta", "Beta",
            null, null, null, "Public", null, 6, 10, null);

        var classes = store.Query(
            "SELECT name FROM symbols WHERE kind = @kind",
            ("@kind", "Class"));

        Assert.Single(classes);
        Assert.Equal("Alpha", classes[0]["name"]);
    }

    [Fact]
    public void DeleteFileData_CascadesSymbolsAndEdges()
    {
        using var store = new SqliteStore(_dbPath);
        var fileId = store.InsertFile("test.vb", DateTime.UtcNow.ToString("o"));
        var symId = store.InsertSymbol(fileId, "Class", "Test", "Test",
            null, null, null, "Public", null, 1, 5, null);
        store.InsertEdge(symId, "Base", "Inherits");
        store.InsertImport(fileId, "System");

        store.DeleteFileData(fileId);

        var symbols = store.Query("SELECT COUNT(*) as cnt FROM symbols");
        var edges = store.Query("SELECT COUNT(*) as cnt FROM edges");
        var imports = store.Query("SELECT COUNT(*) as cnt FROM imports");
        Assert.Equal(0L, Convert.ToInt64(symbols[0]["cnt"]));
        Assert.Equal(0L, Convert.ToInt64(edges[0]["cnt"]));
        Assert.Equal(0L, Convert.ToInt64(imports[0]["cnt"]));
    }
}
