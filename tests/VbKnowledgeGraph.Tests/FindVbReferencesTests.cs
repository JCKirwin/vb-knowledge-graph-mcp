using VbKnowledgeGraph;
using Xunit;

namespace VbKnowledgeGraph.Tests;

/// <summary>
/// Regression tests for VbTools.FindVbReferences (AI-370 / backlog #530).
///
/// Bug: the `containingSymbols` and `importRefs` sub-queries in FindVbReferences referenced
/// `LIMIT @limit` in their SQL but never bound an `@limit` parameter. Microsoft.Data.Sqlite
/// rejects the unbound parameter at ExecuteReader, so EVERY call to find_vb_references threw,
/// surfacing as the generic MCP error "An error occurred invoking 'find_vb_references'".
/// Only `edgeRefs` bound `@limit` correctly. These tests pin the fixed behaviour.
///
/// VbTools reads its active store from the public static ServerState.Store.
/// </summary>
public class FindVbReferencesTests : IDisposable
{
    private readonly string _dbPath;
    private readonly SqliteStore _store;

    public FindVbReferencesTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"vbkg-findrefs-{Guid.NewGuid():N}.db");
        _store = new SqliteStore(_dbPath);   // constructor creates the schema
        SeedSampleData(_store);
        ServerState.Store = _store;
        ServerState.RootPath = Path.GetTempPath();
    }

    private static void SeedSampleData(SqliteStore store)
    {
        // InsertSymbol(fileId, kind, name, qualifiedName, ns, signature, returnType,
        //              access, modifiers, lineStart, lineEnd, parentSymbolId)

        // Customer class + a contained method whose qualified_name contains "Customer"
        // (drives containingSymbols / "Name Matches" — the primary throw site).
        var f1 = store.InsertFile("Customer.vb", DateTime.UtcNow.ToString("o"), "hash1", 100);
        var customerId = store.InsertSymbol(f1, "Class", "Customer", "MyApp.Customer",
            "MyApp", null, null, "Public", null, 1, 50, null);
        store.InsertSymbol(f1, "Function", "GetName", "MyApp.Customer.GetName",
            "MyApp", "Public Function GetName() As String", "String", "Public", null, 10, 15, customerId);
        store.InsertImport(f1, "System");

        // Order Inherits Customer — drives edgeRefs / "Structural References".
        var f2 = store.InsertFile("Order.vb", DateTime.UtcNow.ToString("o"), "hash2", 200);
        var orderId = store.InsertSymbol(f2, "Class", "Order", "MyApp.Order",
            "MyApp", null, null, "Public", null, 1, 80, null);
        store.InsertEdge(orderId, "Customer", "Inherits", customerId);
    }

    public void Dispose()
    {
        ServerState.Store = null;
        _store.Dispose();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { if (File.Exists(_dbPath)) File.Delete(_dbPath); } catch { /* best effort */ }
    }

    [Fact]
    public void FindVbReferences_OnEmptyMatch_DoesNotThrow()
    {
        // The core regression: even with no matching rows, containingSymbols executes and
        // (pre-fix) threw on the unbound @limit. Use a name that matches nothing.
        var ex = Record.Exception(() => VbTools.FindVbReferences("ZzzNoSuchSymbol"));
        Assert.Null(ex);
    }

    [Fact]
    public void FindVbReferences_WithDefaultLimit_DoesNotThrow()
    {
        var ex = Record.Exception(() => VbTools.FindVbReferences("Customer"));
        Assert.Null(ex);
    }

    [Fact]
    public void FindVbReferences_ExercisesNameMatches_TheFixedQuery()
    {
        // containingSymbols: GetName's qualified_name "MyApp.Customer.GetName" matches
        // %Customer% while its name "GetName" != "Customer".
        var result = VbTools.FindVbReferences("Customer", 30);
        Assert.Contains("Name Matches", result);
        Assert.Contains("GetName", result);
    }

    [Fact]
    public void FindVbReferences_ExercisesStructuralReferences()
    {
        // edgeRefs: Order Inherits Customer.
        var result = VbTools.FindVbReferences("Customer", 30);
        Assert.Contains("Structural References", result);
    }
}
