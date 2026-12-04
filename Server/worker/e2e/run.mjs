// Chạy thử đầu-cuối với máy chủ đang chạy trên máy (npm run dev, cổng 8787) — giả vài người chơi qua WebSocket thật.
// Vé chạy thử "dev:<uid>" chỉ được nhận khi .dev.vars có DEV_AUTH=1.
//   node e2e/run.mjs [http://127.0.0.1:8787]
// Mất khoảng 1 phút (ghép nhanh phải chờ 30 s mới có bot, xác nhận 15 s).

const BASE = process.argv[2] ?? 'http://127.0.0.1:8787';
const WS = BASE.replace(/^http/, 'ws');

// Máy chủ đòi header phiên bản app (X-Coinpybara-Version — gate.ts; bản thấp nhất là CẤU HÌNH, gốc ở src/game/config/gate.json = 0.2.0): thiếu thì 426.
// Mọi yêu cầu của kịch bản mang bản dưới đây (đổi bằng biến môi trường E2E_APP_VERSION), trừ khi tự đặt header đó.
const APP_VERSION = process.env.E2E_APP_VERSION ?? '0.2.0';
const realFetch = globalThis.fetch;
globalThis.fetch = (url, init = {}) => realFetch(url, { ...init, headers: { 'X-Coinpybara-Version': APP_VERSION, ...(init.headers ?? {}) } });
const RealWebSocket = globalThis.WebSocket;
globalThis.WebSocket = class extends RealWebSocket {
  constructor(url, opts) {
    const plain = opts == null || (typeof opts === 'object' && !Array.isArray(opts));
    super(url, plain ? { ...(opts ?? {}), headers: { 'X-Coinpybara-Version': APP_VERSION, ...(opts?.headers ?? {}) } } : opts);
  }
};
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
  // Đồng hồ máy chủ chạy thử và đồng hồ của bộ kiểm lệch nhau vài ms → cho lệch tối đa 0,01 phút (trước so `<= 5` nên thỉnh thoảng hỏng).
  check(left > 4.9 && left <= 5.01, `khoá còn ${left.toFixed(2)} phút`);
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

/** POST có thân JSON (vé chạy thử ở query như mọi lệnh khác). */
async function api(method, path, uid, body) {
  const res = await fetch(`${BASE}${path}?${qs(uid, uid)}`, {
    method, headers: { 'content-type': 'application/json' }, body: body === undefined ? undefined : JSON.stringify(body),
  });
  return { status: res.status, body: await res.json().catch(() => null) };
}

let reqCounter = 0;
const reqId = () => `e2e-${run}-${++reqCounter}`;

/** Tự đánh một ván Hướng dẫn tới hết: mua lá `buy` (PlayerMustBuy) ở giá sàn, còn lại Bỏ cuộc / chọn bừa. Trả true nếu ván hết. */
async function tutorialPlay(c, firstTurn, buy, ms = 45_000) {
  let over = false;
  const act = turn => {
    if (!turn || over) return;
    const p = turn.pending;
    const cmd = p.kind === 'Bid' && buy.includes(p.cardId) ? { kind: 'Bid', amount: p.minBid } : simpleCmd(p);
    setTimeout(() => c.send({ t: 'cmd', cmd }), SOLO_PACE_MS);
  };
  c.onMessage = m => { if (m.t === 'over') over = true; if (m.t === 'ev') act(m.turn); };
  act(firstTurn);
  const end = Date.now() + ms;
  while (!over && Date.now() < end) await sleep(100);
  c.onMessage = null;
  return over;
}

/** Mở ván Hướng dẫn `level` cho `uid`, đánh tới hết, trả matchId. */
async function playTutorialLevel(uid, level, buy) {
  const r = await api('POST', '/v1/solo', uid, { mode: 'tutorial', level });
  const C = new Client(uid, uid);
  await C.open(`/v1/matches/${r.body.matchId}`);
  const st = await C.wait(m => m.t === 'state', 5000, 'state');
  const over = await tutorialPlay(C, st.turn, buy);
  C.close();
  check(over, `màn ${level} chạy tới hết`);
  return r.body.matchId;
}

