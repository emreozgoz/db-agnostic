# DbAgnostic — örnek proje

Makaledeki ("Database Agnostic Olmak") tüm kod. Derlenir, testleri geçer, API ayağa kalkar.

## Yapı

```
src/
  DbAgnostic.Core/                 Domain + DbContext + sorgular + sözleşmeler
                                   → hiçbir provider paketi tanımaz
  DbAgnostic.Provider.PostgreSql/  Npgsql + ILIKE dialect'i
  DbAgnostic.Provider.SqlServer/   SqlServer + CI collation dialect'i
  DbAgnostic.Provider.Sqlite/      Sqlite + LOWER() dialect'i + DateTimeOffset düzeltmesi
  DbAgnostic.Api/                  Provider'ı seçen tek yer
tests/
  DbAgnostic.Tests/                Davranış + mimari testleri
```

Bağımlılık yönü tek taraflı: `Api → Provider.* → Core`. Core hiçbir provider'ı bilmez, bunu bir mimari testi kilitler.

## Çalıştırma

```bash
dotnet test                                  # 8 test, SQLite in-memory
dotnet run --project src/DbAgnostic.Api      # http://localhost:5000
```

```
GET /                    → { "provider": "Sqlite" }
GET /orders?q=acme       → harf duyarsız arama
GET /orders/{id}
```

## Provider değiştirme

**Çalışma zamanında** — `appsettings.json`:

```json
{ "Database": { "Provider": "PostgreSql" } }
```

```bash
cp .env.example .env        # parolaları düzenleyin
docker compose up -d
dotnet run --project src/DbAgnostic.Api --environment PostgreSql
```

Makinenizde zaten bir PostgreSQL/SQL Server çalışıyorsa `.env` içinde host portunu değiştirin (`POSTGRES_PORT=55432` gibi) ve connection string'i ona göre güncelleyin.

Bağlantı bilgilerini dosyaya yazmadan denemek için ortam değişkeni de yeterli:

```bash
Database__Provider=PostgreSql \
ConnectionStrings__Default="Host=localhost;Port=55432;Database=dbagnostic;Username=postgres;Password=..." \
dotnet run --project src/DbAgnostic.Api
```

**Derleme zamanında** — tek veritabanı ile dağıtıyorsanız `DbAgnostic.Api.csproj`'dan diğer provider referanslarını silin ve `Program.cs`'teki switch yerine tek satır bırakın:

```csharp
builder.Services.UsePostgreSql();
```

Kullanmadığınız sürücü binary'ye hiç girmez.

## Yeni provider eklemek

1. `DbAgnostic.Provider.Oracle` adında bir class library açın, `Core`'u referanslayın.
2. `IDbProviderModule` ve `SqlDialectBase`'i implemente edin.
3. `UseOracle()` uzantısını yazın.
4. `DatabaseProvider` enum'una bir üye ekleyin.

Core'da ve mevcut hiçbir sorguda tek satır değişmez.

## Migration'lar

Migration'lar üretildikleri provider'a özeldir; her provider kendi assembly'sinde taşır:

```bash
dotnet ef migrations add Ilk \
  --project src/DbAgnostic.Provider.PostgreSql \
  --startup-project src/DbAgnostic.Api \
  -- --Database:Provider=PostgreSql

dotnet ef migrations add Ilk \
  --project src/DbAgnostic.Provider.SqlServer \
  --startup-project src/DbAgnostic.Api \
  -- --Database:Provider=SqlServer
```

Her şema değişikliğinde bu komut **her provider için** çalıştırılır. CI'da zorlamazsanız birileri unutur.

## Testler hakkında — önemli

`DbAgnostic.Tests` SQLite in-memory üzerinde çalışır: hızlı, bağımlılıksız. Kanıtladığı tek şey **modelin SQLite'a eşlenebildiğidir.** PostgreSQL veya SQL Server davranışını kanıtlamaz:

- SQLite'ta `decimal` aslında `REAL`
- SQLite şema kısıtlarını gevşek uygular
- SQLite'ta satır kilidi yok
- Harf duyarlılığı ve tarih tipleri farklı

Gerçek kanıt için Testcontainers ile aynı test paketini gerçek veritabanlarında çalıştırın ve CI'da her provider için bir job koşun.

> Test etmediğiniz provider, desteklemediğiniz provider'dır.
