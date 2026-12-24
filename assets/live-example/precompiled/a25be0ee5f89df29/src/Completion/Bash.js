
import { Record } from "fable-library-js/Types.js";
import { record_type, option_type, char_type, int32_type, list_type, string_type } from "fable-library-js/Reflection.js";
import { substring, getCharAtIndex } from "fable-library-js/String.js";
import { singleton, length, skip, append, head, tail, isEmpty, empty, cons, reverse } from "fable-library-js/List.js";
import { isLetterOrDigit } from "fable-library-js/Char.js";
import { collect } from "fable-library-js/Seq.js";
import { min, max } from "fable-library-js/Double.js";
import { ShellDriver, ShellDriverModule_without, ShellDriverModule_answer } from "./Shell.js";

class BashLine extends Record {
    constructor(Words, Last, LastIndex, Quote) {
        super();
        this.Words = Words;
        this.Last = Last;
        this.LastIndex = (LastIndex | 0);
        this.Quote = Quote;
    }
}

function BashLine_$reflection() {
    return record_type("EasyBuild.Cli.Shells.Bash.BashLine", [], BashLine, () => [["Words", list_type(string_type)], ["Last", string_type], ["LastIndex", int32_type], ["Quote", option_type(char_type)]]);
}

function read(line) {
    const loop = (index_mut, words_mut, last_mut, lastIndex_mut, quote_mut) => {
        loop:
        while (true) {
            const index = index_mut, words = words_mut, last = last_mut, lastIndex = lastIndex_mut, quote = quote_mut;
            const next = () => {
                if (((index + 1) | 0) < line.length) {
                    return getCharAtIndex(line, (index + 1) | 0);
                }
                else {
                    return "";
                }
            };
            if (index >= line.length) {
                return new BashLine(reverse(words), last, lastIndex, quote);
            }
            else {
                const matchValue = line[index] ?? getCharAtIndex(line, index);
                let matchResult, character_1, opened_1, character_2, character_3;
                if (quote == null) {
                    switch (matchValue) {
                        case "\t":
                        case "\n":
                        case " ": {
                            matchResult = 4;
                            break;
                        }
                        case "\\": {
                            matchResult = 2;
                            break;
                        }
                        case "\"": {
                            matchResult = 1;
                            character_2 = matchValue;
                            break;
                        }
                        case "\'": {
                            matchResult = 1;
                            character_2 = matchValue;
                            break;
                        }
                        default: {
                            matchResult = 5;
                            character_3 = matchValue;
                        }
                    }
                }
                else if (matchValue === quote) {
                    matchResult = 0;
                    character_1 = matchValue;
                    opened_1 = quote;
                }
                else if (quote === "\"") {
                    if (matchValue === "\\") {
                        if ((next() !== "") && ("\\\"$`".indexOf(next()) >= 0)) {
                            matchResult = 3;
                        }
                        else {
                            matchResult = 5;
                            character_3 = matchValue;
                        }
                    }
                    else {
                        matchResult = 5;
                        character_3 = matchValue;
                    }
                }
                else {
                    matchResult = 5;
                    character_3 = matchValue;
                }
                switch (matchResult) {
                    case 0: {
                        index_mut = ((index + 1) | 0);
                        words_mut = words;
                        last_mut = last;
                        lastIndex_mut = lastIndex;
                        quote_mut = undefined;
                        continue loop;
                    }
                    case 1: {
                        index_mut = ((index + 1) | 0);
                        words_mut = words;
                        last_mut = last;
                        lastIndex_mut = lastIndex;
                        quote_mut = character_2;
                        continue loop;
                    }
                    case 2: {
                        index_mut = ((index + 2) | 0);
                        words_mut = words;
                        last_mut = (last + next());
                        lastIndex_mut = lastIndex;
                        quote_mut = quote;
                        continue loop;
                    }
                    case 3: {
                        index_mut = ((index + 2) | 0);
                        words_mut = words;
                        last_mut = (last + next());
                        lastIndex_mut = lastIndex;
                        quote_mut = quote;
                        continue loop;
                    }
                    case 4: {
                        index_mut = ((index + 1) | 0);
                        words_mut = ((index === lastIndex) ? words : cons(last, words));
                        last_mut = "";
                        lastIndex_mut = ((index + 1) | 0);
                        quote_mut = undefined;
                        continue loop;
                    }
                    default: {
                        index_mut = ((index + 1) | 0);
                        words_mut = words;
                        last_mut = (last + character_3);
                        lastIndex_mut = lastIndex;
                        quote_mut = quote;
                        continue loop;
                    }
                }
            }
            break;
        }
    };
    return loop(0, empty(), "", 0, undefined);
}