/** Báo xong màn; máy chủ phán ở cuối ván nên có thể chưa kịp (notReady) — thử lại vài lần như app sẽ làm. */
async function completeTutorial(uid, level, matchId) {
  let r;
  for (let i = 0; i < 10; i++) {
    r = await api('POST', '/v1/cmd/tutorialComplete', uid, { reqId: reqId(), level, matchId });
    if (r.body?.code !== 'notReady') break;
    await sleep(300);
  }
  return r;
}

async function scenarioEconomy() {
  log('8. Máy chủ giữ dữ liệu Đợt 3: ngày ghé, chặn online khi chưa xong Hướng dẫn 1–3, ván Hướng dẫn được máy chủ kiểm rồi mới phát thưởng');
  const uid = `e_${run}`;
  const s0 = await api('GET', '/v1/state', uid);
  check(s0.status === 404 && s0.body?.code === 'noState', 'chưa có state → 404 noState');
  // Tài khoản chưa có state (app cũ) vẫn vào được phòng online (chuyển tiếp) — các kịch bản khác đã dùng uid như vậy.
  const init = await api('POST', '/v1/account/init', uid);
  check(init.status === 200 && init.body?.created === true, 'account/init tạo state');
  const s1 = await api('GET', '/v1/state', uid);
  check(s1.status === 200 && s1.body.state.ach.streak === 1 && s1.body.state.ach.lastDay.length === 10, 'GET /v1/state lần đầu trong ngày ghi chuỗi ngày = 1');
  check(s1.body.rev === init.body.rev + 1, 'lần ghi đó tăng rev');
  const s2 = await api('GET', '/v1/state', uid);
  check(s2.body.rev === s1.body.rev, 'GET lần hai cùng ngày không ghi thêm');
  check(!('idem' in s2.body.state) && !('credited' in s2.body.state) && !('tutorialResults' in s2.body.state), 'state gửi app không có phần chỉ máy chủ dùng');

  // Chặn online.
  for (const path of ['/v1/mm', '/v1/rooms/new']) {
    const ws = await rawSocket(`${WS}${path}?${qs(uid, uid)}`);
    for (let i = 0; i < 20 && ws.closeCode == null; i++) await sleep(100);
    check(ws.closeCode === 4424 && ws.msgs.some(m => JSON.parse(m).t === 'tutorialRequired'), `chưa xong Hướng dẫn: ${path} → đóng ${ws.closeCode} + tin tutorialRequired`);
  }

  // Nhiệm vụ / thành tựu: chưa đủ thì từ chối.
  const q = await api('POST', '/v1/cmd/questChest', uid, { reqId: reqId(), index: 0 });
  check(q.status === 409 && q.body?.code === 'notReady', `hộp quà chưa đủ điểm → ${q.status} ${q.body?.code}`);
  const a = await api('POST', '/v1/cmd/achClaim', uid, { reqId: reqId(), id: 'j_games', tier: 1 });
  check(a.status === 409 && a.body?.code === 'notReady', `thành tựu chưa đủ mốc → ${a.status} ${a.body?.code}`);

  // Hướng dẫn: màn 2 đánh sai (Bỏ cuộc lá phải mua) → máy chủ không phát thưởng; đánh đúng thì phát một lần.
  const bad2 = await playTutorialLevel(uid, 2, []);
  const rBad = await completeTutorial(uid, 2, bad2);
  check(rBad.status === 400 && rBad.body?.code === 'invalid' && rBad.body?.reason === 'notVerified', `màn 2 không mua lá bắt buộc → ${rBad.status} ${rBad.body?.reason}`);
  const m1 = await playTutorialLevel(uid, 1, []);
  const r1 = await completeTutorial(uid, 1, m1);
  check(r1.status === 200 && r1.body?.result?.granted === true && r1.body.state.quyt === 100 && r1.body.state.tutorial.completed.join() === '1',
    `màn 1: phát 100 Quýt (${r1.status} ${JSON.stringify(r1.body?.result)})`);
  const r1b = await completeTutorial(uid, 1, m1);
  check(r1b.status === 200 && r1b.body?.result?.granted === false && r1b.body.state.quyt === 100, 'báo lại màn 1: không phát lần hai');
  const r1c = await api('POST', '/v1/cmd/tutorialComplete', uid, { reqId: reqId(), level: 1, matchId: 'm_khongco00000' });
  check(r1c.status === 409 && r1c.body?.code === 'notReady', 'mã ván lạ → notReady (không phải ván của tài khoản này)');
  const m2 = await playTutorialLevel(uid, 2, ['ART_01']);
  const r2 = await completeTutorial(uid, 2, m2);
  check(r2.status === 200 && r2.body?.result?.granted === true, `màn 2 đánh đúng → phát (${r2.status} ${JSON.stringify(r2.body?.result)})`);
  const m3 = await playTutorialLevel(uid, 3, ['ART_01']);
  const r3 = await completeTutorial(uid, 3, m3);
  check(r3.status === 200 && r3.body?.result?.itemId === 'dice_wood' && r3.body.state.tutorial.completed.length === 3, `màn 3 → mở xúc xắc gỗ (${r3.status} ${JSON.stringify(r3.body?.result)})`);

  // Xong màn 1–3: vào được hàng ghép / phòng.
  const ok = await rawSocket(`${WS}/v1/mm?${qs(uid, uid)}`);
  await sleep(600);
  check(ok.closeCode == null, 'xong Hướng dẫn 1–3: /v1/mm nhận kết nối');
  ok.close();

  // Màn 1 (AllStepsDone) xong TRƯỚC khi bàn hết bài: người chơi nối ván, KHÔNG đánh gì, báo xong → máy chủ chốt ván sớm rồi phát thưởng.
  const uid2 = `ef_${run}`;
  await api('POST', '/v1/account/init', uid2);
  const e = await api('POST', '/v1/solo', uid2, { mode: 'tutorial', level: 1 });
  const E = new Client(uid2, uid2);
  await E.open(`/v1/matches/${e.body.matchId}`);
  await E.wait(m => m.t === 'state', 5000, 'state');
  const earlyId = reqId();
  const early = await api('POST', '/v1/cmd/tutorialComplete', uid2, { reqId: earlyId, level: 1, matchId: e.body.matchId });
  check(early.status === 200 && early.body?.result?.granted === true && early.body.state.quyt === 100 && early.body.state.tutorial.completed.join() === '1',
    `màn 1 chưa hết bài: chốt sớm → phát 100 Quýt (${early.status} ${JSON.stringify(early.body?.result)})`);
  const earlyAgain = await api('POST', '/v1/cmd/tutorialComplete', uid2, { reqId: earlyId, level: 1, matchId: e.body.matchId });
  check(earlyAgain.status === 200 && JSON.stringify(earlyAgain.body?.result) === JSON.stringify(early.body?.result) && earlyAgain.body.state.quyt === 100,
    'gửi lại cùng reqId → cùng kết quả');
  E.close();
}

