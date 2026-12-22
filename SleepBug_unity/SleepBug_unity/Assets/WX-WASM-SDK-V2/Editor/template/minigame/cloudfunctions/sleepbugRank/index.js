const cloud = require('wx-server-sdk');

cloud.init({ env: cloud.DYNAMIC_CURRENT_ENV });

const db = cloud.database();
const _ = db.command;
const COLLECTION = 'rank';
const METRICS = ['depth', 'droplets', 'cleanup', 'tide'];
const DEFAULT_TOP_N = 100;
const MAX_TOP_N = 100;

function normalizeMetric(metric) {
  const key = typeof metric === 'string' ? metric : '';
  return METRICS.indexOf(key) >= 0 ? key : '';
}

function normalizeScore(value) {
  const n = Number(value);
  if (!Number.isFinite(n) || n <= 0) return 0;
  return Math.floor(n);
}

function emptyFetch(openid) {
  return {
    rows: [],
    myOpenid: openid || '',
    myRank: 0,
    myScore: 0,
  };
}

async function findRankDoc(openid) {
  const res = await db.collection(COLLECTION).where({ openid }).limit(1).get();
  return res.data && res.data.length > 0 ? res.data[0] : null;
}

// droplets 存当前余额（覆盖写，消费会下降）；depth/cleanup/tide 存历史最高（Max），绝不累加。
async function upsertOnce(openid, metric, score, nickname, avatar) {
  const existing = await findRankDoc(openid);
  if (existing) {
    const update = { updatedAt: db.serverDate() };
    update[metric] = metric === 'droplets'
      ? score
      : Math.max(normalizeScore(existing[metric]), score);
    // 客户端未传（空字符串/缺省）不覆盖已有昵称头像。
    if (nickname) update.nickname = nickname;
    if (avatar) update.avatar = avatar;
    await db.collection(COLLECTION).doc(existing._id).update({ data: update });
    return true;
  }

  const doc = {
    openid,
    nickname: nickname || '',
    avatar: avatar || '',
    depth: 0,
    droplets: 0,
    cleanup: 0,
    tide: 0,
    updatedAt: db.serverDate(),
  };
  doc[metric] = score;
  await db.collection(COLLECTION).add({ data: doc });
  return true;
}

async function handleUpload(openid, event) {
  const metric = normalizeMetric(event.metric);
  if (!metric) {
    console.warn('[sleepbugRank] upload 非法 metric:', event.metric);
    return { openid, ok: false };
  }
  const score = normalizeScore(event.score);
  const nickname = typeof event.nickname === 'string' ? event.nickname.trim() : '';
  const avatar = typeof event.avatarUrl === 'string' ? event.avatarUrl.trim() : '';

  try {
    await upsertOnce(openid, metric, score, nickname, avatar);
    return { openid, ok: true };
  } catch (err) {
    console.warn('[sleepbugRank] upload 失败，尝试自动建集合并重试:', err);
    // 首次部署集合尚未创建时自动建集合，再重试一次；再失败只 warn 不抛错阻断。
    try {
      await db.createCollection(COLLECTION);
      await upsertOnce(openid, metric, score, nickname, avatar);
      return { openid, ok: true };
    } catch (err2) {
      console.warn('[sleepbugRank] 自动建集合 / 重试 upload 失败:', err2);
      return { openid, ok: false };
    }
  }
}

async function handleFetch(openid, event) {
  const metric = normalizeMetric(event.metric);
  if (!metric) {
    console.warn('[sleepbugRank] fetch 非法 metric:', event.metric);
    return emptyFetch(openid);
  }

  let topN = Number(event.topN);
  if (!Number.isFinite(topN) || topN <= 0) topN = DEFAULT_TOP_N;
  topN = Math.min(MAX_TOP_N, Math.floor(topN));

  try {
    // 只排有成绩（>0）的玩家，排序与名次全部在服务端计算。
    const res = await db.collection(COLLECTION)
      .where({ [metric]: _.gt(0) })
      .orderBy(metric, 'desc')
      .limit(topN)
      .get();

    const rows = (res.data || []).map((doc) => ({
      openid: doc.openid || '',
      nickname: doc.nickname || '',
      avatar: doc.avatar || '',
      score: normalizeScore(doc[metric]),
    }));

    let myScore = 0;
    let myRank = 0;
    try {
      const mine = await findRankDoc(openid);
      if (mine) {
        myScore = normalizeScore(mine[metric]);
        if (myScore > 0) {
          const counted = await db.collection(COLLECTION)
            .where({ [metric]: _.gt(myScore) })
            .count();
          const higher = counted && Number.isFinite(counted.total) ? counted.total : 0;
          myRank = higher + 1;
        }
      }
    } catch (mineErr) {
      console.warn('[sleepbugRank] fetch 查询本人名次失败，按无成绩返回:', mineErr);
      myScore = 0;
      myRank = 0;
    }

    return {
      rows,
      myOpenid: openid,
      myRank,
      myScore,
    };
  } catch (err) {
    console.warn('[sleepbugRank] fetch 失败，返回空榜:', err);
    return emptyFetch(openid);
  }
}

exports.main = async (event, context) => {
  const wxContext = cloud.getWXContext();
  const openid = wxContext.OPENID;
  const evt = event || {};

  if (!openid) {
    console.warn('[sleepbugRank] getWXContext 未返回 OPENID');
    if (evt.action === 'upload') return { openid: '', ok: false };
    return emptyFetch('');
  }

  if (evt.action === 'upload') {
    return handleUpload(openid, evt);
  }
  if (evt.action === 'fetch') {
    return handleFetch(openid, evt);
  }

  console.warn('[sleepbugRank] 未知 action:', evt.action);
  return emptyFetch(openid);
};
