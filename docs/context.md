# CommerceCore — Kompakt Mimari Haritası

Bu doküman CommerceCore platformunun servis sınırlarını, asenkron olay akışını, geliştirme yol haritasını ve dizin mimarisini özetler. Servis kontratları `docs/services/`, mimari kararlar `docs/adr/` altında yer alır.

## 1. Servisler ve Veri Sahipliği

| Servis | Sorumluluk | Veri Deposu |
|---|---|---|
| **Gateway (YARP)** | Routing, merkezi auth, rate limit, CORS (iş kuralı yok) | - |
| **Identity** | Kayıt, giriş, JWT, refresh token, roller | PostgreSQL |
| **Catalog** | Ürün ve kategori CRUD, fiyat, SKU (stok bilgisi yok) | PostgreSQL + Redis (cache) |
| **Basket** | Geçici kullanıcı sepeti (`basket:{userId}`, 7 gün TTL) | Redis |
| **Inventory** | Stok miktarı, rezervasyon, concurrency (optimistic locking) | PostgreSQL |
| **Order** | Sipariş yaşam döngüsü, ürün fiyat/ad snapshot'ı, CQRS, Outbox | PostgreSQL |
| **Notification** | RabbitMQ event'lerini dinleyip SignalR ile canlı bildirim gönderme | İlk sürümde DB yok |

## 2. Çekirdek Event Akışı (RabbitMQ)

| Event | Üreten | Dinleyen |
|---|---|---|
| `OrderCreated` | Order | Inventory |
| `StockReserved` | Inventory | Order |
| `StockReservationFailed` | Inventory | Order |
| `OrderConfirmed` | Order | Notification |
| `OrderCancelled` | Order | Inventory, Notification |
| `OrderShipped` | Order | Notification |
| `ProductUpdated` | Catalog | Catalog / Cache Invalidation |

## 3. 11 Aşamalı Yol Haritası

0. **Tasarım & Temel:** Context map, domain sınırları, checkout akışı, ilk 3 ADR *(kod yok)*
1. **Catalog Service:** İlk çalışan servis şablonu (API, DDD katmanları, PostgreSQL, Docker, unit test)
2. **Inventory Service:** Ayrı DB, stok rezervasyonu, optimistic locking / race condition
3. **Basket Service:** Redis key tasarımı, TTL, checkout öncesi Catalog'dan fiyat doğrulama
4. **Order Service:** Aggregate Root, durum geçişleri (`Pending → Confirmed/Cancelled → Preparing → Shipped → Delivered`), CQRS, `Basket`/`Catalog` HTTP doğrulaması ile `Pending` sipariş oluşturma
5. **RabbitMQ & EDA:** `Order ↔ Inventory` stok rezervasyon akışı, Topic exchange, DLQ, Outbox Pattern, Idempotent Consumer, Saga
6. **SignalR & Notification:** `user:{userId}` grupları, JWT auth, canlı sipariş takibi ve React + TypeScript frontend arayüzü
7. **YARP Gateway & Identity:** Reverse proxy, JWT, rate limiting
8. **Test Mühendisliği:** Unit + Testcontainers Integration + E2E & dağıtık hata senaryoları *(son 1 ürün yarışı, duplicate event, servis/Redis kesintileri, yetkisiz erişim, iptalde stok iadesi)*
9. **Observability:** Serilog, OpenTelemetry, distributed tracing, health checks
10. **CI/CD & Deployment:** GitHub Actions + Docker Compose

## 4. Klasör ve Katman Yapısı

```text
CommerceCore/
├── src/
│   ├── Gateway/CommerceCore.Gateway/
│   ├── Services/
│   │   ├── Catalog/      (API, Application, Domain, Infrastructure)
│   │   ├── Inventory/    (API, Application, Domain, Infrastructure)
│   │   ├── Order/        (API, Application, Domain, Infrastructure)
│   │   ├── Basket/       (API, Application, Infrastructure — zengin domain yok)
│   │   ├── Notification/ (API, Application, Infrastructure — zengin domain yok)
│   │   └── Identity/     (Identity.API)
│   └── BuildingBlocks/   (Observability, Messaging, SharedKernel)
└── tests/                (UnitTests, IntegrationTests, E2ETests)
```
