const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');

const output = path.join(__dirname, '../Assets/StreetSkate/Art/Urban Comic');
const shared = path.join(__dirname, '../Assets/StreetSkate/Resources/Urban Comic');
fs.mkdirSync(output, { recursive: true });
fs.mkdirSync(shared, { recursive: true });

const rgb = (hex) => [0, 2, 4].map((index) => parseInt(hex.slice(index, index + 2), 16));
const palette = [
    ['Terrace', '71C5EE', 'D2EEDE', 'FFF0A5', '85BCD0', '579BB9', 'F0C484', 'DD714F'],
    ['Foundry', '85BFE0', 'D6E7E2', 'FFE7A7', '88ACBE', '557D92', 'E9B949', 'C96B45'],
    ['Harbor', '77D5DD', 'D9EFDB', 'FFF2C5', '91CBD1', '459AA5', 'EDDBAC', 'F07A60'],
    ['Sundown', 'F8AC79', 'FBD39C', 'FFE1A1', 'C18B9C', '79618F', 'E8A36F', 'D96B7E'],
];

const crcTable = Array.from({ length: 256 }, (_, value) => {
    for (let bit = 0; bit < 8; bit++) {
        value = value & 1 ? 0xedb88320 ^ (value >>> 1) : value >>> 1;
    }
    return value >>> 0;
});

function chunk(type, data) {
    const name = Buffer.from(type);
    let crc = 0xffffffff;
    for (const byte of Buffer.concat([name, data])) {
        crc = crcTable[(crc ^ byte) & 255] ^ (crc >>> 8);
    }
    const prefix = Buffer.alloc(4);
    prefix.writeUInt32BE(data.length);
    const suffix = Buffer.alloc(4);
    suffix.writeUInt32BE((crc ^ 0xffffffff) >>> 0);
    return Buffer.concat([prefix, name, data, suffix]);
}

function canvas(width, height) {
    const stride = 1 + width * 4;
    const buffer = Buffer.alloc(stride * height);

    function row(y, left, right, color) {
        if (y < 0 || y >= height) return;
        const from = Math.max(0, Math.floor(left));
        const to = Math.min(width, Math.ceil(right));
        for (let x = from; x < to; x++) {
            const start = y * stride + 1 + x * 4;
            buffer[start] = color[0];
            buffer[start + 1] = color[1];
            buffer[start + 2] = color[2];
            buffer[start + 3] = color[3] ?? 255;
        }
    }

    function box(x, y, w, h, color) {
        for (let scan = Math.floor(y); scan < y + h; scan++) row(scan, x, x + w, color);
    }

    function shape(points, color) {
        const minY = Math.max(0, Math.floor(Math.min(...points.map(point => point[1]))));
        const maxY = Math.min(height, Math.ceil(Math.max(...points.map(point => point[1]))));
        for (let scan = minY; scan < maxY; scan++) {
            const edges = [];
            for (let index = 0; index < points.length; index++) {
                const [ax, ay] = points[index];
                const [bx, by] = points[(index + 1) % points.length];
                const y = scan + 0.5;
                if ((ay > y) !== (by > y)) edges.push(ax + (bx - ax) * (y - ay) / (by - ay));
            }
            edges.sort((a, b) => a - b);
            for (let index = 0; index + 1 < edges.length; index += 2) row(scan, edges[index], edges[index + 1], color);
        }
    }

    function line(x, y, endX, endY, width, color) {
        const length = Math.hypot(endX - x, endY - y);
        if (length === 0) return;
        const sx = (endY - y) * width / (2 * length);
        const sy = (x - endX) * width / (2 * length);
        shape([[x + sx, y + sy], [endX + sx, endY + sy], [endX - sx, endY - sy], [x - sx, y - sy]], color);
    }

    function disc(x, y, radius, color, verticalRatio = 1) {
        const vertical = radius * verticalRatio;
        for (let scan = Math.ceil(y - vertical); scan < y + vertical; scan++) {
            const half = radius * Math.sqrt(1 - ((scan - y) / vertical) ** 2);
            row(scan, x - half, x + half, color);
        }
    }

    function save(name, destination = output) {
        const header = Buffer.alloc(13);
        header.writeUInt32BE(width);
        header.writeUInt32BE(height, 4);
        header[8] = 8;
        header[9] = 6;
        const png = Buffer.concat([
            Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', header),
            chunk('IDAT', zlib.deflateSync(buffer, { level: 9 })), chunk('IEND', Buffer.alloc(0)),
        ]);
        fs.writeFileSync(path.join(destination, name + '.png'), png);
    }

    return { box, shape, line, disc, save };
}

