// SleepBug DataNexus bridge.
// Loaded from game.js as: import './dn-sdk-minigame/dn-sdk';
// C# calls these handlers through WX.CallJSFunction("SleepBugDn", ...).
// Keep this file defensive: a tracking failure must never break the game.

import { SDK } from './index.js';

const LOG = '[SleepBugDN]';
const BACK_FLOW_DAY = 30;

// TODO(data-nexus): confirm against the official IAA event list.
// Current placeholder: AD_VIDEO_FINISH is the standard "video fully watched" event.
const AD_EVENT = 'AD_VIDEO_FINISH';

// TODO(data-nexus): confirm the integer ad_placement_name enum for the four placements.
// 0 means "not configured" and is omitted from the payload.
const AD_PLACEMENT = {
    'tide-double': 0,
    'morph-trial': 0,
    'tide-stamina': 0,
    'reward-box': 0,
    'signin-makeup': 0,
};

let sdk = null;
let identityStarted = false;
let identityApplied = false;
let cloudInited = false;
let cloudEnvIdCache = '';
const RANK_FUNCTION_NAME = 'sleepbugRank';

// Privacy gate: nothing may be collected before the user agrees.
// The popup is the official privacy component configured in the MP console;
// this file only triggers it and never draws UI.
let privacyGranted = false;
let privacyDenied = false;
let privacyRequested = false;
let pendingInitArgs = null;
let pendingIdentityArgs = null;

function log() {
    try {
        const args = Array.prototype.slice.call(arguments);
        console.log.apply(console, [LOG].concat(args));
    } catch (e) {
        // ignore
    }
}

function warn() {
    try {
        const args = Array.prototype.slice.call(arguments);
        console.warn.apply(console, [LOG].concat(args));
    } catch (e) {
        // ignore
    }
}

function toBool(value) {
    return value === true || value === 1 || value === '1' || value === 'true';
}

function safeFlush() {
    try {
        if (sdk && typeof sdk.flush === 'function') sdk.flush();
    } catch (e) {
        warn('flush failed', e);
    }
}

function isInited() {
    try {
        if (!sdk || typeof sdk.getInitResult !== 'function') return false;
        const result = sdk.getInitResult();
        return !!(result && result.inited);
    } catch (e) {
        warn('getInitResult failed', e);
        return false;
    }
}

// Ask once through the official component. Fail closed: if the API is missing
// (old base library / non-WeChat runtime) tracking stays off rather than
// collecting without consent.
function requestPrivacyOnce() {
    if (privacyGranted || privacyDenied || privacyRequested) return;

    if (typeof wx === 'undefined' || typeof wx.requirePrivacyAuthorize !== 'function') {
        privacyDenied = true;
        warn('requirePrivacyAuthorize unavailable, tracking disabled');
        return;
    }

    privacyRequested = true;

    try {
        wx.requirePrivacyAuthorize({
            success: function () {
                privacyRequested = false;
                privacyGranted = true;
                log('privacy authorized');
                drainPrivacyQueue();
            },
            fail: function (err) {
                privacyRequested = false;
                privacyDenied = true;
                warn('privacy authorization declined', err);
            },
        });
    } catch (e) {
        privacyRequested = false;
        privacyDenied = true;
        warn('requirePrivacyAuthorize exception', e);
    }
}

// Deferred init/identity from the C# boot sequence. Init always runs before
// identity, and identity is skipped if init failed.
function drainPrivacyQueue() {
    if (!privacyGranted) return;

    const initArgs = pendingInitArgs;
    pendingInitArgs = null;
    if (initArgs) doInit.apply(null, initArgs);

    const identityArgs = pendingIdentityArgs;
    pendingIdentityArgs = null;
    if (identityArgs && sdk) doRequestIdentity.apply(null, identityArgs);
}

// init(userActionSetId, secretKey, appid, debug)
function init(userActionSetId, secretKey, appid, debug) {
    if (sdk) return true;
    if (privacyDenied) return false;

    if (privacyGranted) return doInit(userActionSetId, secretKey, appid, debug);

    pendingInitArgs = [userActionSetId, secretKey, appid, debug];
    requestPrivacyOnce();
    return false;
}

