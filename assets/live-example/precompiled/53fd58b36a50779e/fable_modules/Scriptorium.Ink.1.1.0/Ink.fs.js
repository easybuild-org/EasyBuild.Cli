
import { Union } from "fable-library-js/Types.js";
import { union_type } from "fable-library-js/Reflection.js";
import { substring, join, getCharAtIndex } from "fable-library-js/String.js";
import { empty, cons, reverse } from "fable-library-js/List.js";

const colorsEnabled = !((typeof process !== 'undefined' && process.env['NO_COLOR'] != null) || typeof NO_COLOR !== 'undefined');

export class StandardStream extends Union {
    constructor(tag, fields) {
        super();
        this.tag = tag;
        this.fields = fields;
    }
    cases() {
        return ["Output", "Error"];
    }
    static Output = new StandardStream(0, []);
    static Error$ = new StandardStream(1, []);
}

export function StandardStream_$reflection() {
    return union_type("Scriptorium.Ink.StandardStream", [], StandardStream, () => [[], []]);
}

function isDumbTerminal() {
    return typeof process !== 'undefined' && process.env['TERM'] === 'dumb';
}

function isColorForced() {
    const value = typeof process !== 'undefined' ? (process.env['FORCE_COLOR'] ?? '') : '';
    if (value !== "") {
        return value !== "0";
    }
    else {
        return false;
    }
}

function isTerminal(stream) {
    if (stream.tag === 1) {
        return typeof process !== 'undefined' && process.stderr != null && process.stderr.isTTY === true;
    }
    else {
        return typeof process !== 'undefined' && process.stdout != null && process.stdout.isTTY === true;
    }
}

export function supportsColor(stream) {
    if (colorsEnabled) {
        if (isColorForced()) {
            return true;
        }
        else if (!isDumbTerminal()) {
            return isTerminal(stream);
        }
        else {
            return false;
        }
    }
    else {
        return false;
    }
}

export function stripStyles(text) {
    const controlSequenceEnd = (position_mut) => {
        controlSequenceEnd:
        while (true) {
            const position = position_mut;
            if (position >= text.length) {
                return text.length | 0;
            }
            else if (((text[position] ?? getCharAtIndex(text, position)) >= "@") && ((text[position] ?? getCharAtIndex(text, position)) <= "~")) {
                return (position + 1) | 0;
            }
            else {
                position_mut = ((position + 1) | 0);
                continue controlSequenceEnd;
            }
            break;
        }
    };
    const operatingSystemCommandEnd = (position_1_mut) => {
        operatingSystemCommandEnd:
        while (true) {
            const position_1 = position_1_mut;
            if (position_1 >= text.length) {
                return text.length | 0;
            }
            else if ((text[position_1] ?? getCharAtIndex(text, position_1)) === "\u0007") {
                return (position_1 + 1) | 0;
            }
            else if ((((text[position_1] ?? getCharAtIndex(text, position_1)) === "\u001b") && (((position_1 + 1) | 0) < text.length)) && (getCharAtIndex(text, (position_1 + 1) | 0) === "\\")) {
                return (position_1 + 2) | 0;
            }
            else {
                position_1_mut = ((position_1 + 1) | 0);
                continue operatingSystemCommandEnd;
            }
            break;
        }
    };
    const scan = (start_mut, index_mut, segments_mut) => {
        scan:
        while (true) {
            const start = start_mut, index = index_mut, segments = segments_mut;
            if (index >= text.length) {
                return join("", reverse(cons(substring(text, start), segments)));
            }
            else if (((text[index] ?? getCharAtIndex(text, index)) === "\u001b") && (((index + 1) | 0) < text.length)) {
                let next;
                const matchValue = getCharAtIndex(text, (index + 1) | 0);
                next = ((matchValue === "[") ? controlSequenceEnd((index + 2) | 0) : ((matchValue === "]") ? operatingSystemCommandEnd((index + 2) | 0) : undefined));
                if (next == null) {
                    start_mut = start;
                    index_mut = ((index + 1) | 0);
                    segments_mut = segments;
                    continue scan;
                }
                else {
                    const next_1 = next | 0;
                    start_mut = next_1;
                    index_mut = next_1;
                    segments_mut = cons(substring(text, start, (index - start) | 0), segments);
                    continue scan;
                }
            }
            else {
                start_mut = start;
                index_mut = ((index + 1) | 0);
                segments_mut = segments;
                continue scan;
            }
            break;
        }
    };
    return scan(0, 0, empty());
}

function wrapFgColor(openCode, s) {
    if (colorsEnabled) {
        return `[${openCode || ""}m${s || ""}[39m`;
    }
    else {
        return s;
    }
}

function wrapBgColor(openCode, s) {
    if (colorsEnabled) {
        return `[${openCode || ""}m${s || ""}[49m`;
    }
    else {
        return s;
    }
}

function wrapStyle(openCode, closeCode, s) {
    return `[${openCode || ""}m${s || ""}[${closeCode || ""}m`;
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

