// Chạy thử đầu-cuối với máy chủ đang chạy trên máy (npm run dev, cổng 8787) — giả vài người chơi qua WebSocket thật.
// Vé chạy thử "dev:<uid>" chỉ được nhận khi .dev.vars có DEV_AUTH=1.
//   node e2e/run.mjs [http://127.0.0.1:8787]
// Mất khoảng 1 phút (ghép nhanh phải chờ 30 s mới có bot, xác nhận 15 s).

const BASE = process.argv[2] ?? 'http://127.0.0.1:8787';
const WS = BASE.replace(/^http/, 'ws');
const run = Date.now().toString(36);
let failures = 0;

const log = (...a) => console.log(new Date().toISOString().slice(11, 19), ...a);
function check(ok, what) {
  if (ok) log('  ✔', what);
  else { failures++; log('  ✖', what); }
}

const qs = (uid, name) => `token=dev:${uid}&name=${encodeURIComponent(name)}&char=char_capy_ca`;

async function http(method, path, uid, name = uid) {
  const res = await fetch(`${BASE}${path}${path.includes('?') ? '&' : '?'}${uid ? qs(uid, name) : ''}`, { method });
  let body = null;
  try { body = await res.json(); } catch { /* không phải JSON */ }
  return { status: res.status, body };
}

/** Lập đội: mở phòng + vào luôn qua WS /v1/rooms/new (POST /v1/rooms của app cũ đã bỏ — rà lỗi 02/12 K24). Trả mã phòng. */
async function openRoom(client) {
  await client.open('/v1/rooms/new');
  const m = await client.wait(x => x.t === 'room', 3000, 'room');
  return m.room.code;
}

class Client {
  constructor(name, uid) {
    this.name = name;
    this.uid = uid;
    this.msgs = [];
    this.waiters = [];
  }

  open(path) {
    return new Promise((resolve, reject) => {
      this.msgs = [];
      this.ws = new WebSocket(`${WS}${path}?${qs(this.uid, this.name)}`);
      this.ws.onopen = () => resolve(this);
      this.ws.onerror = e => reject(new Error(`${this.name}: không kết nối được ${path}: ${e.message ?? e}`));
      this.ws.onmessage = ev => {
        const m = JSON.parse(ev.data);
        this.msgs.push(m);
        for (const w of [...this.waiters]) if (w.pred(m)) { this.waiters.splice(this.waiters.indexOf(w), 1); w.resolve(m); }
        this.onMessage?.(m);
      };
      this.ws.onclose = () => { this.closed = true; };
    });
  }

  send(o) { this.ws.send(JSON.stringify(o)); }
  close() { this.ws.close(); }

  /** Chờ tin thoả điều kiện (tính cả tin đã tới trước đó). */
  wait(pred, ms, what) {
    const old = this.msgs.find(pred);
    if (old) return Promise.resolve(old);
    return new Promise((resolve, reject) => {
      const w = { pred, resolve };
      this.waiters.push(w);
      setTimeout(() => {
        const i = this.waiters.indexOf(w);
        if (i >= 0) { this.waiters.splice(i, 1); reject(new Error(`${this.name}: hết ${ms} ms chờ ${what}`)); }
      }, ms);
    });
  }

  /** Trong ván: tới lượt mình (người quyết định) thì gửi lệnh đơn giản. */
  autoplay() {
    this.played = 0;
    this.onMessage = m => {
      const turn = m.t === 'ev' || m.t === 'state' ? m.turn : null;
      if (!turn || turn.by !== 'human' || turn.pending.player !== this.seat) return;
      const p = turn.pending;
      const cmd = p.kind === 'Bid' ? { kind: 'Pass' }
        : p.kind === 'ChooseOpponent' ? { kind: 'ChooseOpponent', target: p.options[0] }
        : p.kind === 'ChooseRelic' ? { kind: 'ChooseRelic', relic: p.options[0] }
        : p.kind === 'OfferBuy' ? { kind: 'OfferBuy', buy: false }
        : { kind: p.kind };
      // Giả người bấm sau nửa giây.
      setTimeout(() => { this.send({ t: 'cmd', cmd }); this.played++; }, 500);
    };
  }
}

