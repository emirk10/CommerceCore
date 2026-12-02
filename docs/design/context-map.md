# CommerceCore — Bounded Context & Context Map

Bu doküman her mikroservisin iş sınırlarını (Bounded Context) ve servisler arası iletişim yönlerini (Context Map) tanımlar.

---

## 1. Catalog Bounded Context

| Başlık | Tanım |
|---|---|
| **Ana Sorumluluk** | Ürün ve kategori kataloğunu yönetmek, listelemek ve güncel fiyat bilgisini sunmak. |
| **Sahip Olduğu Veri** | `Product` (`Id`, `Name`, `Description`, `Price`, `SKU`, `IsActive`), `Category` (`Id`, `Name`). *(PostgreSQL + okuma için Redis cache)* |
| **Kapsam Dışı (Bilmemesi Gerekenler)** | • **Stok miktarı (`Inventory`):** Stok eşzamanlılığı ve rezervasyon ayrı bir sorumluluktur; ürün vitrin bilgisiyle aynı transaction'a girmemelidir.<br>• **Kullanıcı sepeti (`Basket`):** Geçici oturum/sepet verisi katalog domain'inin parçası değildir.<br>• **Sipariş durumu (`Order`):** Bir ürünün kataloğu, onu kimin ne zaman sipariş ettiğinden bağımsızdır.<br>• **Kullanıcı rolleri (`Identity`):** Kimlik ve yetkilendirme merkezi altyapı/Identity sorumluluğudur. |
| **Dış İletişim** | • **Gelen (Sync HTTP):** İstemcilerin ürün/kategori listeleme istekleri; checkout sırasında `Order` tarafından gelen fiyat/aktiflik doğrulama çağrıları.<br>• **Giden (Sync HTTP):** Yok.<br>• **Ürettiği Event (Async):** `ProductUpdated` (cache invalidation için).<br>• **Dinlediği Event:** Yok. |
| **Context Map İlişkisi** | **Upstream (Sağlayıcı):** `Order` servisi fiyat doğrulama için `Catalog`'a bağımlıdır (**Downstream**). `Catalog` diğer servislerin varlığını bilmez; bağımlılık tek yönlüdür. |

---

## 2. Basket Bounded Context

