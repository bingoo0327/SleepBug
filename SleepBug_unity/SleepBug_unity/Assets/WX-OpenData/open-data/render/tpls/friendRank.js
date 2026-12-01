/**
 * 清理榜：同一套行模板。
 * 1–3 名显示 rankFrame（数字烤进图）+ 分隔线 + 名字 + 分数；
 * 4+ 不显示背景框，显示文字名次 + 分隔线 + 名字 + 分数。
 *
 * 原始模板：
 *
<view class="container" id="main">
  <view class="rankList">
    <scrollview class="list" scrollY="true">
      {{~it.data :item:index}}
        <view class="listItem">
          {{? index < 3}}
            <image src="open-data/render/image/rankFrame{{= index + 1}}.png" class="rankBg"></image>
          {{??}}
            <text class="rankNum" value="{{= index + 1}}"></text>
          {{?}}
          <text class="rankName" value="{{= item.nickname}}"></text>
          <text class="rankScoreVal" value="{{= item.score || 0}}滴"></text>
          <image src="open-data/render/image/rankSep.png" class="rankSep"></image>
        </view>
      {{~}}
    </scrollview>
  </view>
</view>
 *
 */
export default function tplFunc(it) {
    var out = '<view class="container" id="main"> <view class="rankList"> <scrollview class="list" scrollY="true"> ';
    var arr1 = it.data;
    if (arr1) {
        var item;
        var index = -1;
        var l1 = arr1.length - 1;
        while (index < l1) {
            item = arr1[index += 1];
            var rank = index + 1;
            out += ' <view class="listItem"> ';
            if (index < 3) {
                out += '<image src="open-data/render/image/rankFrame' + rank + '.png" class="rankBg"></image> ';
            } else {
                out += '<text class="rankNum" value="' + rank + '"></text> ';
            }
            out += '<text class="rankName" value="' + (item.nickname || '') + '"></text> ';
            out += '<text class="rankScoreVal" value="' + (item.score || 0) + '滴"></text> ';
            out += '<image src="open-data/render/image/rankSep.png" class="rankSep"></image> ';
            out += '</view> ';
        }
    }
    out += ' </scrollview> </view></view>';
    return out;
}
