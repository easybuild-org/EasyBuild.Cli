
import { substring, split, getCharAtIndex, startsWith } from "fable-library-js/String.js";
import { ofSeq, map, empty, exists, head, tail, isEmpty, tryFind } from "fable-library-js/List.js";
import { Token, ItemModule_rest, ItemModule_arguments, ItemModule_options, Token_$reflection, OptionMetadataModule_names, OptionMetadataModule_negation, OptionMetadataModule_hasShort, OptionMetadataModule_hasName } from "./Advanced.js";
import { addRangeInPlace, arrayItem } from "fable-library-js/Array.js";
import { FSharpRef, Record } from "fable-library-js/Types.js";
import { record_type, class_type, list_type, string_type } from "fable-library-js/Reflection.js";
import { Source, CliErrorKind, CliErrorModule_create, Source_$reflection, CliError_$reflection } from "./Types.js";
import { equals, throwOptionHasNoValue, defaultOf, disposeSafe, getEnumerator } from "fable-library-js/Util.js";
import { tryGetValue } from "fable-library-js/MapUtil.js";
import { value as value_3 } from "fable-library-js/Option.js";
import { closest } from "./Suggest.js";
import { skipWhile, map as map_1, filter, empty as empty_1, collect, append, delay, toList } from "fable-library-js/Seq.js";

function takesNextToken(metadata) {
    if (metadata.Placeholder != null) {
        return metadata.ImplicitValue == null;
    }
    else {
        return false;
    }
}

/**
 * The option that takes the next token as its value: <c>--port</c>, or <c>p</c> in <c>-vp</c>. <c>--port=80</c> and <c>-p80</c> take no token, nor does an option with an implicit value.
 */
export function optionTakingValue(options, text) {
    if (startsWith(text, "--", 4) && !(text.indexOf("=") >= 0)) {
        return tryFind((metadata) => {
            if (OptionMetadataModule_hasName(text, metadata)) {
                return takesNextToken(metadata);
            }
            else {
                return false;
            }
        }, options);
    }
    else if ((startsWith(text, "-", 4) && !startsWith(text, "--", 4)) && (text.length >= 2)) {
        const walk = (index_mut) => {
            walk:
            while (true) {
                const index = index_mut;
                const matchValue = tryFind((metadata_1) => OptionMetadataModule_hasShort(text[index] ?? getCharAtIndex(text, index), metadata_1), options);
                let matchResult, metadata_3;
                if (matchValue != null) {
                    if (matchValue.Placeholder != null) {
                        matchResult = 0;
                        metadata_3 = matchValue;
                    }
                    else if (index < ((text.length - 1) | 0)) {
                        matchResult = 1;
                    }
                    else {
                        matchResult = 2;
                    }
                }
                else {
                    matchResult = 2;
                }
                switch (matchResult) {
                    case 0:
                        if ((index === ((text.length - 1) | 0)) && takesNextToken(metadata_3)) {
                            return metadata_3;
                        }
                        else {
                            return undefined;
                        }
                    case 1: {
                        index_mut = ((index + 1) | 0);
                        continue walk;
                    }
                    default:
                        return undefined;
                }
                break;
            }
        };
        return walk(1);
    }
    else {
        return undefined;
    }
}

export function isOption(text) {
    if (startsWith(text, "-", 4)) {
        return text.length > 1;
    }
    else {
        return false;
    }
}

/**
 * The option in this token that takes all the tokens after it.
 */
export function restOption(options, text) {
    if (startsWith(text, "--", 4)) {
        const name = arrayItem(0, split(text, ["="], undefined, 0));
        return tryFind((metadata) => {
            if (OptionMetadataModule_hasName(name, metadata)) {
                return metadata.RestName != null;
            }
            else {
                return false;
            }
        }, options);
    }
    else if (isOption(text)) {
        const shorts = (index_mut) => {
            shorts:
            while (true) {
                const index = index_mut;
                if (index >= text.length) {
                    return undefined;
                }
                else {
                    const matchValue = tryFind((metadata_1) => OptionMetadataModule_hasShort(text[index] ?? getCharAtIndex(text, index), metadata_1), options);
                    let matchResult, metadata_4, metadata_5;
                    if (matchValue != null) {
                        if (matchValue.RestName != null) {
                            matchResult = 0;
                            metadata_4 = matchValue;
                        }
                        else if (matchValue.Placeholder != null) {
                            matchResult = 1;
                            metadata_5 = matchValue;
                        }
                        else {
                            matchResult = 2;
                        }
                    }
                    else {
                        matchResult = 2;
                    }
                    switch (matchResult) {
                        case 0:
                            return metadata_4;
                        case 1:
                            return undefined;
                        default: {
                            index_mut = ((index + 1) | 0);
                            continue shorts;
                        }
                    }
                }
                break;
            }
        };
        return shorts(1);
    }
    else {
        return undefined;
    }
}

