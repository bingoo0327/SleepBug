/* eslint-disable no-param-reassign */
import { promisify } from './utils';
const getFriendCloudStorage = promisify(wx.getFriendCloudStorage);
const getUserInfo = promisify(wx.getUserInfo);

const SHIFT_MS = 8 * 3600 * 1000;

/**
 * 取用户信息（用于标记自己行）。
 */
export function getSelfData() {
    return getUserInfo({
        openIdList: ['selfOpenId'],
    }).then((res) => (res && res.data && res.data[0]) || {});
}
let getSelfPromise;

/**
 * 当前周期窗口的起始 Unix 秒（北京时间口径：日 0 点 / 周一 0 点 / 月初 1 日 0 点）。
 * 开放数据域据此过滤旧周期数据，保证日/周/月榜不串档。
 */
export function windowStartSec(period) {
    const now = Date.now();
    const bj = new Date(now + SHIFT_MS); // 用 UTC 字段读取北京墙上时间
    const y = bj.getUTCFullYear();
    const m = bj.getUTCMonth();
    const d = bj.getUTCDate();
    let startUtcMs;
    if (period === 'day') {
        startUtcMs = Date.UTC(y, m, d) - SHIFT_MS;
    }
    else if (period === 'week') {
        const dow = bj.getUTCDay(); // 0 周日 … 6 周六
        const off = (dow + 6) % 7;  // 周一为一周起点
        startUtcMs = Date.UTC(y, m, d - off) - SHIFT_MS;
    }
    else {
        startUtcMs = Date.UTC(y, m, 1) - SHIFT_MS;
    }
    return Math.floor(startUtcMs / 1000);
}

function parseSource(item) {
    try {
        return JSON.parse(item.KVDataList[0].value);
    }
    catch (e) {
        return null;
    }
}

/**
 * 获取好友榜数据（按指标 key + 周期窗口）。
 * value 结构：{ wxgame: {score, update_time}, stats: { day:{v,ts}, week:{v,ts}, month:{v,ts} } }
 */
export function getFriendRankData(key, metric, period, needMarkSelf = true) {
    console.log('[WX OpenData] getFriendRankData key=', key, 'metric=', metric, 'period=', period);
    return getFriendCloudStorage({
        keyList: [key],
    }).then((res) => {
        const startSec = windowStartSec(period);
        const raw = (res && res.data) || [];
        const mapped = [];
        raw.forEach((item) => {
            if (!item || !item.KVDataList || !item.KVDataList.length) return;
            const source = parseSource(item);
            if (!source) return;
            let stat = source.stats && source.stats[period];
            // 兼容只有 wxgame 的旧数据：仅月榜兜底
            if (!stat && source.wxgame && period === 'month') {
                stat = { v: source.wxgame.score, ts: source.wxgame.update_time };
            }
            if (!stat) return;
            const ts = Number(stat.ts || 0);
            if (!(ts >= startSec)) return; // 旧周期数据不上当前周期榜
            mapped.push({
                nickname: item.nickname || '',
                avatarUrl: item.avatarUrl || '',
                openid: item.openid || '',
                score: Number(stat.v || 0),
                isSelf: false,
            });
        });
        mapped.sort((a, b) => b.score - a.score);
        if (!needMarkSelf) return mapped;
        getSelfPromise = getSelfPromise || getSelfData();
        return getSelfPromise.then((userInfo) => {
            const selfAvatar = userInfo && userInfo.avatarUrl;
            if (selfAvatar) {
                mapped.forEach((it) => {
                    if (it.avatarUrl === selfAvatar) it.isSelf = true;
                });
            }
            return mapped;
        });
    });
}
