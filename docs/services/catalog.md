# Catalog Service — Servis Kontratı ve Tasarım Özeti

Bu doküman **Aşama 1 (`Catalog Service`)** kapsamında ürün ve kategori yönetim servisinin sorumluluk sınırlarını, domain kurallarını, API endpoint kontratını ve DTO yapılarını tanımlar.

---

## 1. Sorumluluk ve Kapsam Sınırları

- **Veri Sahipliği:** `Catalog` servisi yalnızca `Category` ve `Product` verilerinin sahibidir (`catalog_db` - PostgreSQL).
- **Kapsam İçi (Aşama 1):**
  - Kategori ve ürün CRUD işlemleri (silme yerine aktif/pasif yönetimi)
  - Sayfalama (pagination), kategori/aktiflik/arama filtreleme ve sıralama (sorting)
  - Domain invariant korumaları, giriş doğrulama (validation) ve RFC 7807 `ProblemDetails` tabanlı merkezi hata yönetimi
- **Kapsam Dışı / Sonraki Aşamalara Ertelenenler:**
  - **Stok Bilgisi:** Katalogda stok miktarı tutulmaz; stok tamamen `Inventory` servisine aittir.
  - **Redis Cache & `ProductUpdated` Event:** Önbellekleme ve RabbitMQ üzerinden cache invalidation akışı Aşama 3 ve Aşama 5 kapsamında devreye alınacaktır.
  - **JWT Yetkilendirme:** Merkezi `Identity` ve `YARP Gateway` Aşama 7'de devreye gireceğinden, Aşama 1'de endpoint'ler açık çalışır (hedef rol dağılımı aşağıda belirtilmiştir).

---

## 2. Katman Yapısı ve Mimari Kararlar

```text
src/Services/Catalog/
├── Catalog.Domain/          # Saf C# entity'ler, iş kuralları (invariants), domain exception (Dış paket bağımlılığı yok)
├── Catalog.Application/     # Yalın Command/Query handler'lar, DTO'lar, odaklı repository arayüzleri (MediatR yok)
├── Catalog.Infrastructure/  # EF Core CatalogDbContext, entity konfigürasyonları, migration'lar, PostgreSQL erişimi
└── Catalog.API/             # Minimal API (MapGroup) uç noktaları, DI kaydı, Global Exception Handling
```

- **Yalın Handler Yaklaşımı:** MediatR kullanılmaz; her kullanım senaryosu tek sorumluluklu bir C# sınıfı (`CreateProductHandler`, `GetProductsHandler` vb.) olarak yazılır.
- **Pragmatik Repository:** `GenericRepository<T>` oluşturulmaz. `Catalog.Application` katmanını EF Core'dan izole etmek ve handler unit testlerini kolaylaştırmak için yalnızca gerçek ihtiyaç duyulan metotları içeren yalın `IProductRepository` ve `ICategoryRepository` arayüzleri tanımlanır.

---

## 3. Domain Modeli ve İş Kuralları (`Invariants`)

### `Category`
| Alan | Tip | Kurallar / Kısıtlar |
|---|---|---|
| `Id` | `Guid` | Primary Key |
| `Name` | `string` | Boş olamaz, trim edilir, maks. `100` karakter, **benzersizdir** (Unique Index) |

- **Davranışlar:** `Category.Create(name)`, `Rename(name)`

### `Product` (Aggregate Root)
| Alan | Tip | Kurallar / Kısıtlar |
|---|---|---|
| `Id` | `Guid` | Primary Key |
| `Name` | `string` | Boş olamaz, trim edilir, maks. `200` karakter |
| `Description` | `string?` | Opsiyonel ürün açıklaması, maks. `1000` karakter |
| `Price` | `decimal` | `Price > 0` zorunludur (`numeric(18,2)`); `0` veya negatif olamaz |
| `CategoryId` | `Guid` | Boş (`Guid.Empty`) olamaz; geçerli bir `Category` kaydına karşılık gelmelidir |
| `Sku` | `string` | Boş olamaz, trim + büyük harf normalize edilir, maks. `64` karakter, **benzersizdir** (Unique Index) |
| `IsActive` | `bool` | Varsayılan `true`. Pasif ürünlerle yeni sipariş oluşturulamaz |
| `CreatedAt` | `DateTime` | Oluşturulma anı (`UTC`) |

- **Davranışlar:**
  - `Product.Create(name, description, price, categoryId, sku)`
  - `UpdateDetails(name, description, categoryId, sku)`
  - `UpdatePrice(newPrice)` *(fiyat değişimini açık bir domain davranışı olarak ayırır)*
  - `Activate()` / `Deactivate()` *(sipariş geçmişinde `ProductId` referansı yaşayacağı için hard-delete yerine aktif/pasif yönetimi uygulanır)*

