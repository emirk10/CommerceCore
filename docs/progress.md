# CommerceCore — İlerleme Durumu

> Bu dosya CommerceCore projesinin güncel ilerleme durumunu ve sıradaki hedeflerini takip eder.

## Mevcut Aşama
- **Tamamlanan Son Aşama:** Aşama 1 — Catalog Service
- **Sıradaki Aktif Aşama:** Aşama 2 — Inventory Service
- **Durum:** `Catalog` servisi tüm katmanları (`Domain`, `Application`, `Infrastructure`, `API`), PostgreSQL şeması, RFC 7807 `ProblemDetails` merkezi hata yönetimi, canlı uç nokta doğrulaması ve `Catalog.UnitTests` (47 birim testi) ile tamamlandı.

## Sonraki Aşamalara Planlanan Bileşenler
Aşağıdaki bileşenler ilgili yol haritası aşamalarında devreye alınacaktır:
- `Inventory Service`: Ayrı PostgreSQL veritabanı, stok rezervasyonu ve optimistic locking / concurrency kontrolü *(Aşama 2)*
- `Catalog` toplu ürün fiyat/aktiflik doğrulama uç noktası ve Redis cache *(Aşama 3-4 `Basket` & `Order` checkout entegrasyonu)*
- RabbitMQ, Outbox Pattern ve Saga orkestrasyonu *(Aşama 5)*
- SignalR canlı bildirim altyapısı ve React Frontend *(Aşama 6)*
- YARP API Gateway ve merkezi Identity/JWT doğrulaması *(Aşama 7)*
- Testcontainers entegrasyon/E2E testleri, OpenTelemetry ve CI/CD *(Aşama 8, 9, 10)*

## Tamamlanan Görev Listesi — Aşama 1 (`Catalog Service`)
- [x] `docs/services/catalog.md` — Catalog API kontratı, entity/kurallar ve endpoint özeti
- [x] `CommerceCore.sln` + `Catalog` katman iskeleti (`Domain`, `Application`, `Infrastructure`, `API`)
- [x] `Catalog.Domain` entity/kuralları ve `Catalog.Application` command/query handler'ları
- [x] `docker-compose.yml` içinde PostgreSQL kurulumu (`localhost:5433`) ve EF Core `InitialCreate` migration
- [x] `Catalog.API` Minimal API uç noktaları (`/api/categories`, `/api/products`), `AddCatalogApplication` DI kayıtları ve `ProblemDetails` merkezi hata yönetimi (+ canlı PostgreSQL doğrulaması)
- [x] `Catalog.UnitTests` domain & application handler birim testleri (`47/47` başarılı `dotnet test`)

## Tamamlananlar
- [x] Dokümantasyon ve mimari takip düzeni (`docs/context.md`, `docs/progress.md`)
- [x] Aşama 0: MVP gereksinimleri (`requirements.md`), Context Map (`context-map.md`), Domain & Checkout (`domain-and-checkout.md`), İlk 3 ADR (`adrs.md`)
- [x] Aşama 1: `Catalog Service` (DDD katmanları, Minimal API, PostgreSQL + EF Core, `ProblemDetails`, `Catalog.UnitTests`)

## Sıradaki Hedef
Aşama 2 (`Inventory Service`) kapsamında `feat/inventory-service` branch'ine geçerek `docs/services/inventory.md` servis kontratını oluşturmak; ayrı PostgreSQL veritabanı, stok rezervasyon modeli ve optimistic locking (race condition önleme) yapısını tasarlayıp kodlamak.
