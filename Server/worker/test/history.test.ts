// Lịch sử đấu (K33): dựng dòng từ kết quả ván, thêm vào danh sách (mới trước, tối đa 20, không trùng).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { HISTORY_MAX, HistoryEntry, appendHistory, buildHistoryEntry } from '../src/game/history';
import { MatchRecord } from '../src/game/matchHost';
import { MatchResult } from '../src/game/protocol';
import { T0 } from './helpers';

const player = (id: string, name: string, isBot: boolean) => ({ id, name, characterId: '', isBot, ready: true });

function record(mode: 'online' | 'solo' | undefined, tutorial?: number): MatchRecord {
  return {
    matchId: 'm_abcdefghijkl', seed: 1, createdAt: T0, mode, tutorial,
    seats: [
      { seat: 0, uid: 'u0', player: player('u0', 'An', false) },
      { seat: 1, uid: null, player: player('bot_1', 'Bé Ong', true) },
      { seat: 2, uid: 'u2', player: player('u2', 'Chi', false) },
    ],
  };
}

const RESULT: MatchResult = {
  winner: 2,
  ranks: [
    { seat: 2, rank: 1, relics: 3, coins: 40, left: false },
    { seat: 0, rank: 2, relics: 2, coins: 55, left: false },
    { seat: 1, rank: 3, relics: 1, coins: 7, left: false },
  ],
};

test('lịch sử: dòng theo hạng, đủ tên / xu, không lộ ai là bot, you = ghế người xem', () => {
  const e = buildHistoryEntry(record('online'), RESULT, T0 + 5, 0)!;
  assert.equal(e.matchId, 'm_abcdefghijkl');
  assert.equal(e.endedAt, T0 + 5);
  assert.equal(e.mode, 'online');
  assert.equal(e.you, 0);
  assert.deepEqual(e.players, [
    { seat: 2, name: 'Chi', rank: 1, coins: 40 },
    { seat: 0, name: 'An', rank: 2, coins: 55 },
    { seat: 1, name: 'Bé Ong', rank: 3, coins: 7 },
  ]);
  assert.equal(buildHistoryEntry(record('online'), RESULT, T0, 2)!.you, 2);
});

test('lịch sử: bản ghi cũ không có mode = online; solo = solo; Hướng dẫn không ghi', () => {
  assert.equal(buildHistoryEntry(record(undefined), RESULT, T0, 0)!.mode, 'online');
  assert.equal(buildHistoryEntry(record('solo'), RESULT, T0, 0)!.mode, 'solo');
  assert.equal(buildHistoryEntry(record('solo', 3), RESULT, T0, 0), null);
});

function entry(i: number): HistoryEntry {
  return { matchId: `m_${i}`, endedAt: T0 + i, mode: 'online', players: [], you: 0 };
}

test('lịch sử: thêm vào đầu, mới nhất trước; danh sách trống / chưa có đều được', () => {
  assert.deepEqual(appendHistory(undefined, entry(1)), [entry(1)]);
  assert.deepEqual(appendHistory([entry(1)], entry(2)), [entry(2), entry(1)]);
});

test('lịch sử: giữ tối đa 20 ván, bỏ ván cũ nhất', () => {
  let list: HistoryEntry[] | undefined;
  for (let i = 0; i < HISTORY_MAX + 5; i++) list = appendHistory(list, entry(i));
  assert.equal(list!.length, HISTORY_MAX);
  assert.equal(list![0].matchId, `m_${HISTORY_MAX + 4}`);
  assert.equal(list![HISTORY_MAX - 1].matchId, 'm_5');
});

test('lịch sử: cùng matchId ghi lặp thì không thêm, trả nguyên danh sách', () => {
  const list = [entry(2), entry(1)];
  assert.equal(appendHistory(list, entry(2)), list);
});