function doInit(userActionSetId, secretKey, appid, debug) {
    if (sdk) return true;

    try {
        if (typeof wx === 'undefined' || !wx.createCanvas) {
            warn('wx unavailable, skip init');
            return false;
        }

        SDK.setDebug(!!debug);
        sdk = new SDK({
            user_action_set_id: Number(userActionSetId),
            secret_key: String(secretKey),
            appid: String(appid),
            // Game reports lifecycle events itself (see onAppStart below);
            // the SDK's own START_APP must stay off or the launch is double-counted.
            auto_track: false,
        });

        if (!isInited()) {
            warn('SDK init failed');
            sdk = null;
            return false;
        }

        sdk.onAppStart();
        safeFlush();
        log('SDK init ok');
        return true;
    } catch (e) {
        warn('init exception', e);
        sdk = null;
        return false;
    }
}

function applyIdentity(openid, isRegisterUser, isReactiveUser) {
    if (!sdk || identityApplied) return;

    try {
        const result = sdk.setOpenId(String(openid));
        if (!result || result.code !== 0) {
            warn('setOpenId failed', result);
            return;
        }

        identityApplied = true;

        // Contract: isRegisterUser === true means "this call created the user record
        // for the first time, so report REGISTER". If the cloud function uses the
        // opposite semantics ("already registered"), invert this condition.
        if (isRegisterUser) sdk.onRegister();

        if (isReactiveUser) {
            sdk.track('RE_ACTIVE', { backFlowDay: BACK_FLOW_DAY });
        }

        safeFlush();
        log('identity applied, register=' + !!isRegisterUser + ', reactive=' + !!isReactiveUser);
    } catch (e) {
        warn('applyIdentity exception', e);
    }
}

// Shared wx.cloud init guard: identity / rank both reuse cloudInited so
// wx.cloud.init runs at most once from this file.
function ensureCloudInited() {
    if (cloudInited) return true;
    if (typeof wx === 'undefined' || !wx.cloud || typeof wx.cloud.callFunction !== 'function') {
        return false;
    }
    try {
        if (cloudEnvIdCache) {
            wx.cloud.init({ env: String(cloudEnvIdCache), traceUser: true });
        } else {
            // Empty env id: rely on the AppID's default cloud environment.
            wx.cloud.init();
        }
    } catch (e) {
        // Already initialised elsewhere (e.g. C# WX.cloud) must not block callers.
        warn('wx.cloud.init exception, continue', e);
    }
    cloudInited = true;
    return true;
}

// requestIdentity(cloudFunctionName, cloudEnvId)
function requestIdentity(cloudFunctionName, cloudEnvId) {
    if (cloudEnvId && !cloudEnvIdCache) cloudEnvIdCache = String(cloudEnvId);
    if (identityStarted || identityApplied) return;
    if (privacyDenied) return;

    if (privacyGranted) {
        doRequestIdentity(cloudFunctionName, cloudEnvId);
        return;
    }

    // Called right after init() at boot: wait for the privacy decision instead
    // of dropping the request.
    pendingIdentityArgs = [cloudFunctionName, cloudEnvId];
    requestPrivacyOnce();
}

function doRequestIdentity(cloudFunctionName, cloudEnvId) {
    if (!sdk || identityStarted || identityApplied) return;

    try {
        if (typeof wx === 'undefined' || !wx.cloud || typeof wx.cloud.callFunction !== 'function') {
            warn('wx.cloud unavailable, identity skipped');
            return;
        }

        if (!isInited()) {
            warn('SDK not inited, identity skipped');
            return;
        }

        identityStarted = true;

        if (cloudEnvId && !cloudEnvIdCache) cloudEnvIdCache = String(cloudEnvId);
        if (!ensureCloudInited()) {
            warn('wx.cloud unavailable, identity skipped');
            return;
        }

        wx.cloud.callFunction({
            name: String(cloudFunctionName),
            data: {},
            success: function (res) {
                try {
                    let payload = res && res.result;
                    if (typeof payload === 'string') {
                        payload = JSON.parse(payload);
                    }
                    if (payload && payload.data && payload.data.openid) payload = payload.data;

                    if (!payload || !payload.openid) {
                        warn('identity response missing openid', payload);
                        identityStarted = false;
                        return;
                    }

                    applyIdentity(payload.openid, toBool(payload.isRegisterUser), toBool(payload.isReactiveUser));
                } catch (e) {
                    warn('identity success handler exception', e);
                    identityStarted = false;
                }
            },
            fail: function (err) {
                warn('cloud call failed', err);
                identityStarted = false;
            },
        });
    } catch (e) {
        warn('requestIdentity exception', e);
        identityStarted = false;
    }
}

