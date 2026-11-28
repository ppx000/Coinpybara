// Bản TypeScript của Assets/Scripts/Rules/CardCatalog.cs — 35 mẫu thẻ / 88 lá, ĐÚNG THỨ TỰ trong bộ
// (thứ tự quyết định bộ bài sau khi xáo, nên phải giữ y như C#).
import { CardActionType, CardType, EffectTargetType, MinigameType } from './enums';

export interface CardDef {
  id: string;
  name: string;
  description: string;
  type: CardType;
  basePrice: number;
  diceRolls: number;
  action: CardActionType;
  target: EffectTargetType;
  minigame: MinigameType;
  param1: number;
  param2: number;
  /** Số bản trong bộ chuẩn. */
  copies: number;
}

interface AddOpts {
  diceRolls?: number;
  action?: CardActionType;
  target?: EffectTargetType;
  param1?: number;
  param2?: number;
}

const all: CardDef[] = [];
const byId = new Map<string, CardDef>();

function add(id: string, name: string, desc: string, type: CardType, basePrice: number, copies: number, o: AddOpts = {}): void {
  all.push({
    id, name, description: desc, type, basePrice, copies,
    diceRolls: o.diceRolls ?? 0,
    action: o.action ?? 'RollDiceForRelic',
    target: o.target ?? 'Self',
    minigame: 'None',
    param1: o.param1 ?? 0,
    param2: o.param2 ?? 0,
  });
}

function addMini(id: string, name: string, desc: string, mini: MinigameType): void {
  all.push({
    id, name, description: desc, type: 'Minigame', basePrice: 0, copies: 2,
    diceRolls: 0, action: 'ExecuteMinigame', target: 'AllPlayers', minigame: mini, param1: 0, param2: 0,
  });
}

// 1. THẺ BẢO VẬT (28 lá)
add('ART_01', 'Bảo vật Mầm non', 'Nhận 1 lượt tung xúc xắc tìm bảo vật.', 'Artifact', 1, 6, { diceRolls: 1 });
add('ART_02', 'Bảo vật Tiểu học', 'Nhận 2 lượt tung xúc xắc tìm bảo vật.', 'Artifact', 2, 10, { diceRolls: 2 });
add('ART_03', 'Bảo vật Trung học', 'Nhận 3 lượt tung xúc xắc tìm bảo vật.', 'Artifact', 3, 8, { diceRolls: 3 });
add('ART_04', 'Bảo vật Đại học', 'Nhận 4 lượt tung xúc xắc tìm bảo vật.', 'Artifact', 4, 3, { diceRolls: 4 });
add('ART_05', 'Bảo vật Đi làm', 'Nhận 5 lượt tung xúc xắc tìm bảo vật.', 'Artifact', 5, 1, { diceRolls: 5 });

// 2. THẺ CƠ HỘI (24 lá = 12 loại x 2)
add('OPP_01', 'Cảnh sát đây', 'Bỏ tù 1 đối thủ vào vòng sau.',
  'Opportunity', 2, 2, { action: 'SendTargetToJail', target: 'SingleOpponent' });
add('OPP_02', 'Mãi là bạn "tốt"', 'Trừ xu đối thủ bằng số xu bạn bỏ ra để mua thẻ này + 1 xu.',
  'Opportunity', 1, 2, { action: 'PenaltyCoinsPaidPlusExtra', target: 'SingleOpponent' });
add('OPP_03', 'Liều ăn nhiều', 'Tung xúc xắc 1d6: Nhận số xu bằng đúng số điểm tung được.',
  'Opportunity', 3, 2, { action: 'GainCoinsEqualDiceRoll' });
add('OPP_04', 'Thưởng tăng ca', 'Nhận +1 xu mỗi vòng trong 3 vòng tiếp theo.',
  'Opportunity', 1, 2, { action: 'AddIncomeBuff', param1: 1, param2: 3 });
add('OPP_05', 'Chợ đen', 'Bốc thêm 1 thẻ, chỉ bạn được quyền mua thẻ đó theo giá sàn.',
  'Opportunity', 1, 2, { action: 'DrawExtraCardExclusive' });
add('OPP_06', 'Phá két', 'Đổ xúc xắc X: Loại bỏ 1 bảo vật số X của đối thủ chỉ định.',
  'Opportunity', 3, 2, { action: 'DestroyTargetRelicByDice', target: 'SingleOpponent' });
add('OPP_07', 'Cướp kho bạc', 'Đổ xúc xắc X: Lấy bảo vật số X của đối phương thành của mình.',
  'Opportunity', 3, 2, { action: 'StealTargetRelicByDice', target: 'SingleOpponent' });
add('OPP_08', 'Gọi vốn', 'Lấy 1 xu của mỗi người chơi và lấy thêm 2 xu từ ngân hàng.',
  'Opportunity', 1, 2, { action: 'CapitalRaise', target: 'AllPlayers' });
add('OPP_09', 'Hủy giao dịch', 'Loại bỏ 1 bảo vật bất kỳ của 1 người chơi khác.',
  'Opportunity', 3, 2, { action: 'DestroyTargetRelicAny', target: 'SingleOpponent' });
add('OPP_10', 'Đóng băng tài khoản', 'Chỉ định 1 người chơi sẽ không được ngân hàng phát tiền vào vòng sau.',
  'Opportunity', 1, 2, { action: 'FreezeIncomeNextRound', target: 'SingleOpponent' });