/**
 * The first rest option that is not the value of another option.
 */
export function findRestOption(options_mut, tokens_mut) {
    findRestOption:
    while (true) {
        const options = options_mut, tokens = tokens_mut;
        let matchResult, rest, token;
        if (!isEmpty(tokens)) {
            if (head(tokens) === "--") {
                matchResult = 0;
            }
            else {
                matchResult = 1;
                rest = tail(tokens);
                token = head(tokens);
            }
        }
        else {
            matchResult = 0;
        }
        switch (matchResult) {
            case 0:
                return undefined;
            default: {
                const matchValue = restOption(options, token);
                const matchValue_1 = optionTakingValue(options, token);
                let matchResult_1, metadata, afterValue;
                if (matchValue == null) {
                    if (matchValue_1 != null) {
                        if (!isEmpty(rest)) {
                            matchResult_1 = 1;
                            afterValue = tail(rest);
                        }
                        else {
                            matchResult_1 = 2;
                        }
                    }
                    else {
                        matchResult_1 = 2;
                    }
                }
                else {
                    matchResult_1 = 0;
                    metadata = matchValue;
                }
                switch (matchResult_1) {
                    case 0:
                        return metadata;
                    case 1: {
                        options_mut = options;
                        tokens_mut = afterValue;
                        continue findRestOption;
                    }
                    default: {
                        options_mut = options;
                        tokens_mut = rest;
                        continue findRestOption;
                    }
                }
            }
        }
        break;
    }
}

/**
 * True for <c>-h</c>, also bundled with known short options: <c>-vh</c>, <c>-hv</c>, <c>-hp80</c>.
 */
export function isShortHelp(options, text) {
    const shorts = (index_mut, seenHelp_mut) => {
        shorts:
        while (true) {
            const index = index_mut, seenHelp = seenHelp_mut;
            if (index >= text.length) {
                return seenHelp;
            }
            else if ((text[index] ?? getCharAtIndex(text, index)) === "h") {
                index_mut = ((index + 1) | 0);
                seenHelp_mut = true;
                continue shorts;
            }
            else {
                const matchValue = tryFind((metadata) => OptionMetadataModule_hasShort(text[index] ?? getCharAtIndex(text, index), metadata), options);
                if (matchValue == null) {
                    return false;
                }
                else if (matchValue.Placeholder == null) {
                    const metadata_2 = matchValue;
                    index_mut = ((index + 1) | 0);
                    seenHelp_mut = seenHelp;
                    continue shorts;
                }
                else {
                    return seenHelp;
                }
            }
            break;
        }
    };
    if (isOption(text) && !startsWith(text, "--", 4)) {
        return shorts(1, false);
    }
    else {
        return false;
    }
}

/**
 * True when the token contains only these options: <c>--port=80</c>, <c>--no-color</c>, <c>-vp80</c>.
 */
export function isOptionOf(options, text) {
    if (startsWith(text, "--", 4)) {
        const name = arrayItem(0, split(text, ["="], undefined, 0));
        return exists((metadata) => {
            if (OptionMetadataModule_hasName(name, metadata)) {
                return true;
            }
            else if (metadata.Negatable) {
                return exists((other) => (OptionMetadataModule_negation(other) === name), OptionMetadataModule_names(metadata));
            }
            else {
                return false;
            }
        }, options);
    }
    else {
        const shorts = (index_mut) => {
            shorts:
            while (true) {
                const index = index_mut;
                if (index >= text.length) {
                    return true;
                }
                else {
                    const matchValue = tryFind((metadata_1) => OptionMetadataModule_hasShort(text[index] ?? getCharAtIndex(text, index), metadata_1), options);
                    if (matchValue == null) {
                        return false;
                    }
                    else if (matchValue.Placeholder != null) {
                        const metadata_3 = matchValue;
                        return true;
                    }
                    else {
                        index_mut = ((index + 1) | 0);
                        continue shorts;
                    }
                }
                break;
            }
        };
        if (isOption(text)) {
            return shorts(1);
        }
        else {
            return false;
        }
    }
}

