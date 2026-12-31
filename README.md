# Torun Akademi — Studio Management API

Torun Akademi, büyüklerimize telefon kullanmayı öğreten bir kurs. Bu .NET 10 Web API kursun üye, sınıf, eğitmen, ders programı, oturum kaydı, aidat ve rapor işlemlerini yürütür.

Yönergedeki “salon” bu projede **sınıf** olarak geçer; `Room`, `rooms` ve `/api/rooms/…` adları başlangıç projesindeki gibi kaldı.

BPR219 Yazılım Mimarisi ve BPR215 İnternet Programcılığı I dersleri için **Emre Kaya** tarafından hazırlandı. Arayüzü: [studio-management-starter](https://github.com/emrekayadev/studio-management-starter).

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
| Giriş, personel | `AuthController`, `StaffController` | `AuthService`, `StaffService` |
| Tanıtım sayfası | `PublicController` | `PublicProgramService` |

`ApiExceptionFilter` servis hatalarını HTTP yanıtına çevirir: geçersiz giriş **400**, giriş yapılmamış **401**, yetki yetersiz **403**, olmayan kayıt **404**, mevcut kayıtla çakışma **409**, veritabanı hatası **503**.

### Bir isteğin yolu

Örnek, üyeyi oturuma kaydetme: `POST /api/sessions/addSessionMember/{id}`

1. `Controllers/SessionsController.cs` → `AddMember`: isteği alır, servise verir.
2. `Services/SessionRegistrationService.cs` → `Add`, `EnsurePrerequisite`: kuralı uygular.
3. `Repositories/PostgresStudioRepository.cs` → `HasEarlierRegistration`: SQL ile sorar.
4. `studio.session_registrations`: kural tutarsa yeni satır yazılır; tutmazsa `ConflictException` → **409**.

## API uçları

Tamamı Swagger'da denenebilir. Hepsinin başında `/api` vardır.

| Alan | Okuma (GET) | Ekleme (POST) | Güncelleme (PUT) | Silme (DELETE) |
|---|---|---|---|---|
| `/members` | `getMembers`, `getMemberById/{id}` | `createMember` | `updateMember/{id}` | `deleteMember/{id}` |
| `/sessions` | `getSessions`, `getTodaySessions`, `getSessionById/{id}` | `createSession` | `updateSession/{id}` | `deleteSession/{id}` |
| `/sessions` (katılımcı) | `getSessionMembers/{id}` | `addSessionMember/{id}` | | `removeSessionMember/{id}/{memberId}` |
| `/rooms` | `getRooms`, `getRoomById/{id}` | `createRoom` | `updateRoom/{id}` | `deleteRoom/{id}` |
| `/trainers` | `getTrainers`, `getTrainerById/{id}`, `getTrainerFee/{id}` | `createTrainer` | `updateTrainer/{id}`, `updateTrainerFee/{id}` | `deleteTrainer/{id}` |
| `/lesson-types` | `getLessonTypes`, `getLessonTypeById/{id}` | `createLessonType` | `updateLessonType/{id}` | `deleteLessonType/{id}` |
| `/dues` | `getDues` | `createDue` | `updateDueStatus/{memberId}/{period}` | `deleteDue/{memberId}/{period}` |
| `/staff` | `getStaff` | `createStaff` | `updateStaff/{id}`, `resetStaffPassword/{id}` | `deleteStaff/{id}` |
| `/members` (ders, ücret) | `getMemberLessons/{id}`, `getMemberSessions/{id}`, `getMemberMonthlyFee/{id}`, `getMemberDue/{id}/{period}` | | `updateMemberLessons/{id}`, `updateMemberMonthlyFee/{id}`, `updateMemberDue/{id}/{period}` | |
| `/auth` | `getSetupStatus` | `setup`, `login`, `logout` | `changePassword` | |
| `/dashboard`, `/reports`, `/public` | `getDashboardSummary`, `getRevenueReport`, `getProgram` | | | |

`create…` uçları **201**, okuma ve güncelleme **200**, silme **204** döner. `addSessionMember` güncel katılımcı listesini **200** ile döndürür.

## Veritabanı

Supabase'de `studio` şemasında 10 tablo vardır.

| Tablo | İçerik | Bağlı olduğu tablo |
|---|---|---|
| `rooms`, `trainers`, `members` | sınıflar, eğitmenler, üyeler | |
| `lesson_types` | ders türleri | `lesson_types` (`prerequisite_id`, ön koşul) |
| `sessions` | oturumlar | `rooms`, `trainers`, `lesson_types` |
| `session_registrations` | oturum kayıtları | `sessions`, `members` |
| `enrollments` | üyenin seçtiği dersler | `members`, `lesson_types` |
| `membership_dues` | dönem aidatları | `members` |
| `staff`, `staff_tokens` | personel ve giriş anahtarları | `staff_tokens` → `staff` |

## Giriş ve yetkiler

| | Yönetici | Personel |
|---|---|---|
| Üyeler, program, oturum ve ders kayıtları, aidat takibi | ✓ | ✓ |
| Sınıf, eğitmen, ders türü düzenleme; ücretler; raporlar; aidat silme; personel | ✓ | |

- Girişsiz hiçbir uç çalışmaz (`Program.cs`, fallback policy). Açık uçlar `[AllowAnonymous]`, yönetici uçları `[Authorize(Roles = ...)]` ile işaretlidir.
- Şifreler saklanmaz; ASP.NET Core `PasswordHasher` özeti tutulur. Giriş anahtarı 12 saat geçerlidir ve tabloda SHA-256 özetiyle durur.
- Beş yanlış denemeden sonra hesap beş dakika kilitlenir.
- Hesap kapatılınca veya şifre yenilenince açık girişler hemen biter. Son yönetici silinemez veya yetkisi düşürülemez.
- Swagger'da denemek için `POST /api/auth/login` yanıtındaki `token` değerini **Authorize** alanına yapıştırın.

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

**Eklediklerim:** ders ön koşulu; bütün silme işlemleri; sınıf, eğitmen ve ders türü ekleme/düzenleme; üye–oturum kaydı, kontenjan ve bekleme listesi; sınıf/eğitmen çakışma kontrolü; aidat takip uçları; haftalık ve aylık rapor; `02_upgrade.sql`; uçtan uca test; çalışan hesapları, giriş ve yetkiler; tanıtım sayfası ucu.

Geliştirme sırasında yapay zekâ (Claude) desteği alındı.

## Test

API çalışırken (Node.js gerekir):

```sh
# Boş Memory API'sinde geçici yönetici oluşturur:
node scripts/test-api.mjs --kurulum
# Hesabı olan bir API'de:
TEST_KULLANICI=kullanici TEST_SIFRE=sifre node scripts/test-api.mjs
```

Betik 15 senaryoyu dener ve eklediği kayıtları siler; Memory veya Postgres modunda çalışır.