async function scenarioBasics() {
  log('1. Cơ bản');
  const h = await http('GET', '/v1/health');
  check(h.status === 200 && h.body.ok, 'health');
  check((await http('GET', '/v1/me')).status === 401, 'không có vé → 401');
  const me = await http('GET', '/v1/me', `a_${run}`);
  check(me.status === 200 && me.body.uid === `a_${run}` && me.body.ban === null && me.body.matchId === null, '/v1/me với vé chạy thử');
}

async function scenarioRoomToMatch() {
  log('2. Phòng chờ → vào ván → chơi → nối lại → rời ván');
  const A = new Client('Chủ phòng', `a_${run}`);
  const B = new Client('Khách', `b_${run}`);
  const code = await openRoom(A);
  check(/^\d{6}$/.test(code ?? ''), `mở phòng, mã ${code}`);
  check((await A.wait(m => m.t === 'joined', 3000, 'joined')).result === 'Ok', 'chủ phòng vào phòng');
  await B.open(`/v1/rooms/${code}`);
  check((await B.wait(m => m.t === 'joined', 3000, 'joined')).result === 'Ok', 'khách vào bằng mã');
  const room = await A.wait(m => m.t === 'room' && m.room.players.length === 2, 3000, 'phòng 2 người');
  check(room.room.hostId === A.uid, 'chủ phòng đúng người');

  const C = new Client('Người thứ ba', `c_${run}`);
  await C.open(`/v1/rooms/${code}`);
  check((await C.wait(m => m.t === 'joined', 3000, 'joined')).result === 'Full', 'phòng 2 ghế đã đủ → Full');

  A.send({ t: 'chat', text: 'chào cả nhà' });
  const chat = await B.wait(m => m.t === 'chat', 3000, 'chat');
  check(chat.line.text === 'chào cả nhà' && chat.line.who === 'Chủ phòng', 'chat tới người khác');

  A.send({ t: 'start' });
  await new Promise(r => setTimeout(r, 500));
  check(!A.msgs.some(m => m.t === 'goMatch'), 'khách chưa sẵn sàng thì chưa xuất phát được');
  B.send({ t: 'ready', ready: true });
  await A.wait(m => m.t === 'room' && m.room.players[1]?.ready, 3000, 'khách sẵn sàng');
  A.send({ t: 'start' });
  const ga = await A.wait(m => m.t === 'goMatch', 5000, 'goMatch');
  const gb = await B.wait(m => m.t === 'goMatch', 5000, 'goMatch');
  check(ga.matchId === gb.matchId && ga.you === 0 && gb.you === 1, `cả phòng vào ván ${ga.matchId}`);
  const me = await http('GET', '/v1/me', A.uid);
  check(me.body.matchId === ga.matchId, '/v1/me ghi ván đang chơi');

  await A.open(`/v1/matches/${ga.matchId}`);
  await B.open(`/v1/matches/${ga.matchId}`);
  const sa = await A.wait(m => m.t === 'state', 5000, 'state');
  check(sa.you === 0 && sa.seats.length === 2 && sa.draw === null && sa.events.length === 0, 'state: đang chờ mọi người load xong');
  A.seat = 0; B.seat = 1;
  A.autoplay(); B.autoplay();

  // Chờ load: một người xong thì chưa bốc; đủ hai người thì mở bốc thẻ.
  A.send({ t: 'loaded' });
  await new Promise(r => setTimeout(r, 500));
  check(!A.msgs.some(m => m.t === 'draw'), 'mới một người load xong thì chưa bốc thẻ');
  B.send({ t: 'loaded' });
  const da = await A.wait(m => m.t === 'draw', 5000, 'draw');
  check(da.draw.cards === 2 && da.draw.numbers === null, 'đủ người load xong → mở bốc thẻ, chưa lộ số');

  // Bốc thẻ: A lấy thẻ 0; B bấm trùng bị từ chối, rồi lấy thẻ 1 → lật ngay.
  A.send({ t: 'pick', slot: 0 });
  await B.wait(m => m.t === 'drawPick' && m.seat === 0, 3000, 'A chọn thẻ');
  B.send({ t: 'pick', slot: 0 });
  const dup = await B.wait(m => m.t === 'reject', 3000, 'reject');
  check(dup.error === 'Thẻ này đã có người chọn.', `bấm trùng thẻ: "${dup.error}"`);
  B.msgs = B.msgs.filter(m => m.t !== 'reject');
  B.send({ t: 'pick', slot: 1 });
  const rv = await A.wait(m => m.t === 'drawReveal', 3000, 'drawReveal');
  check(rv.draw.numbers.length === 2 && rv.draw.numbers[rv.draw.picks[rv.draw.first]] === 1,
    `lật thẻ: ghế ${rv.draw.first} bốc số 1, đi đầu`);

  // Chờ vài lượt người thật tự gửi lệnh.
  const deadline = Date.now() + 40_000;
  while (A.played + B.played < 4 && Date.now() < deadline) await new Promise(r => setTimeout(r, 300));
  check(A.played + B.played >= 4, `người thật tự đánh ${A.played + B.played} lượt`);
  check(!A.msgs.some(m => m.t === 'reject') && !B.msgs.some(m => m.t === 'reject'), 'không lệnh nào bị từ chối');

  // Gửi lệnh khi chưa tới lượt → bị từ chối.
  B.send({ t: 'cmd', cmd: { kind: 'Roll' } });
  B.send({ t: 'cmd', cmd: { kind: 'Roll' } });
  const rej = await B.wait(m => m.t === 'reject', 5000, 'reject').catch(() => null);
  check(rej != null, `lệnh sai bị từ chối: "${rej?.error}"`);

  // Nối lại: B đóng rồi mở lại, nhận đủ sự kiện.
  const countA = A.msgs.filter(m => m.t === 'ev').reduce((n, m) => Math.max(n, m.from + m.events.length), sa.events.length);
  B.onMessage = null;
  B.close();
  await A.wait(m => m.t === 'presence' && m.seat === 1 && !m.online, 5000, 'B rớt mạng');
  check(true, 'người kia thấy B rớt mạng');
  await B.open(`/v1/matches/${ga.matchId}`);
  const sb = await B.wait(m => m.t === 'state', 5000, 'state');
  check(sb.events.length >= countA, `B vào lại nhận ${sb.events.length} sự kiện (A đã thấy ${countA})`);

  // Rời ván.
  A.onMessage = null;
  A.send({ t: 'leave' });
  await B.wait(m => m.t === 'presence' && m.seat === 0 && m.left, 5000, 'A rời');
  check(true, 'B thấy A rời ván');
  check((await http('GET', '/v1/me', A.uid)).body.matchId === null, 'rời ván thì không còn "ván đang chơi"');
  const resume = await http('GET', `/v1/matches/${ga.matchId}/resume`, B.uid);
  check(resume.status === 200 && resume.body.ended === false && resume.body.seats.length === 2, 'màn Vào lại: ván còn chạy');
  for (const c of [A, B, C]) c.close();
}

