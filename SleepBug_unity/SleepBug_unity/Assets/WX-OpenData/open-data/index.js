/* eslint-disable indent */
import { getFriendRankData } from './data/index';
import getFriendRankXML from './render/tpls/friendRank';
import getFriendRankStyle from './render/styles/friendRank';
import getTipsXML from './render/tpls/tips';
import getTipsStyle from './render/styles/tips';
import { showLoading } from './loading';
const Layout = requirePlugin('Layout').default;
const RANK_LIST_MAX = 99;
const sharedCanvas = wx.getSharedCanvas();
const sharedContext = sharedCanvas.getContext('2d');
const MessageType = {
    WX_RENDER: 'WXRender',
    WX_DESTROY: 'WXDestroy',
    WX_SHOW: 'WXShow',
    SHOW_FRIENDS_RANK: 'showFriendsRank',
};

const initOpenDataCanvas = async (data) => {
    Layout.updateViewPort({
        x: data.x / data.devicePixelRatio,
        y: data.y / data.devicePixelRatio,
        width: data.width / data.devicePixelRatio,
        height: data.height / data.devicePixelRatio,
    });
};

function LayoutWithTplAndStyle(xml, style) {
    Layout.clear();
    Layout.init(xml, style);
    Layout.layout(sharedContext);
}

function renderTips(tips = '') {
    LayoutWithTplAndStyle(getTipsXML({
        tips,
    }), getTipsStyle({
        width: sharedCanvas.width,
        height: sharedCanvas.height,
    }));
}

// 好友榜（深度 / 水滴 / 清理 × 日 / 周 / 月）
async function renderFriendsRank(req) {
    showLoading();
    try {
        const metric = req.metric || 'depth';
        const period = req.period || 'day';
        const key = req.key || 'sleep_depth';
        const unit = req.unit || '';
        const raw = await getFriendRankData(key, metric, period);
        const data = (raw || []).slice(0, RANK_LIST_MAX);
        if (!data.length) {
            renderTips('还没有好友上浮，你先游到前面去');
            return;
        }
        const hasSelf = data.some((item) => item.isSelf);
        const footer = hasSelf ? '' : '没上榜';
        LayoutWithTplAndStyle(getFriendRankXML({
            data,
            unit,
            footer,
        }), getFriendRankStyle({
            width: sharedCanvas.width,
            height: sharedCanvas.height,
            hasFooter: !!footer,
        }));
    }
    catch (e) {
        console.error('renderFriendsRank error', e);
        renderTips('排名没跟上，稍后再试');
    }
}

function main() {
    wx.onMessage((data) => {
        console.log('[WX OpenData] onMessage', data);
        if (typeof data === 'string') {
            try {
                data = JSON.parse(data);
            }
            catch (e) {
                console.error('[WX OpenData] onMessage data is not a object');
                return;
            }
        }
        switch (data.type) {
            case MessageType.WX_RENDER:
                // ShowOpenData 会立刻 hook 主域纹理；必须同步画一帧，否则 sharedCanvas 未就绪 → 花屏/黑块
                initOpenDataCanvas(data);
                showLoading();
                break;
            case MessageType.WX_DESTROY:
                try { Layout.clearAll(); } catch (e) { /* ignore */ }
                try {
                    sharedContext.clearRect(0, 0, sharedCanvas.width, sharedCanvas.height);
                } catch (e) { /* ignore */ }
                break;
            case MessageType.WX_SHOW:
                Layout.repaint();
                break;
            case MessageType.SHOW_FRIENDS_RANK:
                renderFriendsRank(data);
                break;
            default:
                console.error(`[WX OpenData] onMessage type 「${data.type}」 is not supported`);
                break;
        }
    });
}
main();
