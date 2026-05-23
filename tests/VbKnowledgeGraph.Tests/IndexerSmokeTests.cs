using Microsoft.Data.Sqlite;
using Xunit;
using VbKnowledgeGraph;

namespace VbKnowledgeGraph.Tests;

public class IndexerSmokeTests : IDisposable
{
    private readonly string _dbPath;
    private readonly string _fixtureDir;

    public IndexerSmokeTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"vbkg-test-{Guid.NewGuid():N}.db");
        _fixtureDir = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "Fixtures", "SimpleVbProject"));
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { if (File.Exists(_dbPath)) File.Delete(_dbPath); } catch { }
        try { if (File.Exists(_dbPath + "-wal")) File.Delete(_dbPath + "-wal"); } catch { }
        try { if (File.Exists(_dbPath + "-shm")) File.Delete(_dbPath + "-shm"); } catch { }
    }

    [Fact]
    public void IndexAll_FindsAllFixtureFiles()
    {
        using var store = new SqliteStore(_dbPath);
        var indexer = new VbIndexer(store, _fixtureDir);

        var result = indexer.IndexAll();

        Assert.Equal(7, result.TotalFiles);
        Assert.Equal(7, result.IndexedFiles);
        Assert.Equal(0, result.SkippedFiles);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void IndexAll_ExtractsClassSymbols()
    {
        using var store = new SqliteStore(_dbPath);
        var indexer = new VbIndexer(store, _fixtureDir);

        var result = indexer.IndexAll();

        Assert.True(result.SymbolCounts.ContainsKey("Class"), "Should find Class symbols");
        Assert.True(result.SymbolCounts["Class"] >= 5,
            $"Expected at least 5 classes, got {result.SymbolCounts["Class"]}");
    }

    [Fact]
    public void IndexAll_ExtractsModuleSymbols()
    {
        using var store = new SqliteStore(_dbPath);
        var indexer = new VbIndexer(store, _fixtureDir);

        var result = indexer.IndexAll();

        Assert.True(result.SymbolCounts.ContainsKey("Module"), "Should find Module symbols");
        Assert.True(result.SymbolCounts["Module"] >= 1);
    }

    [Fact]
    public void IndexAll_ExtractsInterfaceSymbols()
    {
        using var store = new SqliteStore(_dbPath);
        var indexer = new VbIndexer(store, _fixtureDir);

        var result = indexer.IndexAll();

        Assert.True(result.SymbolCounts.ContainsKey("Interface"), "Should find Interface symbols");
        Assert.True(result.SymbolCounts["Interface"] >= 1);
    }

    [Fact]
    public void IndexAll_ExtractsEnumSymbols()
    {
        using var store = new SqliteStore(_dbPath);
        var indexer = new VbIndexer(store, _fixtureDir);

        var result = indexer.IndexAll();

        Assert.True(result.SymbolCounts.ContainsKey("Enum"), "Should find Enum symbols");
        Assert.True(result.SymbolCounts["Enum"] >= 2, "Should find at least 2 enums");
    }

    [Fact]
    public void IndexAll_ExtractsMethodSymbols()
    {
        using var store = new SqliteStore(_dbPath);
        var indexer = new VbIndexer(store, _fixtureDir);

        var result = indexer.IndexAll();

        var hasSub = result.SymbolCounts.ContainsKey("Sub");
        var hasFunction = result.SymbolCounts.ContainsKey("Function");
        Assert.True(hasSub || hasFunction, "Should find Sub or Function symbols");
        var totalMethods = (hasSub ? result.SymbolCounts["Sub"] : 0)
                         + (hasFunction ? result.SymbolCounts["Function"] : 0);
        Assert.True(totalMethods >= 5, $"Expected at least 5 methods, got {totalMethods}");
    }

    [Fact]
    public void IndexAll_ExtractsEdges()
    {
        using var store = new SqliteStore(_dbPath);
        var indexer = new VbIndexer(store, _fixtureDir);

        var result = indexer.IndexAll();

        Assert.True(result.TotalEdges > 0, "Should find relationship edges");
        Assert.True(result.EdgeCounts.ContainsKey("Inherits"), "Should find Inherits edges");
        Assert.True(result.EdgeCounts.ContainsKey("Implements"), "Should find Implements edges");
    }

    [Fact]
    public void IndexAll_Incremental_SkipsUnchangedFiles()
    {
        using var store = new SqliteStore(_dbPath);
        var indexer = new VbIndexer(store, _fixtureDir);

        indexer.IndexAll();
        var result2 = indexer.IndexAll(incremental: true);

        Assert.Equal(7, result2.TotalFiles);
        Assert.Equal(7, result2.SkippedFiles);
        Assert.Equal(0, result2.IndexedFiles);
    }

    [Fact]
    public void IndexAll_TotalSymbolsIsPositive()
    {
        using var store = new SqliteStore(_dbPath);
        var indexer = new VbIndexer(store, _fixtureDir);

        var result = indexer.IndexAll();

        Assert.True(result.TotalSymbols > 0, $"Expected positive total symbols, got {result.TotalSymbols}");
    }
}