async function scenarioQuickMatch() {
  log('3. Ghép nhanh 2 người một mình → 30 s bot vào → xác nhận → vào ván');
  const Q = new Client('Ghép nhanh', `q_${run}`);
  await Q.open('/v1/mm');
  Q.send({ t: 'queue', size: 2 });
  const q = await Q.wait(m => m.t === 'queued', 3000, 'queued');
  check(q.tableSize === 2, 'vào hàng chờ bàn 2');
  const t0 = Date.now();
  const conf = await Q.wait(m => m.t === 'seats' && m.seats.phase === 'confirm', 40_000, 'đủ bàn');
  const waited = (Date.now() - t0) / 1000;
  check(waited >= 28 && waited <= 36, `bot vào sau ${waited.toFixed(1)} s`);
  check(conf.seats.seats[1] && !conf.seats.seats[1].isBot, `bot giấu kín: "${conf.seats.seats[1]?.name}", không nhãn bot`);
  Q.send({ t: 'ready' });
  const match = await Q.wait(m => m.t === 'match', 10_000, 'match');
  check(match.you === 0 && match.players.length === 2, `vào ván ${match.matchId}`);
  check((await http('GET', '/v1/me', Q.uid)).body.matchId === match.matchId, '/v1/me ghi ván đang chơi');
  Q.close();
  // Nối lại màn ghép bằng vé cũ (như máy rớt mạng lúc xác nhận): máy chủ gửi lại đúng tin 'match'.
  await Q.open('/v1/mm');
  Q.send({ t: 'join', ticketId: q.ticketId });
  const again = await Q.wait(m => m.t === 'match' || m.t === 'error', 3000, 'match gửi lại');
  check(JSON.stringify(again) === JSON.stringify(match), 'join vé đã mở ván: nhận lại đúng tin match');
  Q.send({ t: 'join', ticketId: 't_khongcove0000' });
  const bad = await Q.wait(m => m.t === 'error', 3000, 'error');
  check(bad.code === 'ticket', 'join vé không có: lỗi ticket');
  Q.close();
  await Q.open(`/v1/matches/${match.matchId}`);
  const st = await Q.wait(m => m.t === 'state', 5000, 'state');
  check(st.seats[1].human === false, 'ghế kia do máy chủ đánh');
  Q.send({ t: 'loaded' });
  const draw = await Q.wait(m => m.t === 'draw', 5000, 'draw');
  check(draw.draw.deadline - draw.serverTime === 6500, `hạn chót bốc thẻ = 'draw' + 1,5 s đệm + 5 s (${draw.draw.deadline - draw.serverTime} ms)`);
  // Máy chọn ở 0,5–2,5 s sau đệm 1,5 s.
  const botPick = await Q.wait(m => m.t === 'drawPick' && m.seat === 1, 6000, 'bot chọn thẻ');
  check(botPick != null, 'bot giấu kín tự chọn thẻ');
  Q.send({ t: 'leave' });
  Q.close();
}

