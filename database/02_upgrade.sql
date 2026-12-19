-- Öğrenci katkısı: 01_schema.sql üzerine, yeni özelliklerin gerektirdiği tablo, sütun ve izinler.
-- 01_schema.sql'den SONRA, Supabase SQL Editor'da postgres rolüyle çalıştırın.
-- Tekrar çalıştırılabilir; mevcut kayıtları silmez.
BEGIN;

-- 1) Salon, eğitmen ve ders türü CRUD izinleri
GRANT INSERT, UPDATE, DELETE ON studio.rooms, studio.trainers, studio.lesson_types TO studio_backend;
GRANT USAGE, SELECT ON SEQUENCE studio.rooms_id_seq, studio.trainers_id_seq, studio.lesson_types_id_seq TO studio_backend;
-- Silmeden önceki "bağlı oturum var mı?" kontrolü ve yabancı anahtar denetimi için.
CREATE INDEX IF NOT EXISTS sessions_room_idx ON studio.sessions(room_id);
CREATE INDEX IF NOT EXISTS sessions_trainer_idx ON studio.sessions(trainer_id);
CREATE INDEX IF NOT EXISTS sessions_lesson_type_idx ON studio.sessions(lesson_type_id);

-- 2) Üye silme izinleri
GRANT DELETE ON studio.members, studio.membership_dues TO studio_backend;

COMMIT;
