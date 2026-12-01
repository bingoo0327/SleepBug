export default function getStyle(data) {
    const W = data.width;
    const H = data.height;
    const itemH = Math.max(56, Math.floor(H / 7.2));
    const listW = Math.ceil(W * 0.94);
    const padX = Math.ceil(W * 0.03);
    const nameLeft = Math.ceil(W * 0.16);
    const nameW = Math.ceil(W * 0.42);
    const scoreW = Math.ceil(W * 0.28);
    const numW = Math.ceil(W * 0.12);

    return {
        container: {
            width: W,
            height: H,
            borderRadius: 12,
            paddingLeft: padX,
            paddingRight: padX,
        },
        rankList: {
            width: listW,
            height: H,
        },
        list: {
            width: listW,
            height: H,
        },
        listItem: {
            position: 'relative',
            width: listW,
            height: itemH,
            flexDirection: 'row',
            alignItems: 'center',
            marginTop: 4,
        },
        // 1–3 名整行背景（含烤进的名次数字）
        rankBg: {
            position: 'absolute',
            top: 0,
            left: 0,
            width: listW,
            height: itemH * 0.88,
        },
        // 4+ 名次数字
        rankNum: {
            position: 'absolute',
            left: Math.ceil(W * 0.02),
            top: 0,
            width: numW,
            height: itemH * 0.75,
            lineHeight: itemH * 0.75,
            textAlign: 'center',
            verticalAlign: 'middle',
            fontSize: Math.ceil(W * 0.048),
            color: '#c8e6f0',
            fontWeight: 'bold',
        },
        rankName: {
            position: 'absolute',
            left: nameLeft,
            top: itemH * 0.08,
            width: nameW,
            height: itemH * 0.55,
            lineHeight: itemH * 0.55,
            textAlign: 'left',
            verticalAlign: 'middle',
            fontSize: Math.ceil(W * 0.042),
            textOverflow: 'ellipsis',
            whiteSpace: 'nowrap',
            color: '#e8f4ff',
        },
        rankScoreVal: {
            position: 'absolute',
            right: Math.ceil(W * 0.02),
            top: itemH * 0.08,
            width: scoreW,
            height: itemH * 0.55,
            lineHeight: itemH * 0.55,
            textAlign: 'right',
            verticalAlign: 'middle',
            fontSize: Math.ceil(W * 0.04),
            color: '#b8dce8',
        },
        rankSep: {
            position: 'absolute',
            left: Math.ceil(W * 0.04),
            bottom: 2,
            width: Math.ceil(listW * 0.92),
            height: Math.max(2, Math.floor(itemH * 0.06)),
        },
    };
}