function streetMark(name, colors, district) {
    const paint = canvas(256, 112);
    const ink = rgb('263C53');
    const white = rgb('FFF0CD');
    const tone = colors[6];
    if (district === 1 || district === 2) {
        paint.shape([[4, 22], [243, 10], [252, 87], [24, 100]], ink);
        paint.shape([[12, 27], [237, 18], [243, 78], [29, 91]], district === 1 ? colors[5] : tone);
        paint.line(20, 35, 232, 26, 2, white);
        const addDigit = (x, digit) => {
            const segments = [[0, 0, 28, -2], [28, -2, 28, 17], [28, 17, 28, 35], [0, 38, 28, 35],
                [0, 19, 0, 38], [0, 0, 0, 19], [0, 19, 28, 17]];
            const active = digit === 0 ? [0, 1, 2, 3, 4, 5] : digit === 5 ? [0, 5, 6, 2, 3] : [0, 1, 6, 4, 3];
            active.forEach(index => {
                const [ax, ay, bx, by] = segments[index];
                paint.line(x + ax, 40 + ay, x + bx, 40 + by, 5, ink);
            });
        };
        addDigit(53, 0);
        addDigit(94, district === 1 ? 5 : 2);
        paint.shape([[145, 55], [181, 51], [176, 40], [214, 53], [184, 70], [181, 60], [148, 64]], ink);
        for (const x of [24, 223]) paint.disc(x, 70, 3, white);
        paint.save(name + ' Mark');
        return;
    }
    paint.shape([[0, 87], [15, 36], [217, 13], [251, 22], [235, 69], [207, 83], [29, 108]], ink);
    paint.shape([[7, 78], [25, 31], [223, 8], [250, 14], [225, 61], [207, 72], [16, 101]], white);
    paint.shape([[12, 75], [27, 34], [220, 13], [244, 17], [218, 58], [194, 68], [20, 95]], tone);
    paint.shape([[38, 68], [81, 62], [60, 78], [122, 53], [115, 64], [191, 33], [170, 54], [217, 33],
        [185, 28], [191, 38], [138, 49], [146, 38], [86, 53], [94, 45]], district === 4 ? ink : white);
    for (let x = 35; x < 222; x += 9) {
        paint.disc(x, 81 - x * 0.13, 1.5, rgb('F7B889'));
        if (x > 111) paint.disc(x, 87 - x * 0.13, 1, rgb('F7B889'));
    }
    paint.save(name + ' Mark');
}

function extras() {
    const ink = rgb('263C53');
    const white = [255, 255, 255];
    const warning = canvas(96, 24);
    warning.box(0, 0, 96, 24, rgb('F5CE48'));
    for (let x = -24; x <= 96; x += 24) {
        warning.shape([[x, 24], [x + 10, 24], [x + 27, 0], [x + 17, 0]], ink);
    }
    warning.save('Hazard Stripe', shared);

    const plate = canvas(128, 56);
    plate.shape([[0, 6], [7, 0], [128, 0], [128, 47], [120, 56], [0, 56]], white);
    plate.save('Cut Plate', shared);

    const shard = canvas(48, 12);
    shard.shape([[0, 6], [26, 3], [39, 0], [48, 5], [38, 9], [18, 10]], [255, 255, 255]);
    shard.save('Motion Shard', shared);

    const star = canvas(32, 32);
    const points = Array.from({ length: 10 }, (_, i) => {
        const angle = -Math.PI / 2 + i * Math.PI / 5;
        const radius = i % 2 === 0 ? 15 : 6.8;
        return [16 + Math.cos(angle) * radius, 16 + Math.sin(angle) * radius];
    });
    star.shape(points, [255, 255, 255]);
    star.save('Star', shared);

    const controls = {
        Left: [[[10, 9], [20, 9], [13, 43], [3, 43]], [[30, 9], [40, 9], [33, 43], [23, 43]]],
        Right: [[[1, 7], [11, 7], [26, 24], [11, 41], [1, 41], [16, 24]],
            [[21, 7], [31, 7], [46, 24], [31, 41], [21, 41], [36, 24]]],
        Jump: [[[2, 24], [24, 3], [46, 24], [34, 24], [28, 18], [28, 33], [20, 33], [20, 18], [14, 24]],
            [[9, 38], [37, 38], [34, 44], [6, 44]]],
        Manual: [[[2, 35], [43, 15], [46, 21], [5, 41]],
            [[11, 42], [17, 39], [21, 45], [15, 48]], [[32, 31], [38, 28], [42, 34], [36, 37]]],
    };
    Object.entries(controls).forEach(([action, shapes]) => {
        const icon = canvas(48, 48);
        shapes.forEach(points => icon.shape(points, white));
        icon.save('Control ' + action, shared);
    });
}

palette.forEach(([name, ...colors], district) => {
    const parsed = colors.map(rgb);
    streetMark(name, parsed, district);
});
// Sky, city, roof, facade and tutorial plates are generated by rooftop-print.cjs.
extras();
