# Torun Akademi — Studio Management API

Torun Akademi, büyüklerimize telefon kullanmayı öğreten bir kurs. Bu .NET 10 Web API kursun üye, sınıf, eğitmen, ders programı, oturum kaydı, aidat ve rapor işlemlerini yürütür.

Yönergedeki “salon” bu projede **sınıf** olarak geçer; `Room`, `rooms` ve `/api/rooms/…` adları başlangıç projesindeki gibi kaldı.

 Yazılım Mimarisi ve BPR215 İnternet Programcılığı I dersleri için **Emre Kaya** tarafından hazırlandı. Arayüzü: [studio-management-starter](https://github.com/emrekayadev/studio-management-starter).

## Çalıştırma

Gereken: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```sh
dotnet restore --locked-mode
dotnet run --launch-profile http
```

API http://localhost:5050, Swagger http://localhost:5050/swagger adresindedir. Ayar yapılmazsa API **Memory** modunda açılır: örnek veriyle çalışır, kapanınca değişiklikler silinir. Kalıcı kayıt için Supabase'i bağlayın.

## Supabase bağlantısı

1. Supabase projesinde **SQL Editor**'ü açıp `database/` dosyalarını sırayla çalıştırın:
   1. `01_schema.sql`: tablolar, ilişkiler ve kısıtlı `studio_backend` rolü
   2. `02_upgrade.sql`: benim eklediğim tablo, sütun, dizin ve izinler
   3. `03_seed.sql`: Torun Akademi örnek verisi
2. Role parola verin (parolayı hiçbir dosyaya yazmayın):
   ```sql
   ALTER ROLE studio_backend PASSWORD 'kendi-parolanız';
   ```
3. Supabase'de **Connect → Session pooler** bölümünden host ve portu alın. **Database Settings → SSL** bölümünden sertifikayı indirin.
4. Bilgileri proje klasöründe user-secrets'e kaydedin. Bu bilgiler depoya girmez:
   ```sh
   dotnet user-secrets set "Storage:Provider" "Postgres"
   dotnet user-secrets set "ConnectionStrings:StudioDatabase" "Host=<host>;Port=<port>;Database=postgres;Username=studio_backend.<proje-ref>;Password=<parola>;SSL Mode=VerifyFull;Root Certificate=<sertifika-yolu>;Timeout=15"
   ```
5. API'yi yeniden başlatın. Bağlantı veya şema eksikse API açık bir hatayla durur; sessizce Memory moduna geçmez.

Kalıcılık kontrolü: Swagger'da üye ekleyin, Supabase **Table Editor → studio.members** tablosunda görün, API'yi kapatıp açın ve `getMembers` ile tekrar okuyun.

## Canlı yayın

Arayüz GitHub Pages'te, API Render'ın ücretsiz planında çalışır (GitHub Pages yalnızca hazır dosya sunar, .NET çalıştıramaz). API ayarı `render.yaml` dosyasındadır. Kurulumda iki gizli değer sorulur; ikisi de depoda tutulmaz:

- `ConnectionStrings__StudioDatabase`: Supabase bağlantı dizesi
- `Panel__Password`: panel parolası (en az 10 karakter)

Panelde kullanıcı hesabı olmadığı için canlı API her `/api` isteğinde bu ortak parolayı ister (`PanelAccess`, `X-Panel-Key` başlığı); yoksa **401** döner. Veritabanı seçili ve parola ayarlanmamışsa canlı API açılmaz. Swagger'da **Authorize** düğmesine parola girilerek istek gönderilebilir. Bilgisayarda parola ayarlanmaz ve sorulmaz.

Ücretsiz sunucu bir süre kullanılmayınca uyur; ilk istek bir dakikayı bulabilir.

## Mimari

```text
Controller (HTTP)  →  Service (iş kuralı)  →  IStudioRepository (veri)
                                               ├─ PostgresStudioRepository → Supabase
                                               └─ MockStudioRepository     → bellek
```

| Alan | Controller | Service |
|---|---|---|
| Üyeler | `MembersController` | `MemberService` |
| Sınıflar | `RoomsController` | `RoomService` |
| Eğitmenler, ücret | `TrainersController` | `TrainerService` |
| Ders türleri | `LessonTypesController` | `LessonTypeService` |
| Program | `SessionsController` | `SessionService` |
| Üye–oturum kaydı | `SessionsController` | `SessionRegistrationService` |
| Üyenin ders türleri | `MembersController` | `MemberLessonService` |
| Aidat | `DuesController`, `MembersController` | `MembershipFeeService` |
| Rapor | `ReportsController` | `ReportService` |

`ApiExceptionFilter` servis hatalarını HTTP yanıtına çevirir: geçersiz giriş **400**, eksik panel parolası **401**, olmayan kayıt **404**, mevcut kayıtla çakışma **409**, veritabanı hatası **503**.

## İş kuralları ve alınan kararlar

- **Ders ön koşulu:** üye ileri derse ancak ön koşul dersinin daha erken bir oturumunda kesin kaydı varsa eklenir (`SessionRegistrationService.EnsurePrerequisite`). Bekleme listesinde kalmış kayıt sayılmaz. Birbirini bekleyen dersler (döngü) reddedilir.
- **Sınıf, eğitmen ve ders türü**, bağlı kayıt varken silinmez. Servis 409 ve ne yapılacağını döndürür. Araya başka istek girerse yabancı anahtar silmeyi yine engeller.
- **Üye** kimliğine göre silinir. Ödenmiş aidatı varsa silinmez; yoksa geçmiş raporlar sessizce değişirdi.
- **Oturum** silinince katılımcı kayıtları da gider (`ON DELETE CASCADE`), üyeler kalır.
- Aynı sınıf veya eğitmen için bir saatten yakın iki oturum açılamaz.
- **Bekleme listesi saklanmaz**, kayıt sırasından hesaplanır. Biri çıkınca sıradaki kendiliğinden kesin kayda geçer.
- **Rapor toplamları SQL'de** `sum(...) FILTER (...)` ile tek sorguda hesaplanır. Satırlar API'ye taşınmaz; `paid_on` ve bekleyen dönem için dizin vardır.
  - Tahsilat: ödeme günü (`paid_on`) seçilen hafta/ay içinde olan ödenmiş aidatlar.
  - Bekleyen: aralığın bittiği aya kadarki bütün ödenmemiş aidatlar.
- Program listesinde ad ve sayılar liste başına birer kez okunur. Başlangıç kodu her oturum için ayrı sorgu gönderiyordu (N+1).

## Hazır gelenler ve benim eklediklerim

**Başlangıç projesinden** ([goncakoprulu/studio-management-api](https://github.com/goncakoprulu/studio-management-api), `ff08cbf`): katman yapısı, Memory/Postgres seçimi, `01_schema.sql`, üye ve oturum ekleme/düzenleme, ders türü seçimi, dönem aidatı, eğitmen ücreti, listeler.

**Değiştirdiklerim:** örnek veri Torun Akademi'ye uyarlandı, ad/para/dönem kuralları `InputRules`'ta toplandı, hata filtresine 409 eklendi, program sorguları azaltıldı.

**Eklediklerim:** ders ön koşulu; bütün silme işlemleri; sınıf, eğitmen ve ders türü ekleme/düzenleme; üye–oturum kaydı, kontenjan ve bekleme listesi; sınıf/eğitmen çakışma kontrolü; aidat takip uçları; haftalık ve aylık rapor; `02_upgrade.sql`; uçtan uca test; canlı yayın ayarı ve panel parolası.

Geliştirme sırasında yapay zekâ (Claude) desteği alındı.

## Test

API çalışırken (Node.js gerekir):

```sh
node scripts/test-api.mjs
```

Betik 11 senaryoyu dener ve eklediği kayıtları siler; Memory veya Postgres modunda çalışır.
