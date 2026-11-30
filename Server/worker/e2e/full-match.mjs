// Kiểm một ván chạy TỚI HẾT trên Durable Object (hẹn giờ, lưu, thức dậy, phát lại) — theo thời gian thật nên mất vài phút.
// Mở phòng 1 người + 1 bot, xuất phát, người đó vào ván rồi rời ngay → bot đánh cả hai ghế tới hết.
//   node e2e/full-match.mjs [http://127.0.0.1:8787]
const BASE = process.argv[2] ?? 'http://127.0.0.1:8787';
const WS = BASE.replace(/^http/, 'ws');
const uid = `z_${Date.now().toString(36)}`;
const q = `token=dev:${uid}&name=Thu&char=char_vit`;
const log = (...a) => console.log(new Date().toISOString().slice(11, 19), ...a);

function open(path) {
  return new Promise((resolve, reject) => {
    const ws = new WebSocket(`${WS}${path}?${q}`);
    ws.msgs = [];
    ws.onmessage = e => ws.msgs.push(JSON.parse(e.data));
    ws.onopen = () => resolve(ws);
    ws.onerror = reject;
  });
}
const until = async (ws, pred, ms) => {
  const end = Date.now() + ms;
  while (Date.now() < end) { const m = ws.msgs.find(pred); if (m) return m; await new Promise(r => setTimeout(r, 100)); }
  throw new Error('hết giờ chờ');
};

const { code } = await (await fetch(`${BASE}/v1/rooms?${q}`, { method: 'POST' })).json();
const room = await open(`/v1/rooms/${code}`);
await until(room, m => m.t === 'joined', 3000);
room.send(JSON.stringify({ t: 'addBot' }));
await until(room, m => m.t === 'room' && m.room.players.length === 2, 3000);
room.send(JSON.stringify({ t: 'start' }));
const go = await until(room, m => m.t === 'goMatch', 5000);
log(`ván ${go.matchId}: người + bot "${go.players[1].name}"`);
const match = await open(`/v1/matches/${go.matchId}`);
await until(match, m => m.t === 'state', 5000);
match.send(JSON.stringify({ t: 'leave' }));
await until(match, m => m.t === 'presence' && m.left, 5000);
match.close();
room.close();
log('đã rời ván — bot đánh thay hai ghế tới hết');

const start = Date.now();
for (;;) {
  await new Promise(r => setTimeout(r, 20_000));
  const info = await (await fetch(`${BASE}/v1/matches/${go.matchId}/resume?${q}`)).json();
  const s = info.seats.map(x => `${x.player.name}: ${x.relics} bảo vật, ${x.coins} xu${x.rank ? `, hạng ${x.rank}` : ''}`).join(' | ');
  log(`${((Date.now() - start) / 60000).toFixed(1)} phút · ${info.ended ? 'XONG' : 'đang chơi'} · ${s}`);
  if (info.ended) {
    // Hạng xếp như bục thắng (người rời ván không còn bị đẩy xuống chót): mỗi ghế đúng một hạng 1..n.
    const me = info.seats[info.you];
    const ranks = info.seats.map(x => x.rank).sort((a, b) => a - b);
    const ok = ranks.join() === info.seats.map((_, i) => i + 1).join();
    log(ok ? `✔ ván chạy tới hết; người rời ván hạng ${me.rank} (xếp theo bảo vật / xu)` : `✖ hạng sai: ${ranks.join(', ')}`);
    process.exit(ok ? 0 : 1);
  }
  if (Date.now() - start > 40 * 60_000) { log('✖ quá 40 phút chưa xong'); process.exit(1); }
}
