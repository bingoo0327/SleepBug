export default function getStyle(data) {
    const W = data.width;
    return {
        container: {
            flexDirection: 'row',
            width: W,
            height: data.height,
            justifyContent: 'center',
            alignItems: 'center',
        },
        tips: {
            color: '#b8d4e4',
            width: W * 0.9,
            height: Math.max(60, Math.ceil(W * 0.16)),
            fontSize: Math.max(22, Math.ceil(W * 0.05)),
            textAlign: 'center',
            textOverflow: 'ellipsis',
            whiteSpace: 'normal',
        },
    };
}