function isPlain(character) {
    if (isLetterOrDigit(character) ? true : ("_./,:=@%+-".indexOf(character) >= 0)) {
        return true;
    }
    else {
        return character > "";
    }
}

function escape(quote, text) {
    return Array.from(collect((character) => {
        let matchResult, character_2;
        if (quote == null) {
            if (!isPlain(character)) {
                matchResult = 2;
                character_2 = character;
            }
            else {
                matchResult = 3;
            }
        }
        else {
            switch (quote) {
                case "\"": {
                    switch (character) {
                        case "\"":
                        case "$":
                        case "\\":
                        case "`": {
                            matchResult = 0;
                            break;
                        }
                        default:
                            matchResult = 3;
                    }
                    break;
                }
                case "\'": {
                    if (character === "\'") {
                        matchResult = 1;
                    }
                    else {
                        matchResult = 3;
                    }
                    break;
                }
                default:
                    matchResult = 3;
            }
        }
        switch (matchResult) {
            case 0:
                return "\\" + character;
            case 1:
                return "\'\\\'\'";
            case 2:
                return "\\" + character_2;
            default:
                return character;
        }
    }, text.split(""))).join('');
}

function answer(complete, words) {
    const patternInput = !isEmpty(words) ? (!isEmpty(tail(words)) ? (!isEmpty(tail(tail(words))) ? ((head(tail(tail(words))) === ":filenames") ? (isEmpty(tail(tail(tail(words)))) ? [head(words), head(tail(words)), true] : ["", "", false]) : ["", "", false]) : [head(words), head(tail(words)), false]) : ["", "", false]) : ["", "", false];
    const line_2 = patternInput[0];
    const typed = read(line_2);
    const kept = read(substring(line_2, typed.LastIndex, max(0, ((line_2.length - typed.LastIndex) - patternInput[1].length) | 0)));
    return ShellDriverModule_answer(complete, append(skip(min(1, length(typed.Words)), typed.Words), singleton(typed.Last)), kept.Last, (directive, candidate) => {
        const text = ShellDriverModule_without(kept.Last, candidate.Label);
        let matchResult;
        if (directive.tag === 1) {
            if (!patternInput[2]) {
                matchResult = 0;
            }
            else {
                matchResult = 1;
            }
        }
        else {
            matchResult = 1;
        }
        switch (matchResult) {
            case 0:
                return escape(kept.Quote, text);
            default:
                return text;
        }
    });
}

const script = "__FUNCTION__() {\n__GUARD__    local IFS= directive path prefix kept line reply mode action=-f\n    # bash 3 has no compopt, so the script registers the completion with -o filenames.\n    [[ \"$(type -t compopt)\" == builtin ]] || mode=:filenames\n    COMPREPLY=()\n    {\n        read -r directive\n        read -r path\n        read -r prefix\n        read -r kept\n        while read -r line; do COMPREPLY+=(\"$line\"); done\n    } < <(__COMMAND__ __complete :bash \"${COMP_LINE:0:COMP_POINT}\" \"$2\" ${mode:+\"$mode\"} 2>/dev/null | command tr -d \'\\r\')\n    if [[ \"$directive\" == :[!n]* ]]; then\n        if [[ \"$directive\" == \":directories\" ]]; then action=-d; fi\n        compopt -o filenames 2>/dev/null\n        while read -r line; do\n            reply=\"$prefix$line\"\n            reply=\"${reply#\"$kept\"}\"\n            # bash adds the / only when the reply is the path.\n            if [[ -d \"$line\" && \"$reply\" != \"$line\" ]]; then reply=\"$reply/\"; fi\n            COMPREPLY+=(\"$reply\")\n        done < <(compgen \"$action\" -- \"$path\")\n    fi\n    if [[ ${#COMPREPLY[@]} -eq 1 && \"${COMPREPLY[0]}\" == *[/=:@,] ]]; then compopt -o nospace 2>/dev/null; fi\n    return 0\n}\nif [[ \"$(type -t compopt)\" == builtin ]]; then\n    complete -F __FUNCTION__ __COMMAND__\nelse\n    complete -o filenames -F __FUNCTION__ __COMMAND__\nfi\n";

export const driver = new ShellDriver(script, "    command grep -qF \'easybuild-cli: completion\' __COMMAND__ 2>/dev/null || { compopt -o default 2>/dev/null; return 0; }\n", answer);

