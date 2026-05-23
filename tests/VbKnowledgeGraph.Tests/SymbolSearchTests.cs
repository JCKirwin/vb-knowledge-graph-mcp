using Microsoft.Data.Sqlite;
using Xunit;
using VbKnowledgeGraph;

namespace VbKnowledgeGraph.Tests;

public class SymbolSearchTests : IDisposable
{
    private readonly string _dbPath;
    private readonly SqliteStore _store;
    private readonly IndexResult _indexResult;

    public SymbolSearchTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"vbkg-search-{Guid.NewGuid():N}.db");
        _store = new SqliteStore(_dbPath);

        var fixtureDir = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "Fixtures", "SimpleVbProject"));
        var indexer = new VbIndexer(_store, fixtureDir);
        _indexResult = indexer.IndexAll();
    }

    public void Dispose()
    {
        _store.Dispose();
        SqliteConnection.ClearAllPools();
        try { if (File.Exists(_dbPath)) File.Delete(_dbPath); } catch { }
        try { if (File.Exists(_dbPath + "-wal")) File.Delete(_dbPath + "-wal"); } catch { }
        try { if (File.Exists(_dbPath + "-shm")) File.Delete(_dbPath + "-shm"); } catch { }
    }

    [Fact]
    public void Search_FindsSimpleClassByName()
    {
        var results = _store.Query(
            "SELECT name, kind FROM symbols WHERE name = @n",
            ("@n", "SimpleClass"));

        Assert.Single(results);
        Assert.Equal("Class", results[0]["kind"]);
    }

    [Fact]
    public void Search_FindsSimpleModuleByName()
    {
        var results = _store.Query(
            "SELECT name, kind FROM symbols WHERE name = @n",
            ("@n", "SimpleModule"));

        Assert.Single(results);
        Assert.Equal("Module", results[0]["kind"]);
    }

    [Fact]
    public void Search_FindsInterfaceByName()
    {
        var results = _store.Query(
            "SELECT name, kind FROM symbols WHERE name = @n",
            ("@n", "ISimpleInterface"));

        Assert.Single(results);
        Assert.Equal("Interface", results[0]["kind"]);
    }

    [Fact]
    public void Search_FindsEnumsByName()
    {
        var results = _store.Query(
            "SELECT name FROM symbols WHERE kind = @k ORDER BY name",
            ("@k", "Enum"));

        var names = results.Select(r => (string)r["name"]!).ToList();
        Assert.Contains("Priority", names);
        Assert.Contains("Status", names);
    }

    [Fact]
    public void Search_FindsMethodByQualifiedName()
    {
        var results = _store.Query(
            "SELECT name, kind FROM symbols WHERE qualified_name = @qn",
            ("@qn", "SimpleVbProject.SimpleClass.GetName"));

        Assert.Single(results);
        Assert.Equal("GetName", results[0]["name"]);
    }

    [Fact]
    public void Search_FindsInheritanceEdge()
    {
        var results = _store.Query("""
            SELECT e.target_name, e.kind
            FROM edges e
            JOIN symbols s ON e.source_id = s.id
            WHERE s.name = @n AND e.kind = 'Inherits'
            """,
            ("@n", "ConcreteProcessor"));

        Assert.Single(results);
        Assert.Equal("BaseProcessor", results[0]["target_name"]);
    }

    [Fact]
    public void Search_FindsImplementsEdges()
    {
        var results = _store.Query("""
            SELECT e.target_name
            FROM edges e
            JOIN symbols s ON e.source_id = s.id
            WHERE s.name = @n AND e.kind = 'Implements'
            """,
            ("@n", "ConcreteProcessor"));

        Assert.True(results.Count >= 1, "ConcreteProcessor should implement at least 1 interface");
        var targets = results.Select(r => (string)r["target_name"]!).ToList();
        Assert.Contains("ISimpleInterface", targets);
    }

    [Fact]
    public void Search_FindsHandlesEdge()
    {
        var results = _store.Query("""
            SELECT e.target_name
            FROM edges e
            JOIN symbols s ON e.source_id = s.id
            WHERE s.name = @n AND e.kind = 'Handles'
            """,
            ("@n", "OnDataReceived"));

        Assert.Single(results);
        Assert.Contains("DataReceived", (string)results[0]["target_name"]!);
    }

    [Fact]
    public void Search_FindsImports()
    {
        var results = _store.Query(
            "SELECT namespace FROM imports ORDER BY namespace");

        var namespaces = results.Select(r => (string)r["namespace"]!).ToList();
        Assert.Contains("System.Text", namespaces);
        Assert.Contains("System.Collections.Generic", namespaces);
    }

    [Fact]
    public void Search_FindsWithEventsField()
    {
        var results = _store.Query(
            "SELECT name, kind FROM symbols WHERE name = @n",
            ("@n", "_source"));

        Assert.Single(results);
        Assert.Equal("WithEvents", results[0]["kind"]);
    }

    [Fact]
    public void Search_FindsPropertySymbol()
    {
        var results = _store.Query(
            "SELECT name, kind FROM symbols WHERE name = @n AND kind = 'Property'",
            ("@n", "Age"));

        Assert.Single(results);
    }

    [Fact]
    public void Search_FtsFindsSymbolByPartialName()
    {
        var results = _store.Query(
            "SELECT name FROM symbols_fts WHERE symbols_fts MATCH @q",
            ("@q", "Simple*"));

        Assert.True(results.Count >= 3,
            $"FTS should match at least SimpleClass, SimpleModule, ISimpleInterface; got {results.Count}");
    }

    [Fact]
    public void Search_AllFixtureFilesAreIndexed()
    {
        var files = _store.Query("SELECT path FROM files ORDER BY path");

        Assert.Equal(7, files.Count);
        var paths = files.Select(r => (string)r["path"]!).ToList();
        Assert.Contains(paths, p => p.Contains("SimpleClass.vb"));
        Assert.Contains(paths, p => p.Contains("SimpleModule.vb"));
        Assert.Contains(paths, p => p.Contains("ISimpleInterface.vb"));
        Assert.Contains(paths, p => p.Contains("SimpleEnum.vb"));
        Assert.Contains(paths, p => p.Contains("InheritanceExample.vb"));
        Assert.Contains(paths, p => p.Contains("EventHandlerExample.vb"));
        Assert.Contains(paths, p => p.Contains("ImportsExample.vb"));
    }
}
