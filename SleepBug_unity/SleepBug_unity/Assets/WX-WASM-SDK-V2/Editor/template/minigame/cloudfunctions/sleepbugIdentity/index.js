const cloud = require('wx-server-sdk');
const crypto = require('crypto');

cloud.init({ env: cloud.DYNAMIC_CURRENT_ENV });

const db = cloud.database();
const _ = db.command;
const COLLECTION = 'users';
const RANK_COLLECTION = 'rank';
const UID_COLLECTION = 'uids';
const BACK_FLOW_MS = 30 * 24 * 60 * 60 * 1000;

const UID_PREFIX = 'DG';
const UID_DIGITS = 8;
const UID_ALLOC_RETRIES = 10;
const NICKNAME_MIN = 2;
const NICKNAME_MAX = 12;
const DAY_MS = 24 * 60 * 60 * 1000;
const WEEK_MS = 7 * DAY_MS;
const BEIJING_OFFSET_MS = 8 * 60 * 60 * 1000;

function toMillis(value) {
  if (value === null || value === undefined) return null;
  if (value instanceof Date) {
    const t = value.getTime();
    return Number.isNaN(t) ? null : t;
  }
  if (typeof value === 'number') {
    return Number.isFinite(value) ? value : null;
  }
  if (typeof value === 'string') {
    const t = Date.parse(value);
    return Number.isNaN(t) ? null : t;
  }
  if (typeof value === 'object') {
    if (typeof value.$date === 'number') return value.$date;
    if (value.$date) {
      const t = new Date(value.$date).getTime();
      return Number.isNaN(t) ? null : t;
    }
  }
  return null;
}

async function findUser(openid) {
  const res = await db.collection(COLLECTION).where({ openid }).limit(1).get();
  return res.data && res.data.length > 0 ? res.data[0] : null;
}

// 资料流程可能在默认身份流程之前/之后被调用：找不到用户时按默认字段补建一条。
async function ensureUserRecord(openid, appid, unionid) {
  let user = null;
  try {
    user = await findUser(openid);
  } catch (err) {
    console.warn('[sleepbugIdentity] 资料流程查询用户失败，尝试补建:', err);
  }
  if (user) return user;

  const newUser = {
    openid,
    appid: appid || '',
    unionid: unionid || '',
    createdAt: db.serverDate(),
    lastLoginAt: db.serverDate(),
  };
  try {
    await db.collection(COLLECTION).add({ data: newUser });
  } catch (err) {
    try {
      await db.createCollection(COLLECTION);
      await db.collection(COLLECTION).add({ data: newUser });
    } catch (err2) {
      console.warn('[sleepbugIdentity] 资料流程补建用户失败:', err2);
    }
  }
  try {
    return await findUser(openid);
  } catch (err) {
    console.warn('[sleepbugIdentity] 资料流程回查用户失败:', err);
    return null;
  }
}

// ——————————————————— 昵称规范化与校验 ———————————————————

function isForbiddenCodepoint(cp) {
  if (cp < 0x20) return true; // C0 控制字符
  if (cp >= 0x7f && cp <= 0x9f) return true; // DEL / C1 控制字符
  if (cp >= 0xd800 && cp <= 0xdfff) return true; // 孤立代理项
  if (cp === 0x00ad || cp === 0x061c || cp === 0x180e) return true;
  if (cp >= 0x200b && cp <= 0x200f) return true; // 零宽 / LRM / RLM
  if (cp >= 0x202a && cp <= 0x202e) return true; // 双向嵌入 / 覆盖
  if (cp === 0x2028 || cp === 0x2029) return true; // 行 / 段分隔符
  if (cp >= 0x2060 && cp <= 0x206f) return true; // WJ / 不可见运算符 / 双向隔离
  if (cp === 0xfeff) return true; // BOM / 零宽不换行空格
  return false;
}

function normalizeNickname(raw) {
  if (typeof raw !== 'string') return '';
  let out = '';
  for (const ch of Array.from(raw)) {
    const cp = ch.codePointAt(0);
    if (isForbiddenCodepoint(cp)) continue;
    out += ch;
  }
  return out.trim();
}

function countCodepoints(str) {
  return Array.from(str || '').length;
}

// ——————————————————— 北京时间自然周（固定 UTC+8，不用运行环境本地时区） ———————————————————

function getNextWeekResetAt(nowMs) {
  const bjMs = nowMs + BEIJING_OFFSET_MS;
  const bjDow = new Date(bjMs).getUTCDay(); // 0=周日 ... 6=周六（北京墙钟）
  const daysSinceMonday = (bjDow + 6) % 7;
  const bjDayStart = Math.floor(bjMs / DAY_MS) * DAY_MS;
  const bjMondayStart = bjDayStart - daysSinceMonday * DAY_MS;
  const bjNextMondayStart = bjMondayStart + WEEK_MS;
  return bjNextMondayStart - BEIJING_OFFSET_MS;
}

