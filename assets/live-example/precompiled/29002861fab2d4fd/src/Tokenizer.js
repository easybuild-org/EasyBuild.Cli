
import { substring, split, getCharAtIndex, startsWith } from "fable-library-js/String.js";
import { ofSeq, map, tail, head, isEmpty, empty, exists, tryFind } from "fable-library-js/List.js";
import { Token, ItemModule_rest, ItemModule_arguments, ItemModule_options, Token_$reflection, OptionMetadataModule_names, OptionMetadataModule_negation, OptionMetadataModule_tryFindShort, OptionMetadataModule_hasName } from "./Advanced.js";
import { addRangeInPlace, arrayItem } from "fable-library-js/Array.js";
import { FSharpRef, Record } from "fable-library-js/Types.js";
import { record_type, class_type, list_type, string_type } from "fable-library-js/Reflection.js";
import { Source, CliErrorKind, CliErrorModule_create, Source_$reflection, CliError_$reflection } from "./Types.js";
import { equals, throwOptionHasNoValue, defaultOf, disposeSafe, getEnumerator } from "fable-library-js/Util.js";
import { tryGetValue } from "fable-library-js/MapUtil.js";
import { value as value_3 } from "fable-library-js/Option.js";
import { closest } from "./Suggest.js";
import { skipWhile, map as map_1, filter, empty as empty_1, collect, append, delay, toList } from "fable-library-js/Seq.js";
import { isSurrogatePair } from "fable-library-js/Char.js";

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
                const matchValue = OptionMetadataModule_tryFindShort(text[index] ?? getCharAtIndex(text, index), options);
                let matchResult, metadata_2;
                if (matchValue != null) {
                    if (matchValue.Placeholder != null) {
                        matchResult = 0;
                        metadata_2 = matchValue;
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
                        if ((index === ((text.length - 1) | 0)) && takesNextToken(metadata_2)) {
                            return metadata_2;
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
                    const matchValue = OptionMetadataModule_tryFindShort(text[index] ?? getCharAtIndex(text, index), options);
                    let matchResult, metadata_3, metadata_4;
                    if (matchValue != null) {
                        if (matchValue.RestName != null) {
                            matchResult = 0;
                            metadata_3 = matchValue;
                        }
                        else if (matchValue.Placeholder != null) {
                            matchResult = 1;
                            metadata_4 = matchValue;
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
                            return metadata_3;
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
                const matchValue = OptionMetadataModule_tryFindShort(text[index] ?? getCharAtIndex(text, index), options);
                if (matchValue == null) {
                    return false;
                }
                else if (matchValue.Placeholder == null) {
                    const metadata_1 = matchValue;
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
                    const matchValue = OptionMetadataModule_tryFindShort(text[index] ?? getCharAtIndex(text, index), options);
                    if (matchValue == null) {
                        return false;
                    }
                    else if (matchValue.Placeholder != null) {
                        const metadata_2 = matchValue;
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
                    let matchResult_2, metadata_7, afterValue_1, metadata_8, next_3, metadata_9, metadata_10;
                    if (matchValue_4 == null) {
                        matchResult_2 = 4;
                    }
                    else if (inlineValue == null) {
                        if (isEmpty(tail(tokens_1))) {
                            if (takesNextToken(matchValue_4)) {
                                matchResult_2 = 2;
                                metadata_9 = matchValue_4;
                            }
                            else {
                                matchResult_2 = 3;
                                metadata_10 = matchValue_4;
                            }
                        }
                        else if (takesNextToken(matchValue_4)) {
                            matchResult_2 = 1;
                            afterValue_1 = tail(tail(tokens_1));
                            metadata_8 = matchValue_4;
                            next_3 = head(tail(tokens_1));
                        }
                        else {
                            matchResult_2 = 3;
                            metadata_10 = matchValue_4;
                        }
                    }
                    else if (matchValue_4.Placeholder == null) {
                        matchResult_2 = 0;
                        metadata_7 = matchValue_4;
                    }
                    else {
                        matchResult_2 = 3;
                        metadata_10 = matchValue_4;
                    }
                    switch (matchResult_2) {
                        case 0: {
                            fail(new CliErrorKind(/* UnexpectedValue */ 8, [name_2]), head(tokens_1));
                            tokens_1_mut = tail(tokens_1);
                            continue loop;
                            break;
                        }
                        case 1: {
                            add(metadata_8.Long, new Token(next_3.Text, next_3.Source, head(tokens_1).Source));
                            tokens_1_mut = takenBy(metadata_8, head(tokens_1), afterValue_1);
                            continue loop;
                            break;
                        }
                        case 2: {
                            missingValue(name_2, metadata_9, head(tokens_1));
                            break;
                        }
                        case 3: {
                            add(metadata_10.Long, new Token((inlineValue == null) ? ((metadata_10.Placeholder == null) ? "true" : ((opt_1 = metadata_10.ImplicitValue, (opt_1 == null) ? throwOptionHasNoValue() : ((typeof opt_1 === "string") ? opt_1 : value_3(opt_1))))) : ((typeof inlineValue === "string") ? inlineValue : value_3(inlineValue)), head(tokens_1).Source, head(tokens_1).OptionSource));
                            tokens_1_mut = takenBy(metadata_10, head(tokens_1), tail(tokens_1));
                            continue loop;
                            break;
                        }
                        case 4: {
                            let negated;
                            if (startsWith(name_2, "--no-", 4)) {
                                const option_2 = find(byLong, "--" + substring(name_2, 5));
                                negated = ((option_2 != null) ? (option_2.Negatable ? option_2 : undefined) : undefined);
                            }
                            else {
                                negated = undefined;
                            }
                            let matchResult_3, metadata_11;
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
                                metadata_11 = negated;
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
                                    add(metadata_11.Long, new Token("false", head(tokens_1).Source, head(tokens_1).OptionSource));
                                    break;
                                }
                                case 3: {
                                    fail(new CliErrorKind(/* UnknownOption */ 0, [name_2, closest(toList(delay(() => append(collect((metadata_12) => (!metadata_12.Hidden ? append(OptionMetadataModule_names(metadata_12), delay(() => (metadata_12.Negatable ? map(OptionMetadataModule_negation, OptionMetadataModule_names(metadata_12)) : empty_1()))) : empty_1()), options), delay(() => builtInOptions)))), name_2)]), head(tokens_1));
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
                            let scan, metadata_17, opt_2;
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
                                                    const metadata_14 = matchValue_7;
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
                                        const width = (isSurrogatePair(text, index_2) ? 2 : 1) | 0;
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
                                    const metadata_18 = matchValue_8;
                                    add(metadata_18.Long, new Token("true", head(tokens_1).Source, head(tokens_1).OptionSource));
                                    index_2_mut = ((index_2 + 1) | 0);
                                    restFlag_mut = ((metadata_18.RestName != null) ? metadata_18 : restFlag);
                                    rest_8_mut = rest_8;
                                    continue shorts;
                                }
                                else if ((metadata_17 = matchValue_8, (((index_2 + 1) | 0) < text.length) ? true : (metadata_17.ImplicitValue != null))) {
                                    const metadata_19 = matchValue_8;
                                    add(metadata_19.Long, new Token((((index_2 + 1) | 0) < text.length) ? substring(text, (index_2 + 1) | 0) : ((opt_2 = metadata_19.ImplicitValue, (opt_2 == null) ? throwOptionHasNoValue() : ((typeof opt_2 === "string") ? opt_2 : value_3(opt_2)))), head(tokens_1).Source, head(tokens_1).OptionSource));
                                    return finish(takenBy(metadata_19, head(tokens_1), rest_8));
                                }
                                else {
                                    const metadata_20 = matchValue_8;
                                    if (isEmpty(rest_8)) {
                                        missingValue("-" + (text[index_2] ?? getCharAtIndex(text, index_2)), metadata_20, head(tokens_1));
                                        return empty();
                                    }
                                    else {
                                        const next_4 = head(rest_8);
                                        add(metadata_20.Long, new Token(next_4.Text, next_4.Source, head(tokens_1).Source));
                                        return finish(takenBy(metadata_20, head(tokens_1), tail(rest_8)));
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
            const metadata_21 = enumerator_6["System.Collections.Generic.IEnumerator`1.get_Current"]();
            const fallback = (name_5, read, source_2) => {
                let matchResult_4, name_7;
                if (name_5 != null) {
                    if (((typeof name_5 === "string") ? name_5 : value_3(name_5), !values.has(metadata_21.Long))) {
                        matchResult_4 = 0;
                        name_7 = ((typeof name_5 === "string") ? name_5 : value_3(name_5));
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
                        const matchValue_11 = read(name_7);
                        if (matchValue_11 == null) {
                        }
                        else {
                            add(metadata_21.Long, new Token((typeof matchValue_11 === "string") ? matchValue_11 : value_3(matchValue_11), source_2(name_7), source_2(name_7)));
                        }
                        break;
                    }
                    case 1: {
                        break;
                    }
                }
            };
            fallback(metadata_21.EnvironmentVariable, environment, (name_8) => (new Source(/* EnvironmentVariable */ 1, [name_8])));
            fallback(metadata_21.ConfigurationKey, configuration, (key_2) => (new Source(/* Configuration */ 2, [key_2])));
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

