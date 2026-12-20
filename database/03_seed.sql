-- Torun Akademi için kurgusal örnek veri. 01_schema.sql ve 02_upgrade.sql sonrasında çalıştırın.
-- Tekrar çalıştırmak mevcut kayıtları güncellemez/silmez; tarihler ilk çalıştırma gününe göredir.
BEGIN;
INSERT INTO studio.rooms (id, name) VALUES (1, 'Papatya Sınıfı'), (2, 'Lale Sınıfı'), (3, 'Çınar Sınıfı') ON CONFLICT DO NOTHING;
INSERT INTO studio.trainers (id, name, hourly_fee) VALUES
    (1, 'Ece', 250), (2, 'Deniz', 300), (3, 'Mert', 250), (4, 'İpek', 300) ON CONFLICT DO NOTHING;
INSERT INTO studio.lesson_types (id, name, prerequisite_id) VALUES (1, 'Temel Telefon', NULL), (2, 'WhatsApp', 1),
    (3, 'Görüntülü Arama', 1), (4, 'e-Devlet', 1), (5, 'İnternette Güvenlik', NULL), (6, 'Fotoğraf Çekme', 1) ON CONFLICT DO NOTHING;
INSERT INTO studio.members (id, name, monthly_fee)
    SELECT n, name, 400 FROM unnest(ARRAY['Hatice Yılmaz','Mehmet Demir','Ayşe Kara','Hüseyin Aydın','Emine Şahin',
        'Mustafa Çelik','Fatma Arslan','İbrahim Koç','Zeliha Doğan','Osman Kurt','Şükran Polat','Halil Öztürk','Nermin Aksoy','Yusuf Güneş'])
    WITH ORDINALITY AS t(name, n) ON CONFLICT DO NOTHING;
INSERT INTO studio.enrollments (member_id, lesson_type_id)
    SELECT id, (id - 1) % 6 + 1 FROM generate_series(1, 14) AS id ON CONFLICT DO NOTHING;
INSERT INTO studio.sessions (id, session_date, start_time, lesson_type_id, room_id, trainer_id, capacity)
    SELECT id, (CURRENT_TIMESTAMP AT TIME ZONE 'Europe/Istanbul')::date + day_offset, start_time::time, lesson, room, trainer, capacity
    FROM (VALUES (1, -1, '10:00', 1, 1, 1, 10), (2, 0, '10:00', 2, 1, 1, 10), (3, 0, '11:30', 4, 2, 2, 2),
                 (4, 0, '14:00', 5, 3, 4, 10), (5, 1, '10:00', 1, 1, 3, 10), (6, 1, '14:00', 3, 2, 2, 10))
    AS t(id, day_offset, start_time, lesson, room, trainer, capacity) ON CONFLICT DO NOTHING;
-- İlk beş üye dünkü Temel Telefon dersini aldı; e-Devlet iki kişilik olduğu için beşinci üye beklemede.
INSERT INTO studio.session_registrations (id, session_id, member_id) VALUES
    (1, 1, 1), (2, 1, 2), (3, 1, 3), (4, 1, 4), (5, 1, 5), (6, 2, 1), (7, 2, 2), (8, 3, 3), (9, 3, 4), (10, 3, 5) ON CONFLICT DO NOTHING;
INSERT INTO studio.membership_dues (member_id, period, amount, is_paid, paid_on)
    SELECT member_id, to_char(today, 'YYYY-MM'), 400, paid, CASE WHEN paid THEN today END
    FROM (VALUES (1, true), (2, false), (3, true)) AS d(member_id, paid),
         (SELECT (CURRENT_TIMESTAMP AT TIME ZONE 'Europe/Istanbul')::date AS today) AS t ON CONFLICT DO NOTHING;

-- Açık kimliklerle eklenen örneklerden sonra yeni kayıtların kimlikleri çakışmasın.
DO $$
DECLARE t text;
BEGIN
    FOREACH t IN ARRAY ARRAY['rooms','trainers','lesson_types','sessions','members','session_registrations'] LOOP
        EXECUTE format('SELECT setval(%L, greatest((SELECT max(id) FROM studio.%I), (SELECT last_value FROM studio.%I)))',
            'studio.' || t || '_id_seq', t, t || '_id_seq');
    END LOOP;
END $$;
COMMIT;