function isUsedThisWeek(lastNicknameAt, nowMs) {
  if (!lastNicknameAt || lastNicknameAt <= 0) return false;
  const weekResetAt = getNextWeekResetAt(nowMs);
  const weekStartAt = weekResetAt - WEEK_MS;
  return lastNicknameAt >= weekStartAt && lastNicknameAt < weekResetAt;
}

// ——————————————————— UID 分配（DG + 8 位数字，uids 集合 _id 原子占位防重） ———————————————————

function randomUidDigits() {
  let n;
  if (typeof crypto.randomInt === 'function') {
    n = crypto.randomInt(0, 100000000);
  } else {
    n = crypto.randomBytes(4).readUInt32BE(0) % 100000000;
  }
  return String(n).padStart(UID_DIGITS, '0');
}

async function tryAddUidSlot(uid, openid, createIfMissing) {
  try {
    await db.collection(UID_COLLECTION).add({
      data: {
        _id: uid,
        openid,
        createdAt: db.serverDate(),
      },
    });
    return true;
  } catch (err) {
    if (createIfMissing) {
      try {
        await db.createCollection(UID_COLLECTION);
      } catch (createErr) {
        // 集合已存在或无权限时忽略，下面再试一次 add 判断是否真的撞 _id。
      }
      try {
        await db.collection(UID_COLLECTION).add({
          data: {
            _id: uid,
            openid,
            createdAt: db.serverDate(),
          },
        });
        return true;
      } catch (err2) {
        return false;
      }
    }
    return false;
  }
}

async function claimUidForUser(user, uid) {
  const condition = {
    _id: user._id,
    uid: typeof user.uid === 'string' && user.uid === '' ? '' : _.exists(false),
  };
  const res = await db.collection(COLLECTION).where(condition).update({
    data: {
      uid,
      uidCreatedAt: db.serverDate(),
    },
  });
  return !!(res && res.stats && res.stats.updated === 1);
}

async function allocateUid(openid, user) {
  let currentUser = user;
  let allowCreateCollection = true;
  for (let i = 0; i < UID_ALLOC_RETRIES; i++) {
    const candidate = UID_PREFIX + randomUidDigits();
    const claimedSlot = await tryAddUidSlot(candidate, openid, allowCreateCollection);
    if (!claimedSlot) {
      // 只有第一次失败可能是集合尚未创建；后续失败按 _id 碰撞继续重试。
      allowCreateCollection = false;
      continue;
    }
    allowCreateCollection = false;

    let bound = false;
    try {
      bound = await claimUidForUser(currentUser, candidate);
    } catch (err) {
      console.warn('[sleepbugIdentity] 写入用户 uid 失败:', err);
    }
    if (bound) return candidate;

    // 并发竞争或写入失败：释放占位再回查，若别的请求已绑定 UID 则直接复用。
    try {
      await db.collection(UID_COLLECTION).doc(candidate).remove();
    } catch (err) {
      console.warn('[sleepbugIdentity] 释放 UID 占位失败:', err);
    }
    try {
      const fresh = await findUser(openid);
      if (fresh) {
        if (typeof fresh.uid === 'string' && fresh.uid) return fresh.uid;
        currentUser = fresh;
      }
    } catch (err) {
      console.warn('[sleepbugIdentity] UID 冲突后回查用户失败:', err);
    }
  }
  return '';
}

// 老昵称从 rank.nickname 懒迁移到 users.nickname：系统搬运，不写 lastNicknameAt、不占次数。
async function migrateLegacyNickname(openid, user) {
  try {
    const res = await db.collection(RANK_COLLECTION).where({ openid }).limit(1).get();
    const row = res.data && res.data.length > 0 ? res.data[0] : null;
    const legacy = row && typeof row.nickname === 'string' ? row.nickname.trim() : '';
    if (!legacy) return '';
    try {
      await db.collection(COLLECTION).doc(user._id).update({
        data: { nickname: legacy },
      });
    } catch (err) {
      console.warn('[sleepbugIdentity] 懒迁移昵称写入 users 失败，不阻断资料返回:', err);
    }
    return legacy;
  } catch (err) {
    console.warn('[sleepbugIdentity] 懒迁移查询 rank 失败，不阻断资料返回:', err);
    return '';
  }
}

function profileFailure(code, message, uid, nickname, lastNicknameAt, remaining, weekResetAt) {
  return {
    ok: false,
    changed: false,
    code,
    message,
    uid: uid || '',
    nickname: nickname || '',
    lastNicknameAt: lastNicknameAt || 0,
    remaining: remaining === 1 ? 1 : 0,
    weekResetAt: weekResetAt || 0,
  };
}

