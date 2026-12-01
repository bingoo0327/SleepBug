/* eslint-disable indent */
import { getFriendRankData, getGroupFriendsRankData, setUserRecord } from './data/index';
import getFriendRankXML from './render/tpls/friendRank';
import getFriendRankStyle from './render/styles/friendRank';
import getTipsXML from './render/tpls/tips';
import getTipsStyle from './render/styles/tips';
import { showLoading } from './loading';
const Layout = requirePlugin('Layout').default;
const RANK_KEY = 'cleanup_total';
/** 好友/群榜最多展示前 N 名（可上下滑动查看） */
const RANK_LIST_MAX = 30;
const sharedCanvas = wx.getSharedCanvas();
const sharedContext = sharedCanvas.getContext('2d');
const MessageType = {
    WX_RENDER: 'WXRender',
    WX_DESTROY: 'WXDestroy',
    WX_SHOW: 'WXShow',
    SHOW_FRIENDS_RANK: 'showFriendsRank',
    SHOW_GROUP_FRIENDS_RANK: 'showGroupFriendsRank',
    SET_USER_RECORD: 'setUserRecord',
};
/**
 * 绑定邀请好友事件
 * 温馨提示，这里仅仅是示意，请注意修改 shareMessageToFriend 参数
 */
const initShareEvents = () => {
    // 旧模板有 shareToBtn；新行模板已去掉分享钮，无节点则跳过
    const shareBtnList = Layout.getElementsByClassName('shareToBtn');
    if (!shareBtnList || !shareBtnList.length) return;
    shareBtnList.forEach((item) => {
        item.on('click', () => {
            if (item.dataset.isSelf === 'false') {
                wx.shareMessageToFriend({
                    openId: item.dataset.id,
                    title: '一起清理海洋漂浮物吧',
                    imageUrl: 'open-data/render/image/shareBg.png',
                });
            }
        });
    });
};
/**
 * 初始化开放域，主要是使得 Layout 能够正确处理跨引擎的事件处理
 * 如果游戏里面有移动开放数据域对应的 RawImage，也需要抛事件过来执行Layout.updateViewPort
 */
const initOpenDataCanvas = async (data) => {
    Layout.updateViewPort({
        x: data.x / data.devicePixelRatio,
        y: data.y / data.devicePixelRatio,
        width: data.width / data.devicePixelRatio,
        height: data.height / data.devicePixelRatio,
    });
};
// 给定 xml 和 style，渲染至 sharedCanvas
function LayoutWithTplAndStyle(xml, style) {
    Layout.clear();
    Layout.init(xml, style);
    Layout.layout(sharedContext);
}
// 仅仅渲染一些提示，比如数据加载中、当前无授权等
function renderTips(tips = '') {
    LayoutWithTplAndStyle(getTipsXML({
        tips,
    }), getTipsStyle({
        width: sharedCanvas.width,
        height: sharedCanvas.height,
    }));
}
// 将好友排行榜数据渲染在 sharedCanvas
async function renderFriendsRank() {
    showLoading();
    try {
        const raw = await getFriendRankData(RANK_KEY);
        const data = (raw || []).slice(0, RANK_LIST_MAX);
        if (!data.length) {
            renderTips('还没有好友在清理海洋');
            return;
        }
        LayoutWithTplAndStyle(getFriendRankXML({
            data,
        }), getFriendRankStyle({
            width: sharedCanvas.width,
            height: sharedCanvas.height,
        }));
        initShareEvents();
    }
    catch (e) {
        console.error('renderFriendsRank error', e);
        renderTips('未授权关系链，仅可查看自己的清理总量');
    }
}
// 渲染群排行榜
async function renderGroupFriendsRank(shareTicket) {
    showLoading();
    try {
        const raw = await getGroupFriendsRankData(shareTicket, RANK_KEY);
        const data = (raw || []).slice(0, RANK_LIST_MAX);
        if (!data.length) {
            renderTips('还没有群友在清理海洋');
            return;
        }
        LayoutWithTplAndStyle(getFriendRankXML({
            data,
        }), getFriendRankStyle({
            width: sharedCanvas.width,
            height: sharedCanvas.height,
        }));
    }
    catch (e) {
        renderTips('群同玩好友数据加载失败');
    }
}
function main() {
    wx.onMessage((data) => {
        console.log('[WX OpenData] onMessage', data);
        if (typeof data === 'string') {
            try {
                // eslint-disable-next-line no-param-reassign
                data = JSON.parse(data);
            }
            catch (e) {
                console.error('[WX OpenData] onMessage data is not a object');
                return;
            }
        }
        switch (data.type) {
            // 来自 WX Unity SDK 的信息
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
            // 来自 WX Unity SDK 的信息
            case MessageType.WX_SHOW:
                Layout.repaint();
                break;
            // 下面为业务自定义消息
            case MessageType.SHOW_FRIENDS_RANK:
                renderFriendsRank();
                break;
            case MessageType.SHOW_GROUP_FRIENDS_RANK:
                renderGroupFriendsRank(data.shareTicket);
                break;
            case MessageType.SET_USER_RECORD:
                setUserRecord(data.key || RANK_KEY, data.score);
                break;
            default:
                console.error(`[WX OpenData] onMessage type 「${data.type}」 is not supported`);
                break;
        }
    });
}
main();