/** Chơi với máy 2 người một ván TRỌN (người chơi chỉ Bỏ cuộc) → máy chủ tính nhiệm vụ / hạng / số liệu hồ sơ vào state (quyết định 11). */
async function scenarioMatchCredit() {
  log('9. Chơi với máy một ván trọn → nhiệm vụ, hạng, số liệu hồ sơ tính trên máy chủ (không tính hai lần)');
  // Không dùng `c_${run}`: kịch bản 2 dùng uid đó làm "người thứ ba" chưa có state — có state mà chưa xong Hướng dẫn thì bị chặn online (lỗi cũ từ Đợt 3).
  const uid = `cr_${run}`;
  await api('POST', '/v1/account/init', uid);
  const r = await api('POST', '/v1/solo', uid, { mode: 'bots', players: 2 });
  check(r.status === 200, `mở ván ${r.body?.matchId}`);
  const S = new Client(uid, uid);
  await S.open(`/v1/matches/${r.body.matchId}`);
  await S.wait(m => m.t === 'state', 5000, 'state');
  S.send({ t: 'loaded' });
  const d = await S.wait(m => m.t === 'draw', 5000, 'draw');
  S.send({ t: 'pick', slot: d.draw.cards - 1 });
  await S.wait(m => m.t === 'drawReveal', 8000, 'drawReveal');
  const ev0 = await S.wait(m => m.t === 'ev' && m.from === 0, 3000, 'ev mở ván');
  const a = await soloAutoplay(S, ev0.turn, 5000, 200_000);
  check(a.over, `ván chạy tới hết sau ${a.played} lệnh`);
  S.close();
  let st = null;
  for (let i = 0; i < 20; i++) {   // máy chủ tính ở cuối ván — chờ một chút
    st = (await api('GET', '/v1/state', uid)).body?.state;
    if (st?.stats.played === 1) break;
    await sleep(300);
  }
  check(st?.stats.played === 1 && st.quest.total.NormalGamePlayed === 1 && st.quest.daily.NormalGamePlayed === 1, `đã tính 1 ván: stats ${JSON.stringify(st?.stats)}`);
  check(st?.recentRanks.length === 1 && st.recentRanks[0] >= 1 && st.recentRanks[0] <= 2, `hạng gần đây ${JSON.stringify(st?.recentRanks)}`);
  const again = await api('GET', '/v1/state', uid);
  check(again.body.state.stats.played === 1, 'tải lại state không cộng thêm');
}