async function handleGetProfile(openid, appid, unionid) {
  const user = await ensureUserRecord(openid, appid, unionid);
  if (!user) {
    return profileFailure('uid_unavailable', '无法读取用户资料，请稍后重试', '', '', 0, 0, getNextWeekResetAt(Date.now()));
  }

  let uid = typeof user.uid === 'string' ? user.uid : '';
  if (!uid) {
    uid = await allocateUid(openid, user);
    if (!uid) {
      return profileFailure('uid_unavailable', 'UID 分配失败，请稍后重试', '', '', 0, 0, getNextWeekResetAt(Date.now()));
    }
    user.uid = uid;
  }

  let nickname = typeof user.nickname === 'string' ? user.nickname : '';
  if (!nickname) {
    nickname = await migrateLegacyNickname(openid, user);
  }

  const nowMs = Date.now();
  const lastNicknameAt = toMillis(user.lastNicknameAt) || 0;
  const weekResetAt = getNextWeekResetAt(nowMs);
  const remaining = isUsedThisWeek(lastNicknameAt, nowMs) ? 0 : 1;
  return {
    ok: true,
    uid,
    nickname,
    lastNicknameAt,
    remaining,
    weekResetAt,
  };
}

async function handleUpdateNickname(openid, evt, appid, unionid) {
  const raw = evt && typeof evt.nickname === 'string' ? evt.nickname : '';
  const nickname = normalizeNickname(raw);
  const len = countCodepoints(nickname);
  if (len < NICKNAME_MIN || len > NICKNAME_MAX) {
    return profileFailure(
      'invalid_nickname',
      '昵称需为 2~12 个字符',
      '',
      '',
      0,
      0,
      getNextWeekResetAt(Date.now())
    );
  }

  let user = await ensureUserRecord(openid, appid, unionid);
  if (!user) {
    return profileFailure('uid_unavailable', '无法读取用户资料，请稍后重试', '', '', 0, 0, getNextWeekResetAt(Date.now()));
  }

  let uid = typeof user.uid === 'string' ? user.uid : '';
  if (!uid) {
    uid = await allocateUid(openid, user);
    if (!uid) {
      return profileFailure('uid_unavailable', 'UID 分配失败，请稍后重试', '', '', 0, 0, getNextWeekResetAt(Date.now()));
    }
    try {
      const fresh = await findUser(openid);
      if (fresh) user = fresh;
    } catch (err) {
      console.warn('[sleepbugIdentity] uid 分配后回查用户失败:', err);
    }
  }

  for (let attempt = 0; attempt < 2; attempt++) {
    const currentNickname = typeof user.nickname === 'string' ? user.nickname : '';
    const lastNicknameAt = toMillis(user.lastNicknameAt) || 0;
    const nowMs = Date.now();
    const weekResetAt = getNextWeekResetAt(nowMs);
    const used = isUsedThisWeek(lastNicknameAt, nowMs);
    const remaining = used ? 0 : 1;

    if (normalizeNickname(currentNickname) === nickname) {
      return {
        ok: true,
        changed: false,
        code: 'unchanged',
        message: '昵称未修改',
        uid,
        nickname: currentNickname,
        lastNicknameAt,
        remaining,
        weekResetAt,
      };
    }

    if (used) {
      return {
        ok: false,
        changed: false,
        code: 'weekly_limit',
        message: '本周昵称已修改，下周一起可再改',
        uid,
        nickname: currentNickname,
        lastNicknameAt,
        remaining: 0,
        weekResetAt,
      };
    }

    try {
      const condition = {
        _id: user._id,
        openid,
        lastNicknameAt: user.lastNicknameAt === undefined || user.lastNicknameAt === null
          ? _.exists(false)
          : user.lastNicknameAt,
      };
      const res = await db.collection(COLLECTION).where(condition).update({
        data: {
          nickname,
          lastNicknameAt: nowMs,
        },
      });
      if (res && res.stats && res.stats.updated === 1) {
        return {
          ok: true,
          changed: true,
          code: '',
          message: '昵称已更新',
          uid,
          nickname,
          lastNicknameAt: nowMs,
          remaining: 0,
          weekResetAt,
        };
      }
      // 条件更新未命中：可能被并发改名抢先，回查后按最新状态再判一次。
      try {
        const fresh = await findUser(openid);
        if (fresh) user = fresh;
      } catch (err) {
        console.warn('[sleepbugIdentity] updateNickname 条件未命中后回查失败:', err);
      }
    } catch (err) {
      console.warn('[sleepbugIdentity] updateNickname 写入失败:', err);
      break;
    }
  }

  const nowMs = Date.now();
  const weekResetAt = getNextWeekResetAt(nowMs);
  let currentNickname = '';
  let lastNicknameAt = 0;
  try {
    const fresh = await findUser(openid);
    if (fresh) user = fresh;
  } catch (err) {
    console.warn('[sleepbugIdentity] updateNickname 结束时回查失败:', err);
  }
  if (user) {
    currentNickname = typeof user.nickname === 'string' ? user.nickname : '';
    lastNicknameAt = toMillis(user.lastNicknameAt) || 0;
  }
  if (isUsedThisWeek(lastNicknameAt, nowMs)) {
    return {
      ok: false,
      changed: false,
      code: 'weekly_limit',
      message: '本周昵称已修改，下周一起可再改',
      uid,
      nickname: currentNickname,
      lastNicknameAt,
      remaining: 0,
      weekResetAt,
    };
  }
  return profileFailure(
    'uid_unavailable',
    '保存失败，请稍后重试',
    uid,
    currentNickname,
    lastNicknameAt,
    isUsedThisWeek(lastNicknameAt, nowMs) ? 0 : 1,
    weekResetAt
  );
}