async function scenarioBan() {
  log('4. Không bấm Sẵn sàng → bị khoá 5 phút → ghép lại bị chặn');
  const D = new Client('Hay từ chối', `d_${run}`);
  await D.open('/v1/mm');
  D.send({ t: 'queue', size: 3 });
  const ex = await D.wait(m => m.t === 'expelled', 60_000, 'expelled');
  check(ex.reason === 'SelfNotReady' && ex.ban?.level === 1, `bị đuổi, khoá mức ${ex.ban?.level}`);
  const left = (ex.ban.until - Date.now()) / 60_000;
  check(left > 4.9 && left <= 5, `khoá còn ${left.toFixed(2)} phút`);
  check((await http('GET', '/v1/me', D.uid)).body.ban?.level === 1, '/v1/me báo đang bị khoá');
  // Nối lại bằng vé cũ (như máy rớt mạng lúc xác nhận): máy chủ gửi lại đúng tin 'expelled' kèm khoá.
  const dq = D.msgs.find(m => m.t === 'queued');
  D.msgs = [];
  D.send({ t: 'join', ticketId: dq.ticketId });
  const exAgain = await D.wait(m => m.t === 'expelled' || m.t === 'error', 3000, 'expelled gửi lại');
  check(JSON.stringify(exAgain) === JSON.stringify(ex), 'join vé đã bị loại: nhận lại đúng tin expelled');
  D.send({ t: 'queue', size: 2 });
  const b = await D.wait(m => m.t === 'banned', 3000, 'banned');
  check(b.ban.level === 1, 'đang khoá thì không vào hàng chờ được');
  D.close();
}