---

## 4. API Endpoint Kontratı

### Kategoriler (`/api/categories`)
| Metot | Endpoint | Hedef Rol | Açıklama | Başarılı Yanıt |
|---|---|---|---|---|
| `GET` | `/api/categories` | Public | Tüm kategorileri alfabetik listeler | `200 OK` (`IReadOnlyList<CategoryResponse>`) |
| `GET` | `/api/categories/{id:guid}` | Public | Tekil kategori bilgisini döner | `200 OK` / `404 Not Found` |
| `POST` | `/api/categories` | Admin | Yeni kategori oluşturur | `201 Created` (`CategoryResponse`) |
| `PUT` | `/api/categories/{id:guid}` | Admin | Kategori adını günceller | `200 OK` (`CategoryResponse`) |

### Ürünler (`/api/products`)
| Metot | Endpoint | Hedef Rol | Açıklama | Başarılı Yanıt |
|---|---|---|---|---|
| `GET` | `/api/products` | Public | Sayfalama, filtreleme ve sıralama ile ürün listeler | `200 OK` (`PagedResponse<ProductResponse>`) |
| `GET` | `/api/products/{id:guid}` | Public | Tekil ürün detayını döner | `200 OK` / `404 Not Found` |
| `POST` | `/api/products` | Admin | Yeni ürün oluşturur | `201 Created` (`ProductResponse`) |
| `PUT` | `/api/products/{id:guid}` | Admin | Ürün bilgilerini ve fiyatını günceller | `200 OK` (`ProductResponse`) |
| `PATCH` | `/api/products/{id:guid}/status` | Admin | Ürünü aktif veya pasif yapar | `204 No Content` |

#### `GET /api/products` Sorgu Parametreleri
- `page` (`int`, varsayılan: `1`, min: `1`)
- `pageSize` (`int`, varsayılan: `12`, min: `1`, maks: `50`)
- `categoryId` (`Guid?`, opsiyonel kategori filtresi)
- `search` (`string?`, opsiyonel ürün adı veya SKU araması)
- `isActive` (`bool?`, varsayılan: `true` — müşteriler yalnızca aktif ürünleri görür; yönetim görünümü için `false` veya tümü sorgulanabilir)
- `sort` (`string?`, desteklenen değerler: `newest` *(varsayılan)*, `price_asc`, `price_desc`, `name_asc`)

> **Servisler Arası Entegrasyon Notu:** Checkout akışında `Order` servisinin çoklu ürün fiyat ve aktiflik bilgisini tek seferde doğrulayacağı toplu sorgu uç noktası (`POST /api/products/validate`), Aşama 3-4 (`Basket` & `Order` entegrasyonu) kapsamında eklenecektir.

---

## 5. DTO Yapıları

```csharp
// Category DTOs
public sealed record CreateCategoryRequest(string Name);
public sealed record UpdateCategoryRequest(string Name);
public sealed record CategoryResponse(Guid Id, string Name);

// Product DTOs
public sealed record CreateProductRequest(
    string Name,
    string? Description,
    decimal Price,
    Guid CategoryId,
    string Sku);

public sealed record UpdateProductRequest(
    string Name,
    string? Description,
    decimal Price,
    Guid CategoryId,
    string Sku);

public sealed record UpdateProductStatusRequest(bool IsActive);

public sealed record ProductResponse(
    Guid Id,
    string Name,
    string? Description,
    decimal Price,
    Guid CategoryId,
    string CategoryName,
    string Sku,
    bool IsActive,
    DateTime CreatedAt);

// Ortak Sayfalama Zarfı
public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}
```

---

## 6. Standart Hata Kodları (`ProblemDetails`)

| HTTP Kodu | Durum | Örnek Senaryo |
|---|---|---|
| `400 Bad Request` | Giriş doğrulama / Domain kuralı ihlali | `Price <= 0`, boş `Name` veya `Sku`, geçersiz sayfalama parametresi |
| `404 Not Found` | Kayıt bulunamadı | Var olmayan `ProductId` veya `CategoryId` ile işlem yapma |
| `409 Conflict` | Tekillik (Uniqueness) ihlali | Aynı isimde kategori veya aynı `SKU` ile ikinci bir ürün ekleme |
| `500 Internal Server Error` | Beklenmeyen sunucu hatası | Yakalanmamış altyapı / veritabanı bağlantı hatası |
