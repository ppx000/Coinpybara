// Đọc góp ý của người chơi từ máy chủ (K20): GET /v1/admin/feedback — mới nhất nằm CUỐI.
//   npm run feedback                     (hết góp ý gần đây nhất, tối đa 200)
//   npm run feedback -- --since=<ms>     (chỉ góp ý sau mốc đó, ms kiểu Date.now())
// Cần ADMIN_TOKEN (secret của Worker — `npx wrangler secret put ADMIN_TOKEN`) và địa chỉ máy chủ (mặc định bản thật). Lấy từ
// biến môi trường ADMIN_TOKEN / SERVER_URL, hoặc từ file Server/worker/.admin.env (mỗi dòng KHOÁ=giá trị; KHÔNG commit — nằm
// trong .gitignore). Không phụ thuộc gói nào.
import { existsSync, readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const DEFAULT_URL = 'https://coinpybara.coinpybara.workers.dev';
const root = join(dirname(fileURLToPath(import.meta.url)), '..');

/** Đọc .admin.env: dòng KHOÁ=giá trị, bỏ dòng trống và dòng bắt đầu bằng #, bỏ cặp nháy bao quanh giá trị. */
function readEnvFile(path) {
  const out = {};
  if (!existsSync(path)) return out;
  for (const line of readFileSync(path, 'utf8').split(/\r?\n/)) {
    const m = /^\s*([A-Za-z_][A-Za-z0-9_]*)\s*=\s*(.*?)\s*$/.exec(line);
    if (m == null || line.trimStart().startsWith('#')) continue;
    out[m[1]] = m[2].replace(/^(['"])(.*)\1$/, '$2');
  }
  return out;
}

const file = readEnvFile(join(root, '.admin.env'));
const token = process.env.ADMIN_TOKEN || file.ADMIN_TOKEN;
const base = (process.env.SERVER_URL || file.SERVER_URL || DEFAULT_URL).replace(/\/+$/, '');
if (!token) {
  console.error('Thiếu ADMIN_TOKEN: đặt biến môi trường ADMIN_TOKEN hoặc ghi dòng ADMIN_TOKEN=... vào Server/worker/.admin.env.');
  process.exit(1);
}

let since = 0;
for (const a of process.argv.slice(2)) {
  const m = /^--since=(\d+)$/.exec(a);
  if (m == null) { console.error(`Không hiểu tham số "${a}". Dùng: npm run feedback -- --since=<ms>`); process.exit(1); }
  since = Number(m[1]);
}

/** dd/MM HH:mm giờ Việt Nam (UTC+7, không có giờ mùa hè). */
function vnTime(ms) {
  const d = new Date(ms + 7 * 3_600_000);
  const p = n => String(n).padStart(2, '0');
  return `${p(d.getUTCDate())}/${p(d.getUTCMonth() + 1)} ${p(d.getUTCHours())}:${p(d.getUTCMinutes())}`;
}

let res;
try {
  res = await fetch(`${base}/v1/admin/feedback?since=${since}`, { headers: { Authorization: `Bearer ${token}` } });
} catch (e) {
  console.error(`Không kết nối được ${base} — ${e?.message ?? e}`);
  process.exit(1);
}
if (res.status === 404) { console.error('Máy chủ trả 404: chưa đặt secret ADMIN_TOKEN, hoặc chưa deploy bản có hộp góp ý.'); process.exit(1); }
if (res.status === 401) { console.error('Máy chủ trả 401: ADMIN_TOKEN không đúng.'); process.exit(1); }
if (!res.ok) { console.error(`Máy chủ trả HTTP ${res.status}: ${await res.text()}`); process.exit(1); }

const { entries } = await res.json();
if (entries.length === 0) { console.log('Chưa có góp ý nào.'); process.exit(0); }
for (const e of entries) {
  const extra = [e.type, e.appVersion && `v${e.appVersion}`, e.device].filter(Boolean).join(' · ');
  console.log(`${vnTime(e.createdAt)}  ${e.name}  (${e.uid.slice(0, 8)})  ${extra}`);
  console.log(e.text.split('\n').map(l => `    ${l}`).join('\n'));
  console.log('');
}
console.log(`${entries.length} góp ý. Mốc mới nhất: ${entries[entries.length - 1].createdAt} (dùng --since=<số này> để chỉ đọc góp ý mới hơn).`);
