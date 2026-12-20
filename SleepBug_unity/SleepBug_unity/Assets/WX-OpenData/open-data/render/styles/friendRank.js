export default function getStyle(data) {
    const W = data.width;
    const H = data.height;
    const footerH = data.hasFooter ? Math.max(40, Math.floor(H * 0.09)) : 0;
    const listH = Math.max(40, H - footerH);
    const itemH = Math.max(52, Math.floor(listH / 9));
    const listW = Math.ceil(W * 0.94);
    const padX = Math.ceil(W * 0.03);
    const rankW = Math.ceil(W * 0.20);
    const nameLeft = Math.ceil(W * 0.24);
    const nameW = Math.ceil(W * 0.40);
    const scoreW = Math.ceil(W * 0.30);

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
            height: listH,
        },
        listItem: {
            position: 'relative',
            width: listW,
            height: itemH,
            flexDirection: 'row',
            alignItems: 'center',
            marginTop: 4,
        },
        rankNum: {
            position: 'absolute',
            left: Math.ceil(W * 0.01),
            top: itemH * 0.08,
            width: rankW,
            height: itemH * 0.62,
            lineHeight: itemH * 0.62,
            textAlign: 'left',
            verticalAlign: 'middle',
            fontSize: Math.ceil(W * 0.038),
            color: '#c7b985',
        },
        rankName: {
            position: 'absolute',
            left: nameLeft,
            top: itemH * 0.08,
            width: nameW,
            height: itemH * 0.62,
            lineHeight: itemH * 0.62,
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
            height: itemH * 0.62,
            lineHeight: itemH * 0.62,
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
        rankFooter: {
            position: 'absolute',
            left: 0,
            bottom: 5,
            width: listW,
            height: footerH,
            lineHeight: footerH,
            textAlign: 'center',
            verticalAlign: 'middle',
            fontSize: Math.ceil(W * 0.038),
            color: '#8aa8b8',
        },
    };
}