| Başlık | Tanım |
|---|---|
| **Ana Sorumluluk** | Kullanıcının geçici alışveriş sepetini yönetmek (ekle, güncelle, sil, temizle) ve belirlenen `TTL` süresi sonunda kullanılmayan sepeti otomatik düşürmek. |
| **Sahip Olduğu Veri** | `Basket` (`UserId`, `UpdatedAt`, Redis `TTL`), `BasketItem` (`ProductId`, `Quantity`). *(Redis: `basket:{userId}`)* |
| **Kapsam Dışı (Bilmemesi Gerekenler)** | • **Ürün fiyatı, adı ve açıklaması (`Catalog`):** Sepette fiyat tutulursa katalog güncellendiğinde eski/yanlış fiyat riski doğar; fiyat checkout anında `Catalog`'dan doğrulanır.<br>• **Stok miktarı ve rezervasyon (`Inventory`):** Sepete eklemek stok kilitlemez; aksi halde sepeti terk eden kullanıcılar stoğu bloke eder.<br>• **Sipariş yaşam döngüsü (`Order`):** Sepet geçici bir taslaktır; kalıcı sipariş kuralları `Order`'a aittir.<br>• **Kullanıcı kimlik/rol detayları (`Identity`):** Yalnızca authenticated context'ten gelen `UserId` yeterlidir. |
| **Dış İletişim** | • **Gelen (Sync HTTP):** İstemciden gelen sepet CRUD istekleri; checkout sırasında `Order` servisinden gelen sepeti okuma ve temizleme istekleri.<br>• **Giden (Sync HTTP):** Yok *(opsiyonel olarak sepet ekranında güncel fiyat göstermek gerekirse ileride `Catalog`'dan salt-okunur çekilebilir, Redis'e yazılmaz)*.<br>• **Ürettiği / Dinlediği Event:** Yok *(fiyat ve stok kontrolü Redis'e yazılmaz; checkout anında doğrulanır)*. |
| **Context Map İlişkisi** | Checkout sırasında `Order` servisi sepet içeriğini `Basket`'ten okuduğu için `Basket` **Upstream (Sağlayıcı)**, `Order` **Downstream (Tüketici)** konumundadır. `Basket` başka hiçbir servisi tanımaz. |

---

## 3. Inventory Bounded Context

| Başlık | Tanım |
|---|---|
| **Ana Sorumluluk** | Ürün bazında stok miktarını yönetmek; sipariş süreçlerinde stok rezervasyonu yapmak, yetersiz stokta reddetmek ve iptal/süre dolumu durumlarında rezerve stoğu serbest bırakmak. |
| **Sahip Olduğu Veri** | `InventoryItem` (`ProductId`, `AvailableQuantity`, `ReservedQuantity`, `Version`), `StockReservation` (`Id`, `OrderId`, `ProductId`, `Quantity`, `Status`, `ExpiresAt`, `CreatedAt`). *(PostgreSQL — eşzamanlılık için optimistic locking)* |
| **Kapsam Dışı (Bilmemesi Gerekenler)** | • **Ürün adı, fiyatı ve kategorisi (`Catalog`):** Stok yönetimi için yalnızca `ProductId` yeterlidir; vitrin veya kategori değişiklikleri stok tablolarını etkilememelidir.<br>• **Kullanıcı sepeti (`Basket`):** Stok yalnızca kesinleşen checkout sonrasında sipariş (`OrderId`) için rezerve edilir, sepet için değil.<br>• **Sipariş tutarı ve müşteri bilgisi (`Order`):** Rezervasyon sadece hangi üründen kaç adet ayrılacağını bilir; siparişin finansal veya müşteri detaylarını bilmez.<br>• **Kullanıcı kimlik/rolleri (`Identity`):** Kimlik doğrulama ve rol kontrolü gateway/API katmanında çözülür. |
| **Dış İletişim** | • **Gelen (Sync HTTP):** İstemci/Admin'den gelen stok görüntüleme ve stok ekleme/güncelleme istekleri.<br>• **Giden (Sync HTTP):** Yok.<br>• **Ürettiği Event (Async):** `StockReserved`, `StockReservationFailed`.<br>• **Dinlediği Event (Async):** `OrderCreated` (stok rezerve etmek için), `OrderCancelled` (rezerve stoğu serbest bırakmak için). |
| **Context Map İlişkisi** | `Catalog`, `Basket` ve `Identity`'den bağımsızdır. `Order` ile RabbitMQ üzerinden asenkron event-driven iş birliği yapar (`OrderCreated` / `OrderCancelled` dinler; `StockReserved` / `StockReservationFailed` üretir). |

---

## 4. Order Bounded Context

| Başlık | Tanım |
|---|---|
| **Ana Sorumluluk** | Checkout sürecini koordine etmek, sipariş oluşturmak, sipariş kalemlerini fiyat/ad snapshot'ı ile saklamak ve sipariş yaşam döngüsünü (`Pending → Confirmed / Cancelled → Preparing → Shipped → Delivered`) domain kurallarına göre yönetmek. |
| **Sahip Olduğu Veri** | `Order` (`Id`, `CustomerId`, `Status`, `TotalPrice`, `CreatedAt`), `OrderItem` (`Id`, `OrderId`, `ProductId`, `ProductName`, `UnitPrice`, `Quantity`). *(PostgreSQL — Aşama 5'te `OutboxMessage` eklenir)* |
| **Kapsam Dışı (Bilmemesi Gerekenler)** | • **Canlı stok ve rezervasyon kilitleri (`Inventory`):** Stok miktarını kendisi yönetmez; yalnızca rezervasyon sonucunu event ile alır.<br>• **Güncel katalog yönetimi (`Catalog`):** Ürün açıklaması, kategori veya sipariş sonrası fiyat değişimleri eski siparişleri etkilemez.<br>• **Sepet iç yaşam döngüsü (`Basket`):** Geçici sepet düzenlemeleri ve TTL `Order`'ın işi değildir.<br>• **Kimlik/rol yönetimi (`Identity`) & Bildirim kanalı (`Notification`):** Yalnızca `CustomerId` alır; WebSocket/SignalR detaylarını bilmez. |
| **Dış İletişim** | • **Gelen (Sync HTTP):** İstemci/Admin'den gelen checkout, sipariş listeleme, detay, iptal ve durum ilerletme istekleri.<br>• **Giden (Sync HTTP):** Checkout sırasında sepeti okumak/temizlemek için `Basket`'e, güncel fiyat/aktiflik doğrulamak için `Catalog`'a yapılan istekler.<br>• **Ürettiği Event (Async):** `OrderCreated`, `OrderConfirmed`, `OrderCancelled`, `OrderShipped`.<br>• **Dinlediği Event (Async):** `StockReserved` (siparişi `Confirmed` yapar), `StockReservationFailed` (siparişi `Cancelled` yapar). |
| **Context Map İlişkisi** | Checkout anında `Basket` ve `Catalog`'a **Downstream (tüketici)** olarak bağımlıdır (Sync HTTP). `Inventory` ile RabbitMQ üzerinden asenkron iş birliği yapar. `Notification` ise `Order` event'lerini dinlediği için `Order`'a **Downstream** konumundadır. |

---

## 5. Notification Bounded Context

| Başlık | Tanım |
|---|---|
| **Ana Sorumluluk** | Sipariş yaşam döngüsü event'lerini dinleyip ilgili kullanıcıya SignalR üzerinden gerçek zamanlı bildirim iletmek ve `user:{userId}` bağlantı gruplarını yönetmek. |
| **Sahip Olduğu Veri** | İlk MVP'de kalıcı veritabanı yoktur *(yalnızca aktif SignalR bağlantı/grup eşleşmeleri bellekte tutulur; ileride ihtiyaç olursa `Notifications` geçmiş tablosu eklenebilir)*. |
| **Kapsam Dışı (Bilmemesi Gerekenler)** | • **Siparişin kalıcı durumu ve iş kuralları (`Order`):** Bildirimler yalnızca anlık bilgilendirme içindir; siparişin gerçek kaynağı `Order`'dır.<br>• **Ürün, sepet ve stok bilgileri (`Catalog`, `Basket`, `Inventory`):** Yalnızca event payload'ındaki `OrderId`, `CustomerId` ve yeni durum bilgisini kullanır.<br>• **Kimlik ve parola yönetimi (`Identity`):** Yalnızca JWT ile doğrulanmış `UserId` claim'ini kullanır. |
| **Dış İletişim** | • **Gelen (Sync HTTP / SignalR):** İstemcilerin JWT doğrulamalı SignalR Hub WebSocket bağlantıları.<br>• **Giden (Sync HTTP / SignalR Push):** Bağlı istemcinin `user:{userId}` grubuna anlık bildirim gönderimi.<br>• **Ürettiği Event (Async):** Yok.<br>• **Dinlediği Event (Async):** `OrderConfirmed`, `OrderCancelled`, `OrderShipped`. |
| **Context Map İlişkisi** | `Order` servisinin **Downstream (tüketici)** konumundadır. RabbitMQ üzerinden tek yönlü event dinler; hiçbir servisi senkron çağırmaz ve sipariş durumunu değiştirmez. |

---

## 6. Identity Bounded Context

| Başlık | Tanım |
|---|---|
| **Ana Sorumluluk** | Kullanıcı kaydı, kimlik doğrulama (login), JWT access token / refresh token üretimi ve rol tabanlı yetkilendirme (`Customer`, `Admin`) yönetimi. |
| **Sahip Olduğu Veri** | `User` (`Id`, `Email`, `PasswordHash`, `FullName`, `CreatedAt`), `Role` (`Customer`, `Admin`), `RefreshToken`. *(PostgreSQL — ASP.NET Core Identity)* |
| **Kapsam Dışı (Bilmemesi Gerekenler)** | • **E-ticaret iş verileri (`Catalog`, `Basket`, `Inventory`, `Order`, `Notification`):** Sepet, sipariş geçmişi, stok veya bildirim verileri Identity veritabanında tutulmaz. |
| **Dış İletişim** | • **Gelen (Sync HTTP):** İstemciden gelen `register`, `login`, `refresh-token` istekleri.<br>• **Giden (Sync HTTP):** Yok.<br>• **Ürettiği / Dinlediği Event (Async):** İlk MVP'de yok. |
| **Context Map İlişkisi** | Tüm sistemin **Upstream (kimlik sağlayıcı)** çekirdeğidir. Diğer servisler `Identity`'ye doğrudan HTTP/DB çağrısı yapmaz; yalnızca `Identity`'nin imzaladığı JWT token'daki `UserId` ve `Role` claim'lerini doğrular. |

---

## 7. Genel Context Map Özeti

```text
[Identity] --(JWT Claims, doğrudan çağrı yok)--> [Gateway / Tüm Servisler]

[Order] ──(Sync HTTP: Sepet Oku / Temizle)──────────▶ [Basket]
[Order] ──(Sync HTTP: Fiyat & Aktiflik Doğrula)─────▶ [Catalog]
[Order] ══(Async RabbitMQ: OrderCreated / Cancelled)═▶ [Inventory]
[Inventory] ══(Async RabbitMQ: StockReserved / Failed)▶ [Order]
[Order] ══(Async RabbitMQ: Confirmed / Cancelled / Shipped)▶ [Notification]
```