async function scenarioRoomHold() {
  log('6. Phòng chờ giữ ghế khi rớt mạng; HUỶ GHÉP kèm by; rời phòng lúc đã XUẤT PHÁT → huỷ ghép cả nhóm');
  const pause = ms => new Promise(r => setTimeout(r, ms));
  const A = new Client('Chủ phòng 2', `ra_${run}`);
  const B = new Client('Khách 2', `rb_${run}`);
  const code = await openRoom(A);
  await A.wait(m => m.t === 'joined', 3000, 'joined');
  A.send({ t: 'seats', count: 3 });
  await A.wait(m => m.t === 'room' && m.room.seatCount === 3, 3000, 'phòng 3 ghế');
  await B.open(`/v1/rooms/${code}`);
  await B.wait(m => m.t === 'room' && m.room.players.length === 2, 3000, 'phòng 2 người');
  B.send({ t: 'ready', ready: true });
  await A.wait(m => m.t === 'room' && m.room.players[1]?.ready, 3000, 'khách sẵn sàng');

  // Khách rớt mạng: giữ ghế, online = false, bị bỏ sẵn sàng → chưa xuất phát được.
  A.msgs = [];
  B.close();
  const off = await A.wait(m => m.t === 'room' && m.room.players[1]?.online === false, 5000, 'khách rớt mạng');
  check(off.room.players.length === 2 && off.room.players[1].id === B.uid && !off.room.players[1].ready,
    'khách rớt mạng: vẫn giữ ghế, online = false, bỏ sẵn sàng');
  A.send({ t: 'start' });
  await pause(500);
  check(!A.msgs.some(m => m.t === 'goMatchmaking'), 'khách rớt mạng thì chưa xuất phát được');
  await B.open(`/v1/rooms/${code}`);
  check((await B.wait(m => m.t === 'joined', 3000, 'joined')).result === 'Ok', 'nối lại bằng mã: Ok');
  const on = await A.wait(m => m.t === 'room' && m.room.players[1]?.online === true, 3000, 'khách nối lại');
  check(on.room.players[1].id === B.uid, 'nối lại đúng ghế cũ, cả phòng thấy online = true');

  // HUỶ GHÉP trong nhóm: cả nhóm nhận cancelled kèm by = người bấm, phòng mở lại.
  B.send({ t: 'ready', ready: true });
  await A.wait(m => m.t === 'room' && m.room.players[1]?.ready, 3000, 'khách sẵn sàng');
  A.send({ t: 'start' });
  const go = await A.wait(m => m.t === 'goMatchmaking', 5000, 'goMatchmaking');
  await B.wait(m => m.t === 'goMatchmaking', 3000, 'goMatchmaking');
  const AM = new Client(A.name, A.uid);
  const BM = new Client(B.name, B.uid);
  await AM.open('/v1/mm');
  await BM.open('/v1/mm');
  AM.send({ t: 'join', ticketId: go.ticketId });
  BM.send({ t: 'join', ticketId: go.ticketId });
  await AM.wait(m => m.t === 'seats', 3000, 'seats');
  await BM.wait(m => m.t === 'seats', 3000, 'seats');
  A.msgs = [];
  BM.send({ t: 'cancel' });
  const ca = await AM.wait(m => m.t === 'cancelled', 3000, 'cancelled');
  check(ca.by === B.uid && ca.reason === undefined, 'HUỶ GHÉP: bạn cùng nhóm nhận cancelled, by = người bấm');
  await A.wait(m => m.t === 'back', 3000, 'back');
  check(true, 'phòng mở lại (back)');
  AM.close();
  BM.close();

  // Rời phòng ngay sau XUẤT PHÁT (chưa kịp vào màn ghép): huỷ ghép cả nhóm, người rời không bị khoá.
  B.send({ t: 'ready', ready: true });
  await A.wait(m => m.t === 'room' && m.room.players[1]?.ready, 3000, 'khách sẵn sàng');
  A.msgs = [];
  A.send({ t: 'start' });
  const go2 = await A.wait(m => m.t === 'goMatchmaking', 5000, 'goMatchmaking');
  const AM2 = new Client(A.name, A.uid);
  await AM2.open('/v1/mm');
  AM2.send({ t: 'join', ticketId: go2.ticketId });
  await AM2.wait(m => m.t === 'seats', 3000, 'seats');
  B.send({ t: 'leave' });
  const c2 = await AM2.wait(m => m.t === 'cancelled', 5000, 'cancelled');
  check(c2.by === B.uid && c2.reason === 'left', 'khách rời phòng lúc đã xuất phát: cả nhóm nhận cancelled (reason left)');
  await A.wait(m => m.t === 'back', 5000, 'back');
  const solo = await A.wait(m => m.t === 'room' && m.room.players.length === 1, 3000, 'phòng còn mình chủ');
  check(solo.room.players[0].id === A.uid, 'phòng mở lại, ghế người rời đã trống');
  check((await http('GET', '/v1/me', B.uid)).body.ban === null, 'người rời không bị khoá');
  AM2.close();
  A.close();
  B.close();
}

/** Lệnh đơn giản cho lượt của mình (ván một người không có hạn chót ở máy chủ). */
function simpleCmd(p, timeout = false) {
  return p.kind === 'Bid' ? { kind: 'Pass', timeout }
    : p.kind === 'ChooseOpponent' ? { kind: 'ChooseOpponent', target: p.options[0] }
    : p.kind === 'ChooseRelic' ? { kind: 'ChooseRelic', relic: p.options[0] }
    : p.kind === 'OfferBuy' ? { kind: 'OfferBuy', buy: false }
    : { kind: p.kind };
}