async function handleExistingUser(openid, appid, unionid, user) {
  const lastLoginMs = toMillis(user.lastLoginAt);
  const isReactiveUser = lastLoginMs !== null && Date.now() - lastLoginMs >= BACK_FLOW_MS;

  try {
    await db.collection(COLLECTION).doc(user._id).update({
      data: {
        lastLoginAt: db.serverDate(),
        appid: appid || '',
        unionid: unionid || '',
      },
    });
  } catch (err) {
    console.warn('[sleepbugIdentity] 刷新 lastLoginAt 失败，不影响身份结果:', err);
  }

  return { openid, isRegisterUser: false, isReactiveUser };
}

exports.main = async (event, context) => {
  const wxContext = cloud.getWXContext();
  const openid = wxContext.OPENID;
  const appid = wxContext.APPID;
  const unionid = wxContext.UNIONID;
  const evt = event || {};
  const action = typeof evt.action === 'string' ? evt.action : '';

  if (!openid) {
    console.warn('[sleepbugIdentity] getWXContext 未返回 OPENID');
    if (action === 'getProfile' || action === 'updateNickname') {
      return profileFailure('uid_unavailable', '无法获取用户身份', '', '', 0, 0, getNextWeekResetAt(Date.now()));
    }
    return { openid: '', isRegisterUser: false, isReactiveUser: false };
  }

  if (action === 'getProfile') {
    try {
      return await handleGetProfile(openid, appid, unionid);
    } catch (err) {
      console.warn('[sleepbugIdentity] getProfile 异常:', err);
      return profileFailure('uid_unavailable', '资料服务暂不可用，请稍后重试', '', '', 0, 0, getNextWeekResetAt(Date.now()));
    }
  }

  if (action === 'updateNickname') {
    try {
      return await handleUpdateNickname(openid, evt, appid, unionid);
    } catch (err) {
      console.warn('[sleepbugIdentity] updateNickname 异常:', err);
      return profileFailure('uid_unavailable', '资料服务暂不可用，请稍后重试', '', '', 0, 0, getNextWeekResetAt(Date.now()));
    }
  }

  // 无 action：保留现有身份流程（SleepBugTrack.RequestIdentity 依赖 openid / isRegisterUser / isReactiveUser）。
  const user = await findUser(openid);
  if (user) {
    return handleExistingUser(openid, appid, unionid, user);
  }

  const newUser = {
    openid,
    appid: appid || '',
    unionid: unionid || '',
    createdAt: db.serverDate(),
    lastLoginAt: db.serverDate(),
  };

  try {
    await db.collection(COLLECTION).add({ data: newUser });
    return { openid, isRegisterUser: true, isReactiveUser: false };
  } catch (err) {
    console.warn('[sleepbugIdentity] add 失败，尝试自动建集合并重试:', err);
    // 首次部署集合尚未创建时自动建集合，再 add 重试一次；集合已存在 / 无权限则忽略。
    try {
      await db.createCollection(COLLECTION);
      await db.collection(COLLECTION).add({ data: newUser });
      return { openid, isRegisterUser: true, isReactiveUser: false };
    } catch (err2) {
      console.warn('[sleepbugIdentity] 自动建集合 / 重试 add 失败，不影响身份结果:', err2);
    }

    // 并发首次调用可能同时 add，撞唯一索引后回查：查到按老用户处理。
    let existing = null;
    try {
      existing = await findUser(openid);
    } catch (err3) {
      console.warn('[sleepbugIdentity] 回查用户失败，不影响身份结果:', err3);
    }
    if (!existing) {
      return { openid, isRegisterUser: false, isReactiveUser: false };
    }
    return handleExistingUser(openid, appid, unionid, existing);
  }
};
