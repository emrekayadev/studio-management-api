// Çalışan API'yi uçtan uca dener. Kullanım: node scripts/test-api.mjs [http://localhost:5050]
// Yönetici hesabı gerekir: TEST_KULLANICI=ad TEST_SIFRE=sifre node scripts/test-api.mjs
// Boş bir Memory API'sinde hesap yoksa --kurulum ile geçici yönetici oluşturulur.
// Eklediği bütün kayıtları sonunda siler; mevcut verilere dokunmaz, Supabase üzerinde de çalıştırılabilir.
import assert from 'node:assert/strict';

const base = (process.argv.slice(2).find((x) => x.startsWith('http')) || 'http://localhost:5050').replace(/\/$/, '');
const tag = `Test ${Date.now()}`;
let passed = 0;
let token = '';

const auth = (value) => (value ? { Authorization: `Bearer ${value}` } : {});
async function call(method, path, body, expected = 200, as = token) {
  const response = await fetch(`${base}/api/${path}`, {
    method,
    headers: { ...auth(as), ...(body === undefined ? {} : { 'Content-Type': 'application/json' }) },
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

  await check('Giriş: hesapsız istek 401, yanlış şifre 401, doğru şifre token verir', async () => {
    const account = { username: process.env.TEST_KULLANICI, password: process.env.TEST_SIFRE };
    const status = await call('GET', 'auth/getSetupStatus', undefined, 200, '');
    if (status.needsSetup && process.argv.includes('--kurulum')) {
      Object.assign(account, { username: 'test.yonetici', password: `${tag} şifre` });
      await call('POST', 'auth/setup', { name: 'Test Yönetici', ...account }, 200, '');
      await call('POST', 'auth/setup', { name: 'İkinci', username: 'ikinci', password: 'uzun-sifre' }, 409, '');
    }
    assert.ok(account.username && account.password, 'TEST_KULLANICI ve TEST_SIFRE verin veya boş API için --kurulum kullanın.');
    for (const path of ['members/getMembers', 'reports/getRevenueReport', 'staff/getStaff', 'rooms/getRooms'])
      await call('GET', path, undefined, 401, '');
    await call('DELETE', 'members/deleteMember/1', undefined, 401, 'uydurma');
    await call('POST', 'auth/login', { username: 'olmayan.kisi', password: 'yanlis-sifre' }, 401, '');
    const login = await call('POST', 'auth/login', { ...account, username: account.username.toUpperCase() }, 200, '');
    assert.equal(login.staff.role, 'yonetici');
    assert.ok(!JSON.stringify(login).includes('Hash'));
    token = login.token;
  });

  await check('Personel günlük işleri yapar; yönetici işlerinde 403 alır', async () => {
    const request = { name: 'Test Personel', username: `t${Date.now()}`, role: 'personel', isActive: true };
    await call('POST', 'staff/createStaff', { ...request, password: 'kisa' }, 400);
    await call('POST', 'staff/createStaff', { ...request, role: 'patron', password: 'uzun-sifre-1' }, 400);
    const staff = await call('POST', 'staff/createStaff', { ...request, password: 'uzun-sifre-1' }, 201);
    later(`staff/deleteStaff/${staff.id}`);
    await call('POST', 'staff/createStaff', { ...request, password: 'uzun-sifre-1' }, 409);
    const login = (password, expected = 200) => call('POST', 'auth/login', { username: request.username, password }, expected, '');
    let mine = (await login('uzun-sifre-1')).token;
    await call('GET', 'members/getMembers', undefined, 200, mine);
    assert.ok((await call('GET', 'trainers/getTrainers', undefined, 200, mine)).every((x) => x.hourlyFee === null));
    await call('GET', 'reports/getRevenueReport', undefined, 403, mine);
    await call('GET', 'staff/getStaff', undefined, 403, mine);
    await call('POST', 'rooms/createRoom', { name: 'Olmaz' }, 403, mine);
    await call('DELETE', 'dues/deleteDue/1/2026-12', undefined, 403, mine);
    // Kendi şifresini değiştirince eski giriş kapanır.
    await call('PUT', 'auth/changePassword', { currentPassword: 'yanlis', newPassword: 'uzun-sifre-2' }, 400, mine);
    const changed = await call('PUT', 'auth/changePassword', { currentPassword: 'uzun-sifre-1', newPassword: 'uzun-sifre-2' }, 200, mine);
    await call('GET', 'members/getMembers', undefined, 401, mine);
    mine = changed.token;
    await call('POST', 'auth/logout', {}, 204, mine);
    await call('GET', 'members/getMembers', undefined, 401, mine);
    // Yönetici şifre yenileyebilir, hesabı kapatabilir; kapanan hesabın açık girişi de biter.
    await call('PUT', `staff/resetStaffPassword/${staff.id}`, { newPassword: 'uzun-sifre-3' }, 204);
    await login('uzun-sifre-2', 401);
    mine = (await login('uzun-sifre-3')).token;
    await call('PUT', `staff/updateStaff/${staff.id}`, { ...request, isActive: false });
    await call('GET', 'members/getMembers', undefined, 401, mine);
    await login('uzun-sifre-3', 401);
    await call('PUT', `staff/updateStaff/${staff.id}`, request);
    // Beş yanlış denemeden sonra doğru şifre de bir süre kabul edilmez.
    for (let i = 0; i < 5; i++) await login('yanlis-sifre', 401);
    assert.match((await login('uzun-sifre-3', 401)).detail, /Çok fazla/);
  });

  await check('Akademi yöneticisiz kalamaz', async () => {
    const managers = (await call('GET', 'staff/getStaff')).filter((x) => x.role === 'yonetici' && x.isActive);
    if (managers.length === 1) {
      const [only] = managers;
      await call('DELETE', `staff/deleteStaff/${only.id}`, undefined, 409);
      await call('PUT', `staff/updateStaff/${only.id}`, { ...only, role: 'personel' }, 409);
      await call('PUT', `staff/updateStaff/${only.id}`, { ...only, isActive: false }, 409);
    }
  });

  await check('Tanıtım sayfası girişsiz açılır, kişisel bilgi içermez', async () => {
    const program = await call('GET', 'public/getProgram', undefined, 200, '');
    assert.deepEqual(Object.keys(program), ['lessons', 'sessions']);
    for (const item of program.sessions) assert.deepEqual(Object.keys(item), ['date', 'time', 'lesson', 'room', 'hasSpace']);
  });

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
  for (const path of cleanup) await fetch(`${base}/api/${path}`, { method: 'DELETE', headers: auth(token) }).catch(() => {});
}
