const cloud = require('wx-server-sdk');

cloud.init({ env: cloud.DYNAMIC_CURRENT_ENV });

const db = cloud.database();
const COLLECTION = 'users';
const BACK_FLOW_MS = 30 * 24 * 60 * 60 * 1000;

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

  if (!openid) {
    console.warn('[sleepbugIdentity] getWXContext 未返回 OPENID');
    return { openid: '', isRegisterUser: false, isReactiveUser: false };
  }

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
