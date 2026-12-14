# CommerceCore — İlerleme Durumu

> Bu dosya CommerceCore projesinin güncel ilerleme durumunu ve sıradaki hedeflerini takip eder.

## Mevcut Aşama
- **Aktif Aşama:** Aşama 1 — Catalog Service
- **Durum:** `Catalog.Domain`, `Catalog.Application`, `Catalog.Infrastructure` katmanları ve PostgreSQL veritabanı şeması tamamlandı; API uç noktaları ve birim testleri aşamasında.

## Sonraki Aşamalara Planlanan Bileşenler
Aşağıdaki bileşenler ilgili yol haritası aşamalarında devreye alınacaktır:
- YARP API Gateway ve merkezi Identity/JWT doğrulaması *(Aşama 7)*
- SignalR canlı bildirim altyapısı, React Frontend, OpenTelemetry ve CI/CD *(Aşama 6, 9, 10)*
- RabbitMQ, Outbox Pattern ve Saga orkestrasyonu *(Aşama 5)*
- `Catalog` toplu ürün fiyat/aktiflik doğrulama uç noktası *(Aşama 3-4 `Basket` & `Order` checkout entegrasyonu)*

## Aktif Görev Listesi — Aşama 1 (`Catalog Service`)
- [x] `docs/services/catalog.md` — Catalog API kontratı, entity/kurallar ve endpoint özeti
- [x] `CommerceCore.sln` + `Catalog` katman iskeleti (`Domain`, `Application`, `Infrastructure`, `API`)
- [x] `Catalog.Domain` entity/kuralları ve `Catalog.Application` command/query handler'ları
- [x] `docker-compose.yml` içinde PostgreSQL kurulumu (`localhost:5433`) ve EF Core `InitialCreate` migration
- [ ] `Catalog.API` Minimal API uç noktaları (`/api/categories`, `/api/products`) ve `ProblemDetails` merkezi hata yönetimi
- [ ] `Catalog.UnitTests` domain & handler unit testleri (`dotnet test`)

## Tamamlananlar
- [x] Dokümantasyon ve mimari takip düzeni (`docs/context.md`, `docs/progress.md`)
- [x] Aşama 0: MVP gereksinimleri (`requirements.md`), Context Map (`context-map.md`), Domain & Checkout (`domain-and-checkout.md`), İlk 3 ADR (`adrs.md`)

## Sıradaki Hedef
`Catalog.API` katmanında Minimal API uç noktalarını, handler DI kayıtlarını ve `ProblemDetails` tabanlı merkezi hata yönetimini tamamlayıp ardından `Catalog.UnitTests` testlerini yazmak.