/** Như api() nhưng nhận cả "vé" dev: `uid` hoặc `uid@google|facebook|apple|email` (cách đăng nhập trong vé — src/game/auth.ts). */
async function apiT(method, path, ticket, body, extraQuery = '') {
  const res = await fetch(`${BASE}${path}?token=dev:${ticket}&name=${encodeURIComponent(ticket.split('@')[0])}${extraQuery}`, {
    method, headers: { 'content-type': 'application/json' }, body: body === undefined ? undefined : JSON.stringify(body),
  });
  return { status: res.status, body: await res.json().catch(() => null) };
}

async function scenarioMail() {
  log('10. Đợt 4: hộp thư + quà chào mừng / liên kết, hồ sơ người khác, dev/reset, nhân vật trong ván lấy từ máy chủ');

  // (a) Đăng ký thẳng bằng Google: init tặng luôn thư Quà chào mừng; nhận quà; xoá thư.
  const a = `ma_${run}`;
  const noMail = await apiT('GET', '/v1/mail', `${a}@google`);
  check(noMail.status === 404 && noMail.body?.code === 'noState', 'chưa có state: GET /v1/mail → 404 noState');
  const initA = await apiT('POST', '/v1/account/init', `${a}@google`);
  check(initA.status === 200 && initA.body?.created === true && initA.body.state.giftGiven === true, 'init bằng vé Google: created, giftGiven');
  const mailA = await apiT('GET', '/v1/mail', `${a}@google`);
  const m0 = mailA.body?.items?.[0];
  check(mailA.status === 200 && mailA.body.items.length === 1 && m0.kind === 'welcome_gift' && m0.ngoc === 300 && m0.provider === 'Google'
    && m0.sender === 'Nhóm Coinpybara' && m0.read === false && m0.claimed === false && /^[0-9a-f]{32}$/.test(m0.id) && typeof mailA.body.serverTime === 'number',
    `có 1 thư Quà chào mừng (${m0?.subject})`);
  const initA2 = await apiT('POST', '/v1/account/init', `${a}@google`);
  check(initA2.body?.created === false, 'init lần hai: created:false');
  check((await apiT('GET', '/v1/mail', `${a}@google`)).body.items.length === 1, 'init lần hai không thêm thư');
  const delEarly = await apiT('POST', '/v1/cmd/mailDelete', `${a}`, { reqId: reqId(), id: m0.id });
  check(delEarly.status === 409 && delEarly.body?.code === 'locked' && delEarly.body?.reason === 'unclaimedGift', 'xoá thư còn quà → 409 locked unclaimedGift');
  const rd = await apiT('POST', '/v1/cmd/mailRead', a, { reqId: reqId(), id: m0.id });
  check(rd.status === 200 && rd.body.mail[0].read === true, 'mailRead: đã đọc');
  const bad = await apiT('POST', '/v1/cmd/mailRead', a, { reqId: reqId(), id: 'khong-co' });
  check(bad.status === 400 && bad.body?.code === 'invalid' && bad.body?.reason === 'mailId', 'id lạ → 400 invalid mailId');
  const claimId = reqId();
  const cl = await apiT('POST', '/v1/cmd/mailClaim', a, { reqId: claimId, id: m0.id });
  check(cl.status === 200 && cl.body.result?.ngoc === 300 && cl.body.state.ngoc === 300 && cl.body.mail[0].claimed === true, 'mailClaim: +300 Ngọc');
  const cl2 = await apiT('POST', '/v1/cmd/mailClaim', a, { reqId: claimId, id: m0.id });
  check(cl2.status === 200 && cl2.body.state.ngoc === 300 && cl2.body.rev === cl.body.rev && cl2.body.mail[0].claimed === true, 'gửi lại cùng reqId: không cộng hai lần, vẫn trả thư hiện tại');
  const cl3 = await apiT('POST', '/v1/cmd/mailClaim', a, { reqId: reqId(), id: m0.id });
  check(cl3.status === 409 && cl3.body?.code === 'alreadyClaimed', 'nhận lần hai (reqId mới) → alreadyClaimed');
  const pop = await apiT('POST', '/v1/cmd/mailPopupShown', a, { reqId: reqId(), id: m0.id });
  check(pop.status === 200 && pop.body.mail[0].popupShown === true, 'mailPopupShown');
  const del = await apiT('POST', '/v1/cmd/mailDelete', a, { reqId: reqId(), id: m0.id });
  check(del.status === 200 && del.body.mail.length === 0, 'mailDelete sau khi nhận: ok, hộp trống');
  check((await apiT('GET', '/v1/mail', a)).body.items.length === 0, 'GET /v1/mail: trống');

  // (b) Khách: init không có thư; /linked bằng vé còn là khách → không quà; bằng vé Google → có thư; gọi lại → given:false.
  const g = `mg_${run}`;
  const noState = await apiT('POST', '/v1/account/linked', `${g}@google`);
  check(noState.status === 404 && noState.body?.code === 'noState', '/linked khi chưa có state → 404 noState');
  await apiT('POST', '/v1/account/init', g);
  check((await apiT('GET', '/v1/mail', g)).body.items.length === 0, 'khách: hộp thư trống');
  const l0 = await apiT('POST', '/v1/account/linked', g);
  check(l0.status === 200 && l0.body.ok === true && l0.body.given === false && l0.body.mail.length === 0, 'vé còn là khách: given:false');
  const l1 = await apiT('POST', '/v1/account/linked', `${g}@google`);
  check(l1.status === 200 && l1.body.given === true && l1.body.mail.length === 1 && l1.body.mail[0].kind === 'link_gift' && l1.body.state.giftGiven === true
    && l1.body.rev > 1 && typeof l1.body.serverTime === 'number', 'vé Google: given:true, 1 thư link_gift');
  const l2 = await apiT('POST', '/v1/account/linked', `${g}@google`);
  check(l2.status === 200 && l2.body.given === false && l2.body.mail.length === 1, 'gọi lại: given:false, vẫn 1 thư');
  const l3 = await apiT('POST', '/v1/account/linked', `${g}@facebook`);
  check(l3.body.given === false && (await apiT('GET', '/v1/mail', g)).body.items.length === 1, 'đổi sang Facebook cũng không tặng thêm (một quà trong đời)');

  // (c) Hồ sơ người khác.
  const nm = await apiT('POST', '/v1/name/claim', a, { name: `Mail${run}` });
  check(nm.status === 200, 'giữ chỗ tên cho tài khoản (a)');
  const viewer = `mv_${run}`;
  const card = await apiT('GET', `/v1/players/${a}/card`, viewer);
  const c = card.body?.card;
  check(card.status === 200 && c?.name === `Mail${run}` && c.characterId === 'char_capy_ca' && c.diceId === 'dice_capy_cam' && c.backId === 'back_capycoin'
    && c.played === 0 && c.wins === 0 && c.relics === 0 && c.auctions === 0 && c.streak >= 0 && Array.isArray(c.recentRanks)
    && c.areaDone.length === c.areaTotal.length && c.areaTotal.length >= 3 && c.areaTotal[0] === 9, `hồ sơ người khác: ${JSON.stringify(c)}`);
  check(!('uid' in c) && !('email' in c) && !JSON.stringify(card.body).includes(a), 'hồ sơ không có uid / email');
  const bot = await apiT('GET', '/v1/players/bot_1/card', viewer);
  check(bot.status === 200 && bot.body?.ok === true && bot.body.card === null, 'bot_1 → card null');
  const none = await apiT('GET', `/v1/players/khong_co_${run}/card`, viewer);
  check(none.status === 200 && none.body?.card === null, 'người chưa có state → card null');
  const badId = await apiT('GET', '/v1/players/a%20b/card', viewer);
  check(badId.status === 400, 'id sai dạng → 400');

  // (d) dev/reset: xoá state + thư, init lại (quà chào mừng theo vé).
  const rs = await apiT('POST', '/v1/dev/reset', `${a}@google`);
  check(rs.status === 200 && rs.body.created === true && rs.body.state.ngoc === 0 && rs.body.rev === 1 && rs.body.state.giftGiven === true, 'dev/reset: state mới');
  const afterReset = await apiT('GET', '/v1/mail', a);
  check(afterReset.body.items.length === 1 && afterReset.body.items[0].claimed === false && afterReset.body.items[0].id !== m0.id, 'dev/reset: có lại thư quà chào mừng mới');
  const rsGuest = await apiT('POST', '/v1/dev/reset', g);
  check(rsGuest.status === 200 && rsGuest.body.created === true && rsGuest.body.state.giftGiven === false
    && (await apiT('GET', '/v1/mail', g)).body.items.length === 0, 'dev/reset bằng vé khách: hộp thư trống, chưa nhận quà');
  check((await apiT('GET', '/v1/dev/reset', a)).status === 405, 'GET /v1/dev/reset → 405');

  // (e) Nhân vật trong ván: tài khoản CÓ state → lấy từ state.equipped (bỏ ?char=); CHƯA có state → theo ?char=.
  const soloSeatChar = async (ticket, char) => {
    const r = await apiT('POST', '/v1/solo', ticket, { mode: 'bots', players: 2 }, `&char=${char}`);
    if (r.status !== 200) return `HTTP ${r.status}`;
    const C = new Client(ticket, ticket.split('@')[0]);
    await C.open(`/v1/matches/${r.body.matchId}`);
    const st = await C.wait(m => m.t === 'state', 5000, 'state');
    C.send({ t: 'leave' });
    C.close();
    return st.seats[0].player.characterId;
  };
  check((await soloSeatChar(a, 'char_vit')) === 'char_capy_ca', 'solo: có state, ?char=char_vit → ghế mang nhân vật trong state (char_capy_ca)');
  check((await soloSeatChar(`mo_${run}`, 'char_vit')) === 'char_vit', 'solo: chưa có state (app cũ) → theo ?char=');
}