add('OPP_11', 'Vận mệnh', 'Tung xu: Sấp (Lấy 3 xu của tất cả người khác), Ngửa (Đi tù mọt gông vòng sau).',
  'Opportunity', 2, 2, { action: 'CoinFlipFortune' });
add('OPP_12', 'Đầu tư', 'Số tiền dùng để mua thẻ này sẽ bằng với số lần tung xúc xắc bạn được nhận.',
  'Opportunity', 2, 2, { action: 'InvestCard' });

// 3. THẺ HUYỀN BÍ (22 lá = 11 loại x 2)
add('MYS_01', '"Nghỉ dưỡng"', 'Tự bỏ tù mình vào vòng sau.',
  'Mystery', 1, 2, { action: 'SendSelfToJail' });
add('MYS_02', 'Nhà từ thiện', 'Lập tức chia toàn bộ số xu của mình cho các người chơi khác.',
  'Mystery', 1, 2, { action: 'DistributeCoinsToAll' });
add('MYS_03', 'Ủng hộ', 'Lấy 2 xu của mỗi người chơi khác.',
  'Mystery', 1, 2, { action: 'StealCoinsFromAll', param1: 2 });
add('MYS_04', 'Công tắc tự hủy', 'Đổ xúc xắc X: Tự hủy đi 1 bảo vật số X của mình.',
  'Mystery', 1, 2, { action: 'SelfDestroyRelicByDice' });
add('MYS_05', 'Kho báu vô biên', 'Được cộng thêm 3 xu mỗi vòng trong 2 vòng tiếp theo.',
  'Mystery', 1, 2, { action: 'AddIncomeBuff', param1: 3, param2: 2 });
add('MYS_06', 'Máy gắp bảo vật', 'Được chọn tùy ý 1 bảo vật bất kỳ (1-6).',
  'Mystery', 1, 2, { action: 'ChooseAnyRelic' });
add('MYS_07', 'Gán nợ', 'Ép 1 người chơi khác trả tiền cho thẻ này.',
  'Mystery', 1, 2, { action: 'TransferAuctionCostToTarget', target: 'SingleOpponent' });
add('MYS_08', 'Mưa tiền', 'Nhận ngay 10 xu từ ngân hàng.',
  'Mystery', 1, 2, { action: 'GainCoinsFromBank', param1: 10 });
add('MYS_09', 'Thao túng thị trường', 'Hủy 1 bảo vật của mỗi người chơi khác.',
  'Mystery', 1, 2, { action: 'DestroyAllOpponentsRelic', target: 'AllOpponents' });
add('MYS_10', 'Bùng lương', 'Tất cả các người chơi khác đều không được phát tiền vào vòng sau.',
  'Mystery', 1, 2, { action: 'FreezeIncomeNextRound', target: 'AllOpponents' });
add('MYS_11', 'Bảo vật thất nghiệp', 'Nhận 6 lần đổ xúc xắc tìm bảo vật.',
  'Mystery', 1, 2, { diceRolls: 6 });

// 4. THẺ MINIGAME (14 lá = 7 loại x 2)
addMini('MINI_01', 'Số gì đây', 'Tất cả cùng đổ xúc xắc: Điểm < Xu thì trừ xu về điểm; Điểm > Xu thì cộng thêm xu bằng điểm.', 'SoGiDay');
addMini('MINI_02', 'Số bé thưởng to', 'Tất cả cùng đổ xúc xắc: Người tung số nhỏ nhất nhận số xu bằng điểm đó từ mỗi người khác.', 'SoBeThuongTo');
addMini('MINI_03', 'Tài phú vô biên', 'Tất cả cùng đổ xúc xắc: Mỗi người nhận số xu bằng đúng điểm xúc xắc tung được.', 'TaiPhuVoBien');
addMini('MINI_04', 'Sấp hay ngửa', 'Tất cả cùng tung xu: Sấp (Nhận 3 xu từ ngân hàng), Ngửa (Nhận 1 lượt đổ xúc xắc bảo vật).', 'SapHayNgua');
addMini('MINI_05', 'Sao kê', 'Tất cả cùng tung xu: Sấp (Đi tù vào vòng sau), Ngửa (Mất toàn bộ số xu hiện có).', 'SaoKe');
addMini('MINI_06', 'Con số may mắn', 'Tất cả cùng đổ xúc xắc: Điểm 1 hoặc 6 (Nhận 3 lượt đổ xúc xắc), Điểm 2,3,4,5 (Mất hết số xu hiện có).', 'ConSoMayMan');
addMini('MINI_07', 'Ranh giới định mệnh', 'Tất cả cùng đổ xúc xắc: Điểm <= 3 (Nhận bấy nhiêu lượt đổ xúc xắc), Điểm > 3 (Đi tù vào vòng sau).', 'RanhGioiDinhMenh');

for (const d of all) byId.set(d.id, d);

export const CardCatalog = {
  get All(): readonly CardDef[] {
    return all;
  },

  get(id: string | null | undefined): CardDef | null {
    return id != null ? byId.get(id) ?? null : null;
  },

  /** 88 mã thẻ theo thứ tự trong bộ (chưa xáo). */
  standardDeckIds(): string[] {
    const ids: string[] = [];
    for (const d of all) for (let i = 0; i < d.copies; i++) ids.push(d.id);
    return ids;
  },
};
