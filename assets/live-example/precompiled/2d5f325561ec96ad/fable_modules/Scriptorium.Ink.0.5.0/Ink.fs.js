

const colorsEnabled = !((typeof process !== 'undefined' && process.env['NO_COLOR'] != null) || typeof NO_COLOR !== 'undefined');

function wrapFgColor(openCode, s) {
    if (colorsEnabled) {
        return `${"\u001b["}${openCode}m${s}${"\u001b["}39m`;
    }
    else {
        return s;
    }
}

function wrapBgColor(openCode, s) {
    if (colorsEnabled) {
        return `${"\u001b["}${openCode}m${s}${"\u001b["}49m`;
    }
    else {
        return s;
    }
}

function wrapStyle(openCode, closeCode, s) {
    return `${"\u001b["}${openCode}m${s}${"\u001b["}${closeCode}m`;
}

export function black(s) {
    return wrapFgColor("30", s);
}

export function red(s) {
    return wrapFgColor("31", s);
}

export function green(s) {
    return wrapFgColor("32", s);
}

export function yellow(s) {
    return wrapFgColor("33", s);
}

export function blue(s) {
    return wrapFgColor("34", s);
}

export function magenta(s) {
    return wrapFgColor("35", s);
}

export function cyan(s) {
    return wrapFgColor("36", s);
}

export function white(s) {
    return wrapFgColor("37", s);
}

export function blackBright(s) {
    return wrapFgColor("90", s);
}

export function redBright(s) {
    return wrapFgColor("91", s);
}

export function greenBright(s) {
    return wrapFgColor("92", s);
}

export function yellowBright(s) {
    return wrapFgColor("93", s);
}

export function blueBright(s) {
    return wrapFgColor("94", s);
}

export function magentaBright(s) {
    return wrapFgColor("95", s);
}

export function cyanBright(s) {
    return wrapFgColor("96", s);
}

export function whiteBright(s) {
    return wrapFgColor("97", s);
}

export function bgBlack(s) {
    return wrapBgColor("40", s);
}

export function bgRed(s) {
    return wrapBgColor("41", s);
}

export function bgGreen(s) {
    return wrapBgColor("42", s);
}

export function bgYellow(s) {
    return wrapBgColor("43", s);
}

export function bgBlue(s) {
    return wrapBgColor("44", s);
}

export function bgMagenta(s) {
    return wrapBgColor("45", s);
}

export function bgCyan(s) {
    return wrapBgColor("46", s);
}

export function bgWhite(s) {
    return wrapBgColor("47", s);
}

export function bgBlackBright(s) {
    return wrapBgColor("100", s);
}

export function bgRedBright(s) {
    return wrapBgColor("101", s);
}

export function bgGreenBright(s) {
    return wrapBgColor("102", s);
}

export function bgYellowBright(s) {
    return wrapBgColor("103", s);
}

export function bgBlueBright(s) {
    return wrapBgColor("104", s);
}

export function bgMagentaBright(s) {
    return wrapBgColor("105", s);
}

export function bgCyanBright(s) {
    return wrapBgColor("106", s);
}

export function bgWhiteBright(s) {
    return wrapBgColor("107", s);
}

export function bold(s) {
    return wrapStyle("1", "22", s);
}

export function dim(s) {
    return wrapStyle("2", "22", s);
}

export function italic(s) {
    return wrapStyle("3", "23", s);
}

export function underline(s) {
    return wrapStyle("4", "24", s);
}

export function strikethrough(s) {
    return wrapStyle("9", "29", s);
}