/**
 * Nhịp gửi lệnh khi tự đánh ván một người: máy chủ chặn quá ~5 tin/giây kéo dài (đóng 4429 — rateLimit.ts), người thật
 * bấm theo nhịp hoạt ảnh chậm hơn nhiều. 250 ms = 4 tin/giây.
 */
const SOLO_PACE_MS = 250;

/** Tự đánh lượt của mình tới khi hết ván hoặc đủ maxCmds lệnh. Trả { played, over, noDeadline }. */
async function soloAutoplay(c, firstTurn, maxCmds, ms) {
  let played = 0, noDeadline = true, over = false, timeoutSent = false;
  const act = turn => {
    if (!turn || over || played >= maxCmds) return;
    if (turn.deadline != null) noDeadline = false;
    const useTimeout = !timeoutSent && turn.pending.kind === 'Bid';
    if (useTimeout) timeoutSent = true;
    played++;
    setTimeout(() => c.send({ t: 'cmd', cmd: simpleCmd(turn.pending, useTimeout) }), SOLO_PACE_MS);
  };
  c.onMessage = m => {
    if (m.t === 'over') over = true;
    if (m.t === 'ev') act(m.turn);
  };
  act(firstTurn);
  const end = Date.now() + ms;
  while (!over && played < maxCmds && Date.now() < end) await new Promise(r => setTimeout(r, 100));
  c.onMessage = null;
  return { played, over, noDeadline, timeoutSent };
}

async function scenarioSolo() {
  log('5. Ván một người: Chơi với máy 3 người + Hướng dẫn qua POST /v1/solo, ping tự trả lời, Rời ván thì xoá');
  const S = new Client('Một mình', `s_${run}`);
  const post = async body => {
    const res = await fetch(`${BASE}/v1/solo?${qs(S.uid, S.name)}`, {
      method: 'POST', headers: { 'content-type': 'application/json' }, body: JSON.stringify(body),
    });
    let b = null;
    try { b = await res.json(); } catch { /* không phải JSON */ }
    return { status: res.status, body: b };
  };
  check((await post({ mode: 'bots', players: 7 })).status === 400, 'sai số người → 400');
  check((await post({ mode: 'tutorial', level: 99 })).status === 400, 'màn không có → 400');

  const r = await post({ mode: 'bots', players: 3 });
  check(r.status === 200 && /^m_[a-z0-9]{12}$/.test(r.body?.matchId ?? ''), `mở ván Chơi với máy ${r.body?.matchId}`);
  await S.open(`/v1/matches/${r.body.matchId}`);
  const st0 = await S.wait(m => m.t === 'state', 5000, 'state');
  check(st0.you === 0 && st0.seats.length === 3 && st0.draw == null, 'vào ván: chưa bốc thẻ khi máy chưa báo dựng sân xong (30/11/2026)');
  // Như GameManager: dựng sân xong mới báo 'loaded' → máy chủ mở bốc thẻ, đủ 5 s.
  S.send({ t: 'loaded' });
  const st = await S.wait(m => m.t === 'draw', 5000, 'draw');
  check(st.draw?.picks.every(p => p == null), 'báo xong: mở bốc thẻ, chưa bot nào chọn (bot chọn thật ở 0,5–2,5 s)');
  // Bấm ngay thẻ cuối: phải được nhận (bot chưa chọn).
  const slot = st.draw.cards - 1;
  S.send({ t: 'pick', slot });
  const mine = await S.wait(m => (m.t === 'drawPick' && m.seat === 0) || m.t === 'reject', 3000, 'drawPick của mình');
  check(mine.t === 'drawPick' && mine.slot === slot, 'bấm ngay thẻ cuối được nhận');
  const rv = await S.wait(m => m.t === 'drawReveal', 5000, 'drawReveal');
  check(rv.draw.numbers.length === 3, `bot chọn xong thì lật — ghế ${rv.draw.first} đi đầu`);
  const ev0 = await S.wait(m => m.t === 'ev' && m.from === 0, 3000, 'ev mở ván');
  const t0 = Date.now();
  const a = await soloAutoplay(S, ev0.turn, 25, 30_000);
  check(a.played >= 10 || a.over, `tự đánh ${a.played} lệnh trong ${((Date.now() - t0) / 1000).toFixed(1)} s${a.over ? ' (hết ván)' : ''}`);
  check(a.noDeadline, 'không có hạn chót ở máy chủ');
  check(a.timeoutSent, 'gửi được Bỏ cuộc hết giờ (Unity giữ đồng hồ)');
  check(!S.msgs.some(m => m.t === 'reject'), 'không lệnh nào bị từ chối');
  check((await http('GET', '/v1/me', S.uid)).body.matchId === null, 'ván một người không ghi "ván đang chơi"');

  // Ping tự trả lời: chuỗi "ping" → "pong" (không đánh thức ván).
  const raw = new WebSocket(`${WS}/v1/matches/${r.body.matchId}?${qs(S.uid, S.name)}`);
  const pong = await new Promise(resolve => {
    raw.onopen = () => raw.send('ping');
    raw.onmessage = e => { if (e.data === 'pong') resolve(true); };
    setTimeout(() => resolve(false), 3000);
  });
  check(pong, 'ping tự trả lời "pong"');
  raw.close();

  // Rời ván → xoá; nối lại thì không còn ván.
  S.send({ t: 'leave' });
  await new Promise(res => setTimeout(res, 1500));
  S.close();
  const S2 = new Client('Một mình', S.uid);
  await S2.open(`/v1/matches/${r.body.matchId}`);
  const gone = await S2.wait(m => m.t === 'error', 3000, 'error').catch(() => null);
  check(gone?.code === 'notFound', 'Rời ván thì ván bị xoá');
  S2.close();

  // Hướng dẫn màn 2: không bốc thẻ, chạy tới hết bài kịch bản.
  const tr = await post({ mode: 'tutorial', level: 2 });
  check(tr.status === 200, `mở Hướng dẫn màn 2 ${tr.body?.matchId}`);
  const T = new Client('Một mình', S.uid);
  await T.open(`/v1/matches/${tr.body.matchId}`);
  const ts = await T.wait(m => m.t === 'state', 5000, 'state');
  check(ts.draw === null && ts.events.length > 0 && ts.turn?.pending.player === 0, 'Hướng dẫn: không bốc thẻ, mình đi trước');
  const b = await soloAutoplay(T, ts.turn, 60, 45_000);
  check(b.over, `màn 2 chạy tới hết (${b.played} lệnh)`);
  check(!T.closed, 'tự đánh 4 lệnh/giây không bị ngắt vì gửi quá nhanh');
  T.close();
}