// trackAdComplete(reason, revenueCents)
// revenueCents <= 0 means "unknown": do not send a fabricated amount.
function trackAdComplete(reason, revenueCents) {
    if (!sdk || !isInited()) return;

    try {
        const params = { ad_reason: String(reason) };

        const placement = AD_PLACEMENT[String(reason)];
        if (placement) params.ad_placement_name = placement;

        if (typeof revenueCents === 'number' && isFinite(revenueCents) && revenueCents > 0) {
            params.revenue = Math.round(revenueCents);
        }

        sdk.track(AD_EVENT, params);
        safeFlush();
    } catch (e) {
        warn('trackAdComplete exception', e);
    }
}

// trackEvent(eventName, payloadJson)
// Generic business event bridge (sign-in / rank etc.). Fail closed on bad payload.
function trackEvent(eventName, payload) {
    if (!sdk || !isInited() || !eventName) return;
    try {
        let params = payload;
        if (typeof params === 'string') {
            params = params ? JSON.parse(params) : {};
        }
        if (!params || typeof params !== 'object') params = {};
        sdk.track(String(eventName), params);
        safeFlush();
    } catch (e) {
        warn('trackEvent exception', e);
    }
}

// uploadRank(payloadJson)
// One-way upload to sleepbugRank; failures only warn and never block gameplay.
function uploadRank(payloadJson) {
    try {
        if (typeof wx === 'undefined' || !wx.cloud || !ensureCloudInited()) {
            warn('wx.cloud unavailable, uploadRank skipped');
            return;
        }
        let params = payloadJson;
        if (typeof params === 'string') params = params ? JSON.parse(params) : {};
        if (!params || typeof params !== 'object') params = {};
        const data = Object.assign({ action: 'upload' }, params);
        wx.cloud.callFunction({
            name: RANK_FUNCTION_NAME,
            data: data,
            success: function (res) {
                log('uploadRank ok', res && res.result);
            },
            fail: function (err) {
                warn('uploadRank fail', err);
            },
        });
    } catch (e) {
        warn('uploadRank exception', e);
    }
}

// fetchRank(metric, topN, callback)
// callback(payload) receives the parsed res.result object, or an empty result
// on failure so C# can fall back to local placeholder rows.
function fetchRank(metric, topN, callback) {
    let replied = false;
    function deliver(payload) {
        if (replied) return;
        replied = true;
        try {
            if (typeof callback === 'function') {
                callback(payload);
            }
        } catch (e) {
            warn('fetchRank callback exception', e);
        }
    }
    function emptyResult() {
        return { rows: [], myOpenid: '', myRank: 0, myScore: 0 };
    }

    try {
        if (typeof wx === 'undefined' || !wx.cloud || !ensureCloudInited()) {
            warn('wx.cloud unavailable, fetchRank skipped');
            deliver(emptyResult());
            return;
        }
        const n = Number(topN);
        const limit = Number.isFinite(n) && n > 0 ? Math.min(100, Math.floor(n)) : 100;
        wx.cloud.callFunction({
            name: RANK_FUNCTION_NAME,
            data: { action: 'fetch', metric: String(metric || ''), topN: limit },
            success: function (res) {
                try {
                    let payload = res && res.result;
                    if (typeof payload === 'string') {
                        payload = payload ? JSON.parse(payload) : {};
                    }
                    if (payload && payload.data && payload.data.rows) payload = payload.data;
                    if (!payload || !Array.isArray(payload.rows)) {
                        deliver(emptyResult());
                        return;
                    }
                    deliver({
                        rows: payload.rows,
                        myOpenid: payload.myOpenid || '',
                        myRank: Number(payload.myRank) || 0,
                        myScore: Number(payload.myScore) || 0,
                    });
                } catch (e) {
                    warn('fetchRank success handler exception', e);
                    deliver(emptyResult());
                }
            },
            fail: function (err) {
                warn('fetchRank fail', err);
                deliver(emptyResult());
            },
        });
    } catch (e) {
        warn('fetchRank exception', e);
        deliver(emptyResult());
    }
}

const root = typeof GameGlobal !== 'undefined' ? GameGlobal : globalThis;
root.SleepBugDn = {
    init: init,
    requestIdentity: requestIdentity,
    trackAdComplete: trackAdComplete,
    trackEvent: trackEvent,
    uploadRank: uploadRank,
    fetchRank: fetchRank,
};
