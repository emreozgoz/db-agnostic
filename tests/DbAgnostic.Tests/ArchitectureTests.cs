using DbAgnostic.Core.Persistence;
using Shouldly;
using Xunit;

namespace DbAgnostic.Tests;

/// <summary>
/// "Agnostic" bir iddia degil, bir kisittir. Kisiti test edilmiyorsa,
/// er ya da gec biri Core'a bir provider paketi ekler ve kimse fark etmez.
///
/// Provider basina ayri class library kullanmanin en buyuk faydasi tam da bu:
/// sizinti artik derleme sinirinda yakalanabilir hale geliyor.
/// </summary>
public class ArchitectureTests
{
    private static readonly string[] ProviderAssemblyKeywords =
    [
        "Npgsql",
        "EntityFrameworkCore.SqlServer",
        "EntityFrameworkCore.Sqlite",
        "Microsoft.Data.SqlClient",
        "Microsoft.Data.Sqlite"
    ];

    [Fact]
    public void Core_hicbir_provider_paketini_referanslamamali()
    {
        var coreAssembly = typeof(AppDbContext).Assembly;

        var sizintilar = coreAssembly
            .GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .Where(name => ProviderAssemblyKeywords.Any(
                keyword => name.Contains(keyword, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        sizintilar.ShouldBeEmpty(
            $"DbAgnostic.Core bir provider paketine baglanmis: {string.Join(", ", sizintilar)}. " +
            "Providera ozel kod, ilgili DbAgnostic.Provider.* kutuphanesine tasinmali.");
    }

    [Fact]
    public void Core_provider_enumunun_disinda_provider_ismi_gecirmemeli()
    {
        // Core'daki tip isimleri provider adi tasimamali (DatabaseProvider enum'u haric).
        var yasaklilar = typeof(AppDbContext).Assembly
            .GetTypes()
            .Where(t => t.Name.Contains("Npgsql") || t.Name.Contains("SqlServer") || t.Name.Contains("Sqlite"))
            .Select(t => t.FullName!)
            .ToList();

        yasaklilar.ShouldBeEmpty(
            $"Core'da providera ozel tip(ler) var: {string.Join(", ", yasaklilar)}");
    }
}
