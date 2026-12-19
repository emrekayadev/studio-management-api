// Çalışan API'yi uçtan uca dener. Kullanım: node scripts/test-api.mjs [http://localhost:5050]
// Eklediği bütün kayıtları sonunda siler; mevcut verilere dokunmaz, Supabase üzerinde de çalıştırılabilir.
import assert from 'node:assert/strict';

const base = (process.argv[2] || 'http://localhost:5050').replace(/\/$/, '');
const tag = `Test ${Date.now()}`;
let passed = 0;

async function call(method, path, body, expected = 200) {
  const response = await fetch(`${base}/api/${path}`, {
    method,
    headers: body === undefined ? {} : { 'Content-Type': 'application/json' },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const text = await response.text();
  assert.equal(response.status, expected, `${method} ${path} → ${response.status}: ${text}`);
  return text ? JSON.parse(text) : null;
}
// Son eklenen ilk silinir; böylece bağlı kayıtlar ana kayıtlardan önce kalkar.
const cleanup = [];
const later = (path) => cleanup.unshift(path);
async function check(name, run) {
  await run();
  passed++;
  console.log(`✓ ${name}`);
}

try {
  let room, otherRoom, lesson, trainer, second, third, session;
  const body = () => ({ date: '2099-03-04', time: '17.00', lessonTypeId: lesson.id, roomId: room.id, trainerId: trainer.id, capacity: 1 });

  await check('Sınıf, ders türü ve eğitmen: ekle, güncelle', async () => {
    room = await call('POST', 'rooms/createRoom', { name: `${tag} Ring` }, 201);
    later(`rooms/deleteRoom/${room.id}`);
    otherRoom = await call('POST', 'rooms/createRoom', { name: `${tag} Yedek` }, 201);
    later(`rooms/deleteRoom/${otherRoom.id}`);
    lesson = await call('POST', 'lesson-types/createLessonType', { name: `${tag} Ders` }, 201);
    later(`lesson-types/deleteLessonType/${lesson.id}`);
    trainer = await call('POST', 'trainers/createTrainer', { name: `${tag} Koç`, hourlyFee: 500.5 }, 201);
    later(`trainers/deleteTrainer/${trainer.id}`);
    assert.equal((await call('PUT', `rooms/updateRoom/${room.id}`, { name: `  ${tag} Ring 1 ` })).name, `${tag} Ring 1`);
    assert.equal((await call('PUT', `trainers/updateTrainer/${trainer.id}`, { name: `${tag} Koç`, hourlyFee: 800 })).hourlyFee, 800);
    assert.equal((await call('PUT', `trainers/updateTrainerFee/${trainer.id}`, { hourlyFee: 750 })).hourlyFee, 750);
    assert.equal((await call('PUT', `lesson-types/updateLessonType/${lesson.id}`, { name: `${tag} Ders 2` })).name, `${tag} Ders 2`);
  });

  await check('Geçersiz giriş 400, aynı adlı sınıf 409, olmayan kayıt 404', async () => {
    const empty = await call('POST', 'members/createMember', { name: '   ' }, 400);
    assert.ok(Object.values(empty.errors).flat().length > 0);
    await call('POST', 'rooms/createRoom', { name: '' }, 400);
    await call('POST', 'trainers/createTrainer', { name: 'Koç', hourlyFee: -1 }, 400);
    await call('POST', 'trainers/createTrainer', { name: 'Koç' }, 400);
    await call('POST', 'rooms/createRoom', { name: `${tag} Ring 1`.toLocaleUpperCase('tr-TR') }, 409);
    await call('DELETE', 'rooms/deleteRoom/2147483647', undefined, 404);
    await call('DELETE', 'members/deleteMember/2147483647', undefined, 404);
    await call('GET', 'reports/getRevenueReport?range=year', undefined, 400);
    await call('GET', 'dues/getDues?period=2026-13', undefined, 400);
  });

  await check('Aynı adlı iki üyeden yalnızca seçilen silinir', async () => {
    const first = await call('POST', 'members/createMember', { name: `${tag} Üye` }, 201);
    second = await call('POST', 'members/createMember', { name: `${tag} Üye` }, 201);
    later(`members/deleteMember/${second.id}`);
    await call('DELETE', `members/deleteMember/${first.id}`, undefined, 204);
    const same = (await call('GET', 'members/getMembers')).filter((x) => x.name === `${tag} Üye`);
    assert.deepEqual(same.map((x) => x.id), [second.id]);
    await call('GET', `members/getMemberById/${first.id}`, undefined, 404);
    third = await call('POST', 'members/createMember', { name: `${tag} Yedek Üye` }, 201);
    later(`members/deleteMember/${third.id}`);
  });

  await check('Oturum: ekle, güncelle, filtrele; sınıf ve eğitmen çakışması 409', async () => {
    session = await call('POST', 'sessions/createSession', body(), 201);
    later(`sessions/deleteSession/${session.id}`);
    await call('POST', 'sessions/createSession', { ...body(), time: '17.30' }, 409);
    await call('POST', 'sessions/createSession', { ...body(), roomId: otherRoom.id }, 409);
    await call('POST', 'sessions/createSession', { ...body(), time: '25.00' }, 400);
    await call('POST', 'sessions/createSession', { ...body(), roomId: 2147483647 }, 400);
    assert.equal((await call('PUT', `sessions/updateSession/${session.id}`, { ...body(), time: '18.00' })).time, '18.00');
    const week = await call('GET', 'sessions/getSessions?startDate=2099-03-02&endDate=2099-03-08');
    assert.ok(week.some((x) => x.id === session.id));
    assert.equal((await call('GET', `sessions/getSessions?date=2099-03-05&roomId=${room.id}`)).length, 0);
  });

  await check('Oturumu olan sınıf, eğitmen ve ders türü silinemez (409 ve neden)', async () => {
    const error = await call('DELETE', `rooms/deleteRoom/${room.id}`, undefined, 409);
    assert.match(error.detail, /1 oturum var/);
    await call('DELETE', `trainers/deleteTrainer/${trainer.id}`, undefined, 409);
    await call('DELETE', `lesson-types/deleteLessonType/${lesson.id}`, undefined, 409);
    assert.ok((await call('GET', 'rooms/getRooms')).some((x) => x.id === room.id));
  });

  await check('Oturum başka sınıfa taşınınca eski sınıf silinebilir', async () => {
    await call('PUT', `sessions/updateSession/${session.id}`, { ...body(), roomId: otherRoom.id });
    await call('DELETE', `rooms/deleteRoom/${otherRoom.id}`, undefined, 409);
    await call('PUT', `sessions/updateSession/${session.id}`, body());
    await call('DELETE', `rooms/deleteRoom/${otherRoom.id}`, undefined, 204);
  });

  await check('Üye–oturum kaydı: kontenjan, bekleme listesi, yanlış kaydı kaldırma', async () => {
    const path = `sessions/addSessionMember/${session.id}`;
    await call('POST', path, { memberId: second.id });
    const full = await call('POST', path, { memberId: third.id });
    assert.deepEqual(full.members.map((x) => [x.memberId, x.isWaiting]), [[second.id, false], [third.id, true]]);
    await call('POST', path, { memberId: second.id }, 409);
    assert.equal((await call('GET', `members/getMemberSessions/${third.id}`))[0].isWaiting, true);
    const detail = await call('GET', `sessions/getSessionById/${session.id}`);
    assert.deepEqual([detail.registered, detail.waiting], [1, 1]);
    const after = await call('DELETE', `sessions/removeSessionMember/${session.id}/${second.id}`);
    assert.deepEqual(after.members.map((x) => [x.memberId, x.isWaiting]), [[third.id, false]]);
    await call('DELETE', `sessions/removeSessionMember/${session.id}/${second.id}`, undefined, 404);
    await call('GET', `members/getMemberById/${second.id}`);
    await call('GET', `sessions/getSessionById/${session.id}`);
  });

  await check('Ders türü seçimi oturum kaydından bağımsızdır', async () => {
    const saved = await call('PUT', `members/updateMemberLessons/${second.id}`, { lessonTypeIds: [lesson.id] });
    assert.equal(saved.lessons.length, 1);
    await call('PUT', `members/updateMemberLessons/${second.id}`, { lessonTypeIds: [] });
  });

  await check('Ön koşul: temel dersi almayan üye ileri derse kaydedilemez', async () => {
    const advanced = await call('POST', 'lesson-types/createLessonType', { name: `${tag} İleri`, prerequisiteId: lesson.id }, 201);
    later(`lesson-types/deleteLessonType/${advanced.id}`);
    assert.equal(advanced.prerequisite, `${tag} Ders 2`);
    // Temel ders ileri dersi beklerse döngü oluşur; olmayan ders de ön koşul seçilemez.
    await call('PUT', `lesson-types/updateLessonType/${lesson.id}`, { name: `${tag} Ders 2`, prerequisiteId: advanced.id }, 400);
    await call('PUT', `lesson-types/updateLessonType/${lesson.id}`, { name: `${tag} Ders 2`, prerequisiteId: 2147483647 }, 400);
    const next = await call('POST', 'sessions/createSession', { ...body(), date: '2099-03-05', lessonTypeId: advanced.id, capacity: 5 }, 201);
    later(`sessions/deleteSession/${next.id}`);
    const earlier = await call('POST', 'sessions/createSession', { ...body(), date: '2099-03-03', lessonTypeId: advanced.id, capacity: 5 }, 201);
    later(`sessions/deleteSession/${earlier.id}`);
    const error = await call('POST', `sessions/addSessionMember/${next.id}`, { memberId: second.id }, 409);
    assert.match(error.detail, /önce .* dersini almalı/);
    // third 4 Mart'taki temel derse kayıtlı: 5 Mart'taki ileri derse girer, 3 Mart'takine giremez.
    await call('POST', `sessions/addSessionMember/${earlier.id}`, { memberId: third.id }, 409);
    await call('POST', `sessions/addSessionMember/${next.id}`, { memberId: third.id });
    // Temel derste beklemede kalan üye dersi almış sayılmaz.
    await call('POST', `sessions/addSessionMember/${session.id}`, { memberId: second.id });
    await call('POST', `sessions/addSessionMember/${next.id}`, { memberId: second.id }, 409);
    await call('DELETE', `sessions/deleteSession/${next.id}`, undefined, 204);
    await call('DELETE', `sessions/deleteSession/${earlier.id}`, undefined, 204);
  });

  await check('Rapor: 1.000 ödenmiş + 1.000 bekleyen aidatta tahsilat yalnızca 1.000 artar', async () => {
    const period = new Intl.DateTimeFormat('en-CA', { timeZone: 'Europe/Istanbul' }).format(new Date()).slice(0, 7);
    const report = (range) => call('GET', `reports/getRevenueReport?range=${range}`);
    const before = { week: await report('week'), month: await report('month') };
    const difference = async (range) => {
      const now = await report(range);
      assert.equal(now.daily.reduce((sum, x) => sum + x.amount, 0), now.collected);
      return [now.collected - before[range].collected, now.pending - before[range].pending];
    };
    later(`dues/deleteDue/${second.id}/${period}`);
    later(`dues/deleteDue/${third.id}/${period}`);
    await call('POST', 'dues/createDue', { memberId: second.id, period, amount: 1000, isPaid: true }, 201);
    await call('POST', 'dues/createDue', { memberId: third.id, period, amount: 1000, isPaid: false }, 201);
    await call('POST', 'dues/createDue', { memberId: third.id, period, amount: 5, isPaid: false }, 409);
    assert.deepEqual(await difference('week'), [1000, 1000]);
    assert.deepEqual(await difference('month'), [1000, 1000]);
    await call('PUT', `dues/updateDueStatus/${third.id}/${period}`, { isPaid: true });
    assert.deepEqual(await difference('month'), [2000, 0]);
    await call('PUT', `dues/updateDueStatus/${third.id}/${period}`, { isPaid: false });
    assert.deepEqual(await difference('month'), [1000, 1000]);
    // Ödenmiş aidatı olan üye korunur; hatalı aidat silinince rapor da düzelir.
    await call('DELETE', `members/deleteMember/${second.id}`, undefined, 409);
    await call('DELETE', `dues/deleteDue/${second.id}/${period}`, undefined, 204);
    assert.deepEqual(await difference('month'), [0, 1000]);
  });

  await check('Oturum silinince üyeler kalır', async () => {
    await call('DELETE', `sessions/deleteSession/${session.id}`, undefined, 204);
    await call('GET', `members/getMemberById/${third.id}`);
    assert.deepEqual(await call('GET', `members/getMemberSessions/${third.id}`), []);
  });

  console.log(`\n${passed} senaryo geçti.`);
} finally {
  for (const path of cleanup) await fetch(`${base}/api/${path}`, { method: 'DELETE' }).catch(() => {});
}
