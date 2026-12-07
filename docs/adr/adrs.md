# CommerceCore — Architecture Decision Records (ADR)

Bu doküman, CommerceCore mimarisinde alınan temel teknik kararları, değerlendirilen alternatifleri ve sonuçlarını (trade-off) kayıt altına alır.

---

## ADR-001: Microservices vs Modular Monolith

- **Tarih:** 2026-12-02
- **Durum:** Kabul Edildi

### Bağlam (Problem Nedir?)
CommerceCore platformunun servis sınırları, deploy modeli ve iletişim mimarisi belirlenmelidir. Sistemin hem gerçekçi backend mühendisliği problemlerini barındırması hem de geliştirilebilir kapsamda kalması gerekmektedir.

### Değerlendirilen Alternatifler
- **Seçenek A (Modular Monolith):** Tek bir deployable uygulama ve aynı process içinde çalışır (veritabanında modüller ayrı schemalar kullanabilir). Operasyonel maliyeti düşüktür; ancak tüm modüller birlikte deploy edilir ve ölçekleme uygulama bütününü kapsar.
- **Seçenek B (Microservices):** Her servis kendi sürecinde (process) ve kendi veritabanıyla çalışır; bağımsız ölçeklenebilir ve deploy edilebilir. Ancak ağ iletişimi ve operasyonel karmaşıklığı daha yüksektir.

### Karar ve Gerekçe
**Microservices** mimarisi seçilmiştir.
- Her iş alanının (Catalog, Basket, Inventory, Order, Notification, Identity) kendi sorumluluk ve ölçekleme sınırlarını koruması hedeflenmektedir.
- Platform; servis izolasyonu, veri sahipliği, event-driven iletişim, eventual consistency ve distributed tracing gibi dağıtık sistem gereksinimlerini gerçekçi sınırlar altında karşılamak üzere tasarlanmıştır.
- Fiziksel servis sınırları sayesinde yeni bir iş akışı veya servis eklendiğinde mevcut servislerin kod tabanı ve dağıtım yaşam döngüsü etkilenmez.

### Sonuçlar / Maliyetler (Trade-off'lar)
- Ağ gecikmesi, kısmi servis kesintileri ve distributed transaction yerine eventual consistency yönetilmesi gerekir.
- Docker Compose, Gateway (YARP), Outbox, Idempotency ve OpenTelemetry gibi ek altyapı bileşenlerine ihtiyaç doğar; bu karmaşıklığı yönetmek için servis sayısı MVP'de 6 ile sınırlandırılmıştır.

---

## ADR-002: Database per Service

- **Tarih:** 2026-12-02
- **Durum:** Kabul Edildi

### Bağlam (Problem Nedir?)
Mikroservislerin veriyi nerede ve nasıl saklayacağı, servisler arası veri erişiminin nasıl sınırlandırılacağı belirlenmelidir.

### Değerlendirilen Alternatifler
- **Seçenek A (Tek Paylaşımlı Veritabanı):** Tüm servisler aynı tabloları paylaşır. Kurulum basittir ancak şema değişiklikleri tüm servisleri kırar ve veri sahipliği kaybolur.
- **Seçenek B (Aynı Instance'ta Ayrı Schema):** Fiziksel sunucu tektir, servisler kendi schema'sını kullanır; ancak yanlışlıkla cross-schema join/erişim yapma riski sürer.
- **Seçenek C (Servis Başına Ayrı Veritabanı):** Her servis kendi veritabanının tek sahibidir ve ihtiyacına uygun teknolojiyi (PostgreSQL veya Redis) seçer.

### Karar ve Gerekçe
**Servis Başına Ayrı Veritabanı** seçilmiştir.
- Her servis kendi iş ihtiyacına en uygun veri deposunu seçebilir (`Catalog`, `Order`, `Inventory`, `Identity` için PostgreSQL; `Basket` ve cache için Redis).
- Bir servisin tablo şemasını değiştirmesi diğer servisleri bozmaz; domain sınırları fiziksel olarak da korunur.

### Sonuçlar / Maliyetler (Trade-off'lar)
- Servisler arası SQL `JOIN` ve tek bir ACID veritabanı transaction'ı mümkün değildir.
- Çapraz veri ihtiyaçları senkron HTTP API'ler (`Order → Catalog`) veya asenkron integration event'ler + snapshot (`OrderItem`, Outbox) ile çözülür.

---

## ADR-003: Synchronous (HTTP) vs Asynchronous (RabbitMQ) Communication

- **Tarih:** 2026-12-02
- **Durum:** Kabul Edildi

### Bağlam (Problem Nedir?)
Servisler arası iletişimin hangi senaryolarda anlık istek-cevap (HTTP), hangi senaryolarda mesaj kuyruğu (RabbitMQ) üzerinden yapılacağına karar verilmelidir.

### Değerlendirilen Alternatifler
- **Seçenek A (Tamamen Senkron HTTP):** Akış basittir ancak servisler birbirine zamansal olarak bağlanır (bir servis durursa zincirdeki tüm istekler çöker).
- **Seçenek B (Tamamen Asenkron Event):** Servisler tamamen gevşek bağlıdır; ancak kullanıcının anında görmesi gereken fiyat doğrulama ve sepet okuma gibi sorgularda gereksiz karmaşıklık yaratır.
- **Seçenek C (Hibrit — Uygun Yerde HTTP, Uygun Yerde RabbitMQ):** İstemciye hemen cevap gereken okuma/doğrulama adımlarında HTTP, arka plan iş süreçleri ve yan etkilerde RabbitMQ kullanılır.

### Karar ve Gerekçe
**Hibrit yaklaşım** seçilmiştir:
- **Senkron HTTP:** Checkout anında `Order → Basket` (sepet okuma/temizleme) ve `Order → Catalog` (ürün aktifliği ve güncel fiyat doğrulama) adımlarında kullanılır; çünkü sipariş oluşturulmadan önce doğru fiyatın anında doğrulanması şarttır.
- **Asenkron RabbitMQ:** `Order ↔ Inventory` (stok rezervasyonu ve iptal iadesi) ile `Order → Notification` (canlı bildirim) akışlarında kullanılır; böylece `Inventory` veya `Notification` geçici olarak yavaşlasa/kapansa bile `Order` sipariş kaydını alıp sistemi ayakta tutabilir.

### Sonuçlar / Maliyetler (Trade-off'lar)
- Asenkron adımlarda sipariş önce `Pending` durumunda oluşur; stok sonucuna göre sonradan `Confirmed` veya `Cancelled` olur (**Eventual Consistency**).
- Mesaj kaybı ve çift işleme riskine karşı Outbox Pattern, Idempotent Consumer, Retry ve Dead Letter Queue (DLQ) uygulanması gerekir.
