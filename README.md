# CommerceCore

ASP.NET Core, Domain-Driven Design (DDD) ve Event-Driven Architecture (EDA) yaklaşımlarıyla tasarlanan modüler, event-driven e-ticaret mikroservis platformu.

---

## Mimari Özeti ve Teknoloji Stack'i

- **Backend:** .NET / ASP.NET Core Web API (C#, yalın CQRS, SOLID)
- **Frontend:** React + TypeScript *(vitrin ve canlı sipariş takip arayüzü)*
- **Veritabanları:** PostgreSQL (servis başına ayrı veritabanı), Redis (sepet + cache)
- **Mesajlaşma & Gerçek Zamanlı:** RabbitMQ (Outbox Pattern, Idempotent Consumer, DLQ), SignalR
- **API Gateway:** YARP Reverse Proxy
- **Altyapı & Kalite:** Docker Compose, xUnit, Testcontainers, Serilog, OpenTelemetry, GitHub Actions

### Servisler

| Servis | Sorumluluk | Veri Deposu |
|---|---|---|
| **Gateway (YARP)** | Routing, merkezi auth, rate limiting, CORS | - |
| **Identity** | Kullanıcı kaydı, giriş, JWT & refresh token, roller | PostgreSQL |
| **Catalog** | Ürün ve kategori yönetimi, güncel fiyat doğrulama | PostgreSQL + Redis |
| **Basket** | Geçici alışveriş sepeti (`basket:{userId}`, TTL) | Redis |
| **Inventory** | Stok yönetimi, rezervasyon, optimistic locking | PostgreSQL |
| **Order** | Sipariş yaşam döngüsü, fiyat/ürün snapshot'ı, Outbox | PostgreSQL |
| **Notification** | RabbitMQ event'lerini dinleyip SignalR ile canlı bildirim | - |

---

## Dokümantasyon

- [Mimari Harita](docs/context.md) — Servisler, event akışı ve yol haritası
- [İlerleme Durumu](docs/progress.md) — Aktif görevler ve tamamlanan aşamalar
- [MVP Gereksinimleri](docs/design/requirements.md) — Kapsam sınırları, aktörler ve sistem gereksinimleri
- [Bounded Context & Context Map](docs/design/context-map.md) — Servis sınırları ve iletişim yönleri
- [Domain & Checkout Akışı](docs/design/domain-and-checkout.md) — Entity kuralları, durum geçişleri ve checkout senaryoları
- [Catalog Servis Kontratı](docs/services/catalog.md) — Ürün ve kategori domain kuralları, DTO'lar ve API uç noktaları
- [Mimari Karar Kayıtları (ADR)](docs/adr/adrs.md) — Teknik ve mimari karar kayıtları
