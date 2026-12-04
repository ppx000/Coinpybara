// GET /v1/config — phần cấu hình mà app cần (Docs/KeHoach_CauHinhMayChu.md Phụ lục C). Không cần vé người chơi; đi qua chốt bảo trì / phiên bản
// như mọi đường của app. `version` là chuỗi băm nhanh của thân (cũng là ETag): app gửi If-None-Match = ETag lần trước, trùng → 304 không thân.
// Món `hidden`: app không hiện trong Cửa hàng; mua → `notActive` (app tải lại cấu hình rồi vẽ lại).
import { EconomyConfig } from './economy/config';

export interface AppConfigBody {
  ok: true;
  version: string;
  shop: {
    items: { id: string; price: number; hidden: boolean }[];
    offers: { ids: string[]; start: string; periodDays: number };
    dailyQuyt: number[];
    topUps: { id: string; ngoc: number; firstTimeDouble: boolean }[];
  };
  gacha: {
    start: string; days: number; costOne: number; costTen: number;
    limited: { id: string; weight: number };
    common: { ids: string[]; weight: number };
    quyt: { amount: number; weight: number }[];
    pity: number; duplicateQuyt: number; limitedOwnedQuyt: number;
  };
  quests: {
    dailyPointsMax: number;
    chests: { points: number; ngoc: number }[];
    daily: { id: string; target: number; reward: number }[];
    journey: { id: string; target: number; reward: number }[];
  };
  achievements: { id: string; targets: number[]; rewards: number[] }[];
  tutorialQuyt: { level: number; quyt: number }[];
}

/** Băm nhanh 53 bit (cyrb53) → 14 ký tự hex. Không dùng cho bảo mật — chỉ để nhận ra thân đổi hay không. */
export function fastHash(text: string): string {
  let h1 = 0xdeadbeef, h2 = 0x41c6ce57;
  for (let i = 0; i < text.length; i++) {
    const ch = text.charCodeAt(i);
    h1 = Math.imul(h1 ^ ch, 2654435761);
    h2 = Math.imul(h2 ^ ch, 1597334677);
  }
  h1 = Math.imul(h1 ^ (h1 >>> 16), 2246822507) ^ Math.imul(h2 ^ (h2 >>> 13), 3266489909);
  h2 = Math.imul(h2 ^ (h2 >>> 16), 2246822507) ^ Math.imul(h1 ^ (h1 >>> 13), 3266489909);
  return (4294967296 * (2097151 & h2) + (h1 >>> 0)).toString(16).padStart(14, '0');
}

const bodies = new WeakMap<EconomyConfig, AppConfigBody>();

/** Thân GET /v1/config của cấu hình `cfg` (nhớ theo đối tượng cấu hình — cấu hình không đổi thì không tính lại). */
export function appConfigBody(cfg: EconomyConfig): AppConfigBody {
  const cached = bodies.get(cfg);
  if (cached) return cached;
  const g = cfg.shop.gacha;
  const rest = {
    shop: {
      items: cfg.shop.items.map(i => ({ id: i.id, price: i.price, hidden: i.hidden })),
      offers: { ids: [...cfg.shop.offers.ids], start: cfg.shop.offers.start, periodDays: cfg.shop.offers.periodDays },
      dailyQuyt: [...cfg.shop.dailyQuyt],
      topUps: cfg.shop.topUps.map(t => ({ id: t.id, ngoc: t.ngoc, firstTimeDouble: t.firstTimeDouble })),
    },
    gacha: {
      start: g.start, days: g.days, costOne: g.costOne, costTen: g.costTen,
      limited: { id: g.limited.id, weight: g.limited.weight },
      common: { ids: [...g.common.ids], weight: g.common.weight },
      quyt: g.quyt.map(t => ({ amount: t.amount, weight: t.weight })),
      pity: g.pity, duplicateQuyt: g.duplicateQuyt, limitedOwnedQuyt: g.limitedOwnedQuyt,
    },
    quests: {
      dailyPointsMax: cfg.quests.dailyPointsMax,
      chests: cfg.quests.chests.map(c => ({ points: c.points, ngoc: c.ngoc })),
      daily: cfg.quests.daily.map(d => ({ id: d.id, target: d.target, reward: d.reward })),
      journey: cfg.quests.journey.map(d => ({ id: d.id, target: d.target, reward: d.reward })),
    },
    achievements: cfg.achievements.flatMap(area => area.achievements.map(d => ({ id: d.id, targets: [...d.targets], rewards: [...d.rewards] }))),
    tutorialQuyt: cfg.tutorial.map(l => ({ level: l.level, quyt: l.reward.quyt })),
  };
  const body: AppConfigBody = { ok: true, version: fastHash(JSON.stringify(rest)), ...rest };
  bodies.set(cfg, body);
  return body;
}

/** If-None-Match có chứa ETag này không (nhận cả dạng yếu W/"…" và danh sách phân cách dấu phẩy, hoặc *). */
export function etagMatches(header: string | null, version: string): boolean {
  if (header == null) return false;
  return header.split(',').some(part => {
    const t = part.trim();
    return t === '*' || t.replace(/^W\//, '') === `"${version}"`;
  });
}

/** Trả lời GET /v1/config: 200 + thân + ETag, hoặc 304 không thân khi If-None-Match trùng. Cache-Control: no-cache (luôn hỏi lại bằng ETag). */
export function appConfigResponse(cfg: EconomyConfig, ifNoneMatch: string | null): Response {
  const body = appConfigBody(cfg);
  const headers = { ETag: `"${body.version}"`, 'Cache-Control': 'no-cache' };
  if (etagMatches(ifNoneMatch, body.version)) return new Response(null, { status: 304, headers });
  return new Response(JSON.stringify(body), { status: 200, headers: { ...headers, 'content-type': 'application/json; charset=utf-8' } });
}