/**
 * Cấu hình chỉnh được (Docs/KeHoach_CauHinhMayChu.md Đợt 1): GET /v1/config + ETag / 304, đăng nhập trang quản trị, lưu một mục (nhớ đệm máy chủ thấy ngay),
 * về gốc. Cần mật khẩu quản trị: chạy máy chủ bằng `wrangler dev --var ADMIN_PASSWORD:<mật khẩu>` rồi đặt biến môi trường E2E_ADMIN_PASSWORD cùng mật khẩu;
 * không đặt thì bỏ qua kịch bản này.
 */
async function scenarioConfig() {
  log('11. Cấu hình chỉnh được: GET /v1/config, trang quản trị, lưu / về gốc');
  const cfg1 = await fetch(`${BASE}/v1/config`);
  const b1 = await cfg1.json();
  check(cfg1.status === 200 && b1.ok && /^[0-9a-f]+$/.test(b1.version) && cfg1.headers.get('etag') === `"${b1.version}"`
    && cfg1.headers.get('cache-control') === 'no-cache', `GET /v1/config: 200, ETag = "${b1.version}"`);
  check(b1.shop.items.length === 17 && b1.shop.items.every(i => i.hidden === false) && b1.tutorialQuyt.length === 10, 'thân có 17 món (không món nào ẩn), 10 màn Hướng dẫn');
  const same = await fetch(`${BASE}/v1/config`, { headers: { 'If-None-Match': `"${b1.version}"` } });
  check(same.status === 304 && (await same.text()) === '', 'If-None-Match trùng → 304 không thân');

  const password = process.env.E2E_ADMIN_PASSWORD;
  if (!password) { log('  (bỏ qua phần trang quản trị: chưa đặt E2E_ADMIN_PASSWORD)'); return; }
  const adm = (method, path, body, cookie) => fetch(`${BASE}${path}`, {
    method, headers: { 'X-Admin': '1', 'content-type': 'application/json', ...(cookie ? { Cookie: cookie } : {}) },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  check((await fetch(`${BASE}/admin`)).status === 200, 'GET /admin → trang');
  check((await adm('POST', '/admin/api/login', { password: 'sai-' + run })).status === 401, 'đăng nhập sai → 401');
  const login = await adm('POST', '/admin/api/login', { password });
  check(login.status === 200, 'đăng nhập đúng → 200');
  const cookie = login.headers.get('set-cookie')?.split(';')[0];
  check(/^cpb_admin=\d+\./.test(cookie ?? ''), 'có cookie phiên');
  check((await adm('GET', '/admin/api/config')).status === 401, 'không cookie → 401');

  const state = await (await adm('GET', '/admin/api/config', undefined, cookie)).json();
  const shop = structuredClone(state.sections.shop.live);
  const oldPrice = shop.items.dice_bac_ha.price;
  shop.items.dice_bac_ha.price = oldPrice + 1;
  const saved = await adm('PUT', '/admin/api/config/shop', { baseVersion: state.version, value: shop }, cookie);
  const savedBody = await saved.json();
  check(saved.status === 200 && savedBody.sections.shop.overridden && savedBody.version > state.version, 'lưu giá mới → 200, overridden');
  const stale = await adm('PUT', '/admin/api/config/shop', { baseVersion: state.version, value: shop }, cookie);
  check(stale.status === 409, 'baseVersion cũ → 409');
  shop.items.dice_bac_ha.price = -1;
  const invalid = await adm('PUT', '/admin/api/config/shop', { baseVersion: savedBody.version, value: shop }, cookie);
  const invalidBody = await invalid.json();
  check(invalid.status === 400 && invalidBody.errors?.[0]?.path === 'shop.items.dice_bac_ha.price', 'giá âm → 400 + đường dẫn lỗi');

  const cfg2 = await (await fetch(`${BASE}/v1/config`)).json();
  check(cfg2.shop.items.find(i => i.id === 'dice_bac_ha').price === oldPrice + 1 && cfg2.version !== b1.version, 'GET /v1/config thấy giá mới + version đổi');
  const hist = await (await adm('GET', '/admin/api/history/shop', undefined, cookie)).json();
  check(hist.length >= 1 && hist[0].savedAt === savedBody.version, 'lịch sử có bản vừa lưu');

  const back = await adm('PUT', '/admin/api/config/shop', { baseVersion: savedBody.version, value: null }, cookie);
  const backBody = await back.json();
  check(back.status === 200 && !backBody.sections.shop.overridden, 'về gốc → overridden false');
  const cfg3 = await (await fetch(`${BASE}/v1/config`)).json();
  check(cfg3.version === b1.version, 'sau khi về gốc GET /v1/config trả lại đúng version ban đầu');

  // Bảo trì bằng cấu hình: /v1/health báo, đường khác 503, tắt đi thì lại chạy.
  const mt = await adm('PUT', '/admin/api/config/maintenance', { baseVersion: backBody.version, value: { until: '15:00 hôm nay', minAppVersion: '0.2.0' } }, cookie);
  const mtBody = await mt.json();
  check(mt.status === 200, 'bật bảo trì → 200');
  check((await (await fetch(`${BASE}/v1/health`)).json()).maintenanceUntil === '15:00 hôm nay', '/v1/health báo bảo trì');
  check((await fetch(`${BASE}/v1/config`)).status === 503, 'bảo trì → /v1/config 503');
  check((await adm('GET', '/admin/api/config', undefined, cookie)).status === 200, 'trang quản trị vẫn vào được lúc bảo trì');
  const off = await adm('PUT', '/admin/api/config/maintenance', { baseVersion: mtBody.version, value: null }, cookie);
  check(off.status === 200 && (await fetch(`${BASE}/v1/config`)).status === 200, 'tắt bảo trì → chạy lại');
}

try {
  await scenarioConfig();
  await scenarioMail();
  await scenarioMatchCredit();
  await scenarioEconomy();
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
