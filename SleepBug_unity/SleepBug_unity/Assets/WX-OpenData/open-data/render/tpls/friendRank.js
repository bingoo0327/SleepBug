/**
 * 深海榜好友行模板。
 * 行内容：第 N 名 + 昵称（自己行追加「（我）」）+ 数值单位 + 分隔线；底部可选未上榜提示。
 * 模板引擎不支持运行时编译，这里手写字符串拼接。
 */
function esc(s) {
    return String(s == null ? '' : s)
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;');
}

export default function tplFunc(it) {
    const unit = esc(it.unit || '');
    const arr = it.data || [];
    let out = '<view class="container" id="main"><view class="rankList">';
    out += `<scrollview class="list" scrollY="true">`;
    for (let index = 0; index < arr.length; index++) {
        const item = arr[index];
        const rank = index + 1;
        const name = esc(item.nickname || '') + (item.isSelf ? '（我）' : '');
        const score = Number(item.score || 0);
        out += `<view class="listItem${item.isSelf ? ' selfRow' : ''}">`;
        out += `<text class="rankNum" value="第 ${rank} 名"></text>`;
        out += `<text class="rankName" value="${name}"></text>`;
        out += `<text class="rankScoreVal" value="${score}${unit}"></text>`;
        out += '<image src="open-data/render/image/rankSep.png" class="rankSep"></image>';
        out += '</view>';
    }
    out += '</scrollview>';
    if (it.footer) {
        out += `<text class="rankFooter" value="${esc(it.footer)}"></text>`;
    }
    out += '</view></view>';
    return out;
}