/** Mở WebSocket trần, chờ mở / đóng; ghi lại tin và mã đóng. */
function rawSocket(url, opts) {
  return new Promise(resolve => {
    const ws = new WebSocket(url, opts);
    ws.msgs = [];
    ws.closeCode = null;
    ws.onmessage = e => ws.msgs.push(e.data);
    ws.onopen = () => resolve(ws);
    ws.onclose = e => { ws.closeCode = e.code; ws.closeReason = e.reason; resolve(ws); };
    ws.onerror = () => {};
  });
}
const sleep = ms => new Promise(r => setTimeout(r, ms));

async function scenarioGuards() {
  log('7. Chốt chặn đợt 6: xoá tài khoản, gửi tin quá nhanh (4429), tin quá khổ, mở quá nhiều ván (429), tên có từ cấm, vé ở header');
  // Xoá tài khoản: chỉ POST, vé chỉ ở header, không nhận vé chạy thử.
  const del = async (method, headers) => {
    const res = await fetch(`${BASE}/v1/account/delete`, { method, headers });
    return { status: res.status, body: await res.json().catch(() => null) };
  };
  const d1 = await del('GET', {});
  check(d1.status === 405 && d1.body?.code === 'method_not_allowed', `GET /v1/account/delete → ${d1.status} ${d1.body?.code}`);
  const d2 = await del('POST', {});
  check(d2.status === 401 && d2.body?.ok === false && d2.body?.code === 'unauthorized', `xoá không vé → ${d2.status} ${d2.body?.code}`);
  const d3 = await del('POST', { Authorization: `Bearer dev:g_${run}` });
  check(d3.status === 401, `xoá bằng vé chạy thử → ${d3.status} (chỉ nhận vé Firebase thật)`);

  // Gửi tin quá nhanh: 40 tin liền → máy chủ đóng 4429.
  const spam = await rawSocket(`${WS}/v1/chat?${qs(`g1_${run}`, 'Spam')}`);
  for (let i = 0; i < 40; i++) spam.send(JSON.stringify({ t: 'ping', c: i }));
  for (let i = 0; i < 30 && spam.closeCode == null; i++) await sleep(100);
  check(spam.closeCode === 4429, `40 tin liền → đóng mã ${spam.closeCode} "${spam.closeReason ?? ''}"`);
  // Ping trần "ping" (Cloudflare tự trả lời) không tính: 40 lần vẫn không bị đóng.
  const pinger = await rawSocket(`${WS}/v1/chat?${qs(`g2_${run}`, 'Ping')}`);
  for (let i = 0; i < 40; i++) pinger.send('ping');
  await sleep(1000);
  check(pinger.closeCode == null && pinger.msgs.filter(m => m === 'pong').length === 40, `40 ping trần → 40 pong, không bị đóng`);
  pinger.close();

  // Tin quá khổ (9 KB) bị bỏ trước khi đọc; tên có từ cấm và < > bị lọc.
  const C = await rawSocket(`${WS}/v1/chat?${qs(`g3_${run}`, 'Đéo <b>Capy</b>')}`);
  C.send(JSON.stringify({ t: 'chat', text: 'x'.repeat(9 * 1024) }));
  await sleep(500);
  C.send(JSON.stringify({ t: 'chat', text: `chào ${run}` }));
  await sleep(800);
  const lines = C.msgs.map(m => JSON.parse(m)).filter(m => m.t === 'chat');
  check(lines.length === 1 && lines[0].line.text === `chào ${run}`, 'tin chat 9 KB bị bỏ, tin thường sau đó vẫn tới (không bị coi là gửi nhanh)');
  check(lines[0]?.line.who === '*** bCapy/b', `tên "Đéo <b>Capy</b>" người khác thấy là "${lines[0]?.line.who}"`);
  C.close();

  // Vé ở header Authorization cho WebSocket (không có ?token=).
  try {
    const H = await rawSocket(`${WS}/v1/chat?name=Header&char=char_capy_ca`, { headers: { Authorization: `Bearer dev:g4_${run}` } });
    await sleep(500);
    check(H.closeCode == null && H.msgs.some(m => JSON.parse(m).t === 'history'), 'WebSocket nhận vé ở header Authorization');
    H.close();
  } catch (e) {
    log('  (bỏ qua: WebSocket của Node này không gửi được header —', e.message, ')');
  }

  // Mở quá 10 ván một người trong 10 phút → 429.
  const uid = `g5_${run}`;
  const solo = () => fetch(`${BASE}/v1/solo?${qs(uid, 'Mo Van')}`, {
    method: 'POST', headers: { 'content-type': 'application/json' }, body: JSON.stringify({ mode: 'bots', players: 2 }),
  });
  const codes = [];
  for (let i = 0; i < 11; i++) codes.push((await solo()).status);
  check(codes.slice(0, 10).every(c => c === 200), `10 ván đầu: ${codes.slice(0, 10).join(',')}`);
  const r11 = await solo();
  const b11 = await r11.json().catch(() => null);
  check(codes[10] === 429 && r11.status === 429 && b11?.error === 'tooMany' && b11.retryAfterMs > 0 && Number(r11.headers.get('retry-after')) > 0,
    `ván thứ 11 → ${codes[10]}, lần nữa → ${r11.status} ${b11?.error} chờ ${Math.round((b11?.retryAfterMs ?? 0) / 1000)} s`);
  const R = new Client('Mo Van', uid);
  const roomCode = await openRoom(R).catch(() => null);
  check(/^\d{6}$/.test(roomCode ?? ''), 'đếm riêng: vẫn mở phòng được');
  R.close();
}

try {
  await scenarioGuards();
  await scenarioSolo();
  await scenarioBasics();
  await scenarioRoomToMatch();
  await scenarioRoomHold();
  // Hai kịch bản chờ lâu chạy song song (khác cỡ bàn nên không ghép chung).
  await Promise.all([scenarioQuickMatch(), scenarioBan()]);
} catch (e) {
  failures++;
  log('✖ LỖI:', e.message);
}
log(failures === 0 ? 'XONG — tất cả đều qua.' : `XONG — ${failures} chỗ hỏng.`);
process.exit(failures === 0 ? 0 : 1);