export class Tokenized extends Record {
    constructor(Values, Errors, Uncertain) {
        super();
        this.Values = Values;
        this.Errors = Errors;
        this.Uncertain = Uncertain;
    }
}

export function Tokenized_$reflection() {
    return record_type("EasyBuild.Cli.Tokenizer.Tokenized", [], Tokenized, () => [["Values", class_type("System.Collections.Generic.IReadOnlyDictionary`2", [string_type, list_type(Token_$reflection())])], ["Errors", list_type(CliError_$reflection())], ["Uncertain", list_type(Source_$reflection())]]);
}

export function tokenize(environment, configuration, stopAtFirstPositional, builtInOptions, items, tokens) {
    let value_2;
    const options = ItemModule_options(items);
    const arguments$ = ItemModule_arguments(items);
    const restName = ItemModule_rest(items);
    const byLong = new Map([]);
    const byShort = new Map([]);
    const enumerator = getEnumerator(options);
    try {
        while (enumerator["System.Collections.IEnumerator.MoveNext"]()) {
            let short;
            const metadata = enumerator["System.Collections.Generic.IEnumerator`1.get_Current"]();
            const enumerator_1 = getEnumerator(OptionMetadataModule_names(metadata));
            try {
                while (enumerator_1["System.Collections.IEnumerator.MoveNext"]()) {
                    const name = enumerator_1["System.Collections.Generic.IEnumerator`1.get_Current"]();
                    if (!byLong.has(name)) {
                        byLong.set(name, metadata);
                    }
                }
            }
            finally {
                disposeSafe(enumerator_1);
            }
            const matchValue = metadata.Short;
            let matchResult, short_1;
            if (matchValue != null) {
                if ((short = matchValue, !byShort.has(short))) {
                    matchResult = 0;
                    short_1 = matchValue;
                }
                else {
                    matchResult = 1;
                }
            }
            else {
                matchResult = 1;
            }
            switch (matchResult) {
                case 0: {
                    byShort.set(short_1, metadata);
                    break;
                }
            }
        }
    }
    finally {
        disposeSafe(enumerator);
    }
    const find = (table, key) => {
        let matchValue_1;
        const cell = new FSharpRef(defaultOf());
        matchValue_1 = [tryGetValue(table, key, cell), cell.contents];
        if (matchValue_1[0]) {
            return matchValue_1[1];
        }
        else {
            return undefined;
        }
    };
    const values = new Map([]);
    const errors = [];
    const operands = [];
    let uncertain = undefined;
    const add = (key_1, token) => {
        let matchValue_2;
        const cell_1 = new FSharpRef(defaultOf());
        matchValue_2 = [tryGetValue(values, key_1, cell_1), cell_1.contents];
        if (matchValue_2[0]) {
            void (matchValue_2[1].push(token));
        }
        else {
            values.set(key_1, [token]);
        }
    };
    const fail = (kind, token_1) => {
        void (errors.push(CliErrorModule_create(kind, token_1.Source)));
    };
    const missingValue = (name_1, metadata_2, token_2) => {
        let opt;
        fail(new CliErrorKind(/* MissingOptionValue */ 2, [name_1, (opt = metadata_2.Placeholder, (opt == null) ? throwOptionHasNoValue() : ((typeof opt === "string") ? opt : value_3(opt)))]), token_2);
    };
    const takenBy = (metadata_3, option, rest) => {
        if (metadata_3.RestName != null) {
            const enumerator_2 = getEnumerator(rest);
            try {
                while (enumerator_2["System.Collections.IEnumerator.MoveNext"]()) {
                    const token_3 = enumerator_2["System.Collections.Generic.IEnumerator`1.get_Current"]();
                    add(metadata_3.Long, new Token(token_3.Text, token_3.Source, option.Source));
                }
            }
            finally {
                disposeSafe(enumerator_2);
            }
            return empty();
        }
        else {
            return rest;
        }
    };
    const markUncertain = (rest_1) => {
        let next;
        let matchResult_1, next_1;
        if (!isEmpty(rest_1)) {
            if ((next = head(rest_1), ((uncertain == null) && (next.Text !== "--")) && !isOption(next.Text))) {
                matchResult_1 = 0;
                next_1 = head(rest_1);
            }
            else {
                matchResult_1 = 1;
            }
        }
        else {
            matchResult_1 = 1;
        }
        switch (matchResult_1) {
            case 0: {
                uncertain = next_1;
                break;
            }
            case 1: {
                break;
            }
        }
    };
    const loop = (tokens_1_mut) => {
        loop:
        while (true) {
            const tokens_1 = tokens_1_mut;
            let opt_1, token_6;
            if (!isEmpty(tokens_1)) {
                if (head(tokens_1).Text === "--") {
                    addRangeInPlace(tail(tokens_1), operands);
                }
                else if (startsWith(head(tokens_1).Text, "--", 4)) {
                    let patternInput;
                    const matchValue_3 = head(tokens_1).Text.indexOf("=") | 0;
                    if (matchValue_3 === -1) {
                        patternInput = [head(tokens_1).Text, undefined];
                    }
                    else {
                        const index = matchValue_3 | 0;
                        patternInput = [substring(head(tokens_1).Text, 0, index), substring(head(tokens_1).Text, (index + 1) | 0)];
                    }
                    const name_2 = patternInput[0];
                    const inlineValue = patternInput[1];
                    const matchValue_4 = find(byLong, name_2);
                    let matchResult_2, metadata_8, metadata_9, metadata_10, metadata_11, value, afterValue, metadata_12, next_2, metadata_13;
                    if (matchValue_4 == null) {
                        matchResult_2 = 6;
                    }
                    else if (inlineValue == null) {
                        if (matchValue_4.Placeholder == null) {
                            matchResult_2 = 1;
                            metadata_9 = matchValue_4;
                        }
                        else if (matchValue_4.ImplicitValue != null) {
                            matchResult_2 = 2;
                            metadata_10 = matchValue_4;
                        }
                        else if (isEmpty(tail(tokens_1))) {
                            matchResult_2 = 5;
                            metadata_13 = matchValue_4;
                        }
                        else {
                            matchResult_2 = 4;
                            afterValue = tail(tail(tokens_1));
                            metadata_12 = matchValue_4;
                            next_2 = head(tail(tokens_1));
                        }
                    }
                    else if (matchValue_4.Placeholder == null) {
                        matchResult_2 = 0;
                        metadata_8 = matchValue_4;
                    }
                    else if (matchValue_4.Placeholder == null) {
                        matchResult_2 = 1;
                        metadata_9 = matchValue_4;
                    }
                    else {
                        matchResult_2 = 3;
                        metadata_11 = matchValue_4;
                        value = ((typeof inlineValue === "string") ? inlineValue : value_3(inlineValue));
                    }
                    switch (matchResult_2) {
                        case 0: {
                            fail(new CliErrorKind(/* UnexpectedValue */ 8, [name_2]), head(tokens_1));
                            tokens_1_mut = tail(tokens_1);
                            continue loop;
                            break;
                        }
                        case 1: {
                            add(metadata_9.Long, new Token("true", head(tokens_1).Source, head(tokens_1).OptionSource));
                            tokens_1_mut = takenBy(metadata_9, head(tokens_1), tail(tokens_1));
                            continue loop;
                            break;
                        }
                        case 2: {
                            add(metadata_10.Long, new Token((opt_1 = metadata_10.ImplicitValue, (opt_1 == null) ? throwOptionHasNoValue() : ((typeof opt_1 === "string") ? opt_1 : value_3(opt_1))), head(tokens_1).Source, head(tokens_1).OptionSource));
                            tokens_1_mut = takenBy(metadata_10, head(tokens_1), tail(tokens_1));
                            continue loop;
                            break;
                        }
                        case 3: {
                            add(metadata_11.Long, new Token(value, head(tokens_1).Source, head(tokens_1).OptionSource));
                            tokens_1_mut = takenBy(metadata_11, head(tokens_1), tail(tokens_1));
                            continue loop;
                            break;
                        }
                        case 4: {
                            add(metadata_12.Long, new Token(next_2.Text, next_2.Source, head(tokens_1).Source));
                            tokens_1_mut = takenBy(metadata_12, head(tokens_1), afterValue);
                            continue loop;
                            break;
                        }
                        case 5: {
                            missingValue(name_2, metadata_13, head(tokens_1));
                            break;
                        }
                        case 6: {
                            let negated;
                            if (startsWith(name_2, "--no-", 4)) {
                                const option_2 = find(byLong, "--" + substring(name_2, 5));
                                negated = ((option_2 != null) ? (option_2.Negatable ? option_2 : undefined) : undefined);
                            }
                            else {
                                negated = undefined;
                            }
                            let matchResult_3, metadata_14;
                            if (negated == null) {
                                if (inlineValue != null) {
                                    if (name_2 === "--help") {
                                        matchResult_3 = 1;
                                    }
                                    else {
                                        matchResult_3 = 3;
                                    }
                                }
                                else {
                                    matchResult_3 = 3;
                                }
                            }
                            else if (inlineValue == null) {
                                matchResult_3 = 2;
                                metadata_14 = negated;
                            }
                            else {
                                matchResult_3 = 0;
                            }
                            switch (matchResult_3) {
                                case 0: {
                                    fail(new CliErrorKind(/* UnexpectedValue */ 8, [name_2]), head(tokens_1));
                                    break;
                                }
                                case 1: {
                                    fail(new CliErrorKind(/* UnexpectedValue */ 8, [name_2]), head(tokens_1));
                                    break;
                                }
                                case 2: {
                                    add(metadata_14.Long, new Token("false", head(tokens_1).Source, head(tokens_1).OptionSource));
                                    break;
                                }
                                case 3: {
                                    fail(new CliErrorKind(/* UnknownOption */ 0, [name_2, closest(toList(delay(() => append(collect((metadata_15) => (!metadata_15.Hidden ? append(OptionMetadataModule_names(metadata_15), delay(() => (metadata_15.Negatable ? map(OptionMetadataModule_negation, OptionMetadataModule_names(metadata_15)) : empty_1()))) : empty_1()), options), delay(() => builtInOptions)))), name_2)]), head(tokens_1));
                                    if (inlineValue == null) {
                                        markUncertain(tail(tokens_1));
                                    }
                                    break;
                                }
                            }
                            tokens_1_mut = tail(tokens_1);
                            continue loop;
                            break;
                        }
                    }
                }
                else if ((token_6 = head(tokens_1), startsWith(token_6.Text, "-", 4) && (token_6.Text.length > 1))) {
                    const text = head(tokens_1).Text;
                    const shorts = (index_2_mut, restFlag_mut, rest_8_mut) => {
                        shorts:
                        while (true) {
                            const index_2 = index_2_mut, restFlag = restFlag_mut, rest_8 = rest_8_mut;
                            let scan, opt_2;
                            const finish = (rest_9) => {
                                if (restFlag == null) {
                                    return rest_9;
                                }
                                else {
                                    return takenBy(restFlag, head(tokens_1), rest_9);
                                }
                            };
                            if (index_2 >= text.length) {
                                return finish(rest_8);
                            }
                            else {
                                const matchValue_8 = find(byShort, text[index_2] ?? getCharAtIndex(text, index_2));
                                if (matchValue_8 == null) {
                                    if (((text[index_2] ?? getCharAtIndex(text, index_2)) === "h") && ((scan = ((index_1_mut) => {
                                        scan:
                                        while (true) {
                                            const index_1 = index_1_mut;
                                            if (index_1 >= text.length) {
                                                return false;
                                            }
                                            else if ((text[index_1] ?? getCharAtIndex(text, index_1)) === "h") {
                                                index_1_mut = ((index_1 + 1) | 0);
                                                continue scan;
                                            }
                                            else {
                                                const matchValue_7 = find(byShort, text[index_1] ?? getCharAtIndex(text, index_1));
                                                if (matchValue_7 == null) {
                                                    return true;
                                                }
                                                else if (matchValue_7.Placeholder == null) {
                                                    const metadata_17 = matchValue_7;
                                                    index_1_mut = ((index_1 + 1) | 0);
                                                    continue scan;
                                                }
                                                else {
                                                    return false;
                                                }
                                            }
                                            break;
                                        }
                                    }), scan(1)))) {
                                        index_2_mut = ((index_2 + 1) | 0);
                                        restFlag_mut = restFlag;
                                        rest_8_mut = rest_8;
                                        continue shorts;
                                    }
                                    else {
                                        const width = ((((((((index_2 + 1) | 0) < text.length) && (~~(text[index_2] ?? getCharAtIndex(text, index_2)).charCodeAt(0) >= 55296)) && (~~(text[index_2] ?? getCharAtIndex(text, index_2)).charCodeAt(0) <= 56319)) && (~~getCharAtIndex(text, (index_2 + 1) | 0).charCodeAt(0) >= 56320)) && (~~getCharAtIndex(text, (index_2 + 1) | 0).charCodeAt(0) <= 57343)) ? 2 : 1) | 0;
                                        fail(new CliErrorKind(/* UnknownOption */ 0, ["-" + substring(text, index_2, width), undefined]), head(tokens_1));
                                        if (((index_2 + width) | 0) === text.length) {
                                            markUncertain(rest_8);
                                        }
                                        index_2_mut = ((index_2 + width) | 0);
                                        restFlag_mut = restFlag;
                                        rest_8_mut = rest_8;
                                        continue shorts;
                                    }
                                }
                                else if (matchValue_8.Placeholder == null) {
                                    const metadata_22 = matchValue_8;
                                    add(metadata_22.Long, new Token("true", head(tokens_1).Source, head(tokens_1).OptionSource));
                                    index_2_mut = ((index_2 + 1) | 0);
                                    restFlag_mut = ((metadata_22.RestName != null) ? metadata_22 : restFlag);
                                    rest_8_mut = rest_8;
                                    continue shorts;
                                }
                                else if (((index_2 + 1) | 0) < text.length) {
                                    const metadata_23 = matchValue_8;
                                    add(metadata_23.Long, new Token(substring(text, (index_2 + 1) | 0), head(tokens_1).Source, head(tokens_1).OptionSource));
                                    return finish(takenBy(metadata_23, head(tokens_1), rest_8));
                                }
                                else if (matchValue_8.ImplicitValue != null) {
                                    const metadata_24 = matchValue_8;
                                    add(metadata_24.Long, new Token((opt_2 = metadata_24.ImplicitValue, (opt_2 == null) ? throwOptionHasNoValue() : ((typeof opt_2 === "string") ? opt_2 : value_3(opt_2))), head(tokens_1).Source, head(tokens_1).OptionSource));
                                    return finish(takenBy(metadata_24, head(tokens_1), rest_8));
                                }
                                else {
                                    const metadata_25 = matchValue_8;
                                    if (isEmpty(rest_8)) {
                                        missingValue("-" + (text[index_2] ?? getCharAtIndex(text, index_2)), metadata_25, head(tokens_1));
                                        return empty();
                                    }
                                    else {
                                        const next_3 = head(rest_8);
                                        add(metadata_25.Long, new Token(next_3.Text, next_3.Source, head(tokens_1).Source));
                                        return finish(takenBy(metadata_25, head(tokens_1), tail(rest_8)));
                                    }
                                }
                            }
                            break;
                        }
                    };
                    tokens_1_mut = shorts(1, undefined, tail(tokens_1));
                    continue loop;
                }
                else {
                    void (operands.push(head(tokens_1)));
                    if (stopAtFirstPositional) {
                        addRangeInPlace(tail(tokens_1), operands);
                    }
                    else {
                        tokens_1_mut = tail(tokens_1);
                        continue loop;
                    }
                }
            }
            break;
        }
    };
    loop(tokens);
    const extras = (definitions_mut, remaining_mut) => {
        extras:
        while (true) {
            const definitions = definitions_mut, remaining = remaining_mut;
            if (!isEmpty(remaining)) {
                if (!isEmpty(definitions)) {
                    if (head(definitions).Repeatable) {
                        return empty();
                    }
                    else {
                        definitions_mut = tail(definitions);
                        remaining_mut = tail(remaining);
                        continue extras;
                    }
                }
                else {
                    return remaining;
                }
            }
            else {
                return empty();
            }
            break;
        }
    };
    const assign = (definitions_1_mut, remaining_1_mut) => {
        assign:
        while (true) {
            const definitions_1 = definitions_1_mut, remaining_1 = remaining_1_mut;
            if (!isEmpty(remaining_1)) {
                if (!isEmpty(definitions_1)) {
                    if (head(definitions_1).Repeatable) {
                        const enumerator_5 = getEnumerator(remaining_1);
                        try {
                            while (enumerator_5["System.Collections.IEnumerator.MoveNext"]()) {
                                add(head(definitions_1).Name, enumerator_5["System.Collections.Generic.IEnumerator`1.get_Current"]());
                            }
                        }
                        finally {
                            disposeSafe(enumerator_5);
                        }
                    }
                    else {
                        add(head(definitions_1).Name, head(remaining_1));
                        definitions_1_mut = tail(definitions_1);
                        remaining_1_mut = tail(remaining_1);
                        continue assign;
                    }
                }
                else if (restName == null) {
                    const enumerator_4 = getEnumerator(remaining_1);
                    try {
                        while (enumerator_4["System.Collections.IEnumerator.MoveNext"]()) {
                            let value_1;
                            const token_13 = enumerator_4["System.Collections.Generic.IEnumerator`1.get_Current"]();
                            if ((uncertain != null) ? ((value_1 = uncertain, exists((extra_1) => equals(extra_1.Source, token_13.Source), extras(arguments$, ofSeq(filter((operand) => !equals(operand.Source, value_1.Source), operands)))))) : true) {
                                fail(new CliErrorKind(/* UnexpectedArgument */ 7, [token_13.Text]), token_13);
                            }
                        }
                    }
                    finally {
                        disposeSafe(enumerator_4);
                    }
                }
                else {
                    const name_4 = (typeof restName === "string") ? restName : value_3(restName);
                    const enumerator_3 = getEnumerator(remaining_1);
                    try {
                        while (enumerator_3["System.Collections.IEnumerator.MoveNext"]()) {
                            add(name_4, enumerator_3["System.Collections.Generic.IEnumerator`1.get_Current"]());
                        }
                    }
                    finally {
                        disposeSafe(enumerator_3);
                    }
                }
            }
            break;
        }
    };
    assign(arguments$, ofSeq(operands));
    const enumerator_6 = getEnumerator(options);
    try {
        while (enumerator_6["System.Collections.IEnumerator.MoveNext"]()) {
            const metadata_26 = enumerator_6["System.Collections.Generic.IEnumerator`1.get_Current"]();
            const matchValue_11 = metadata_26.EnvironmentVariable;
            let matchResult_4, name_6;
            if (matchValue_11 != null) {
                if (((typeof matchValue_11 === "string") ? matchValue_11 : value_3(matchValue_11), !values.has(metadata_26.Long))) {
                    matchResult_4 = 0;
                    name_6 = ((typeof matchValue_11 === "string") ? matchValue_11 : value_3(matchValue_11));
                }
                else {
                    matchResult_4 = 1;
                }
            }
            else {
                matchResult_4 = 1;
            }
            switch (matchResult_4) {
                case 0: {
                    const matchValue_12 = environment(name_6);
                    if (matchValue_12 == null) {
                    }
                    else {
                        add(metadata_26.Long, new Token((typeof matchValue_12 === "string") ? matchValue_12 : value_3(matchValue_12), new Source(/* EnvironmentVariable */ 1, [name_6]), new Source(/* EnvironmentVariable */ 1, [name_6])));
                    }
                    break;
                }
            }
            const matchValue_13 = metadata_26.ConfigurationKey;
            let matchResult_5, key_3;
            if (matchValue_13 != null) {
                if (((typeof matchValue_13 === "string") ? matchValue_13 : value_3(matchValue_13), !values.has(metadata_26.Long))) {
                    matchResult_5 = 0;
                    key_3 = ((typeof matchValue_13 === "string") ? matchValue_13 : value_3(matchValue_13));
                }
                else {
                    matchResult_5 = 1;
                }
            }
            else {
                matchResult_5 = 1;
            }
            switch (matchResult_5) {
                case 0: {
                    const matchValue_14 = configuration(key_3);
                    if (matchValue_14 == null) {
                    }
                    else {
                        add(metadata_26.Long, new Token((typeof matchValue_14 === "string") ? matchValue_14 : value_3(matchValue_14), new Source(/* Configuration */ 2, [key_3]), new Source(/* Configuration */ 2, [key_3])));
                    }
                    break;
                }
            }
        }
    }
    finally {
        disposeSafe(enumerator_6);
    }
    const parsed = new Map([]);
    let enumerator_7 = getEnumerator(values);
    try {
        while (enumerator_7["System.Collections.IEnumerator.MoveNext"]()) {
            const pair = enumerator_7["System.Collections.Generic.IEnumerator`1.get_Current"]();
            parsed.set(pair[0], ofSeq(pair[1]));
        }
    }
    finally {
        disposeSafe(enumerator_7);
    }
    return new Tokenized(parsed, ofSeq(errors), (uncertain != null) ? ((value_2 = uncertain, ofSeq(map_1((_arg_1) => _arg_1.Source, skipWhile((operand_1) => !equals(operand_1.Source, value_2.Source), operands))))) : empty());
}

