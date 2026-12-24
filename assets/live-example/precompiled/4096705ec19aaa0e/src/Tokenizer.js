
import { substring, endsWith, split, startsWith } from "fable-library-js/String.js";
import { FSharpRef, Record } from "fable-library-js/Types.js";
import { record_type, class_type, list_type, string_type } from "fable-library-js/Reflection.js";
import { Token, OptionMetadataModule_negation, OptionMetadataModule_names, OptionMetadataModule_hasName, ItemModule_rest, ItemModule_arguments, ItemModule_options, Token_$reflection } from "./Advanced.js";
import { Source, CliErrorKind, CliErrorModule_create, Source_$reflection, CliError_$reflection } from "./Types.js";
import { equals, throwOptionHasNoValue, disposeSafe, getEnumerator, defaultOf } from "fable-library-js/Util.js";
import { tryGetValue } from "fable-library-js/MapUtil.js";
import { ofSeq, exists, tail, empty as empty_1, head, tryLast, map, isEmpty, filter, tryFind } from "fable-library-js/List.js";
import { BuiltInOption, BuiltIn_optionName, BuiltIn_shortHelp } from "./BuiltIn.js";
import { ShapeModule_anyValue, ShapeModule_step } from "./Shape.js";
import { arrayItem, addRangeInPlace } from "fable-library-js/Array.js";
import { closest } from "./Suggest.js";
import { skipWhile, map as map_1, filter as filter_1, empty, collect, append, delay, toList } from "fable-library-js/Seq.js";
import { Some, value as value_3 } from "fable-library-js/Option.js";

export function isOption(text) {
    if (startsWith(text, "-", 4)) {
        return text.length > 1;
    }
    else {
        return false;
    }
}

export class Tokenized extends Record {
    constructor(Values, Errors, Blamed, Uncertain) {
        super();
        this.Values = Values;
        this.Errors = Errors;
        this.Blamed = Blamed;
        this.Uncertain = Uncertain;
    }
}

export function Tokenized_$reflection() {
    return record_type("EasyBuild.Cli.Tokenizer.Tokenized", [], Tokenized, () => [["Values", class_type("System.Collections.Generic.IReadOnlyDictionary`2", [string_type, list_type(Token_$reflection())])], ["Errors", list_type(CliError_$reflection())], ["Blamed", list_type(string_type)], ["Uncertain", list_type(Source_$reflection())]]);
}

export function tokenize(environment, configuration, stopAtFirstPositional, builtInOptions, items, tokens) {
    let value_2;
    const options = ItemModule_options(items);
    const arguments$ = ItemModule_arguments(items);
    const restName = ItemModule_rest(items);
    const values = new Map([]);
    const errors = [];
    const blamed = [];
    const operands = [];
    let uncertain = undefined;
    const add = (key, token) => {
        let matchValue;
        const cell = new FSharpRef(defaultOf());
        matchValue = [tryGetValue(values, key, cell), cell.contents];
        if (matchValue[0]) {
            void (matchValue[1].push(token));
        }
        else {
            values.set(key, [token]);
        }
    };
    const fail = (kind, token_1) => {
        void (errors.push(CliErrorModule_create(kind, token_1.Source)));
    };
    const blame = (name) => {
        const matchValue_1 = tryFind((metadata) => OptionMetadataModule_hasName(name, metadata), options);
        if (matchValue_1 == null) {
        }
        else {
            const metadata_1 = matchValue_1;
            void (blamed.push(metadata_1.Long));
        }
    };
    const shortHelp = "-" + BuiltIn_shortHelp;
    const loop = (tokens_1_mut) => {
        loop:
        while (true) {
            const tokens_1 = tokens_1_mut;
            let next, last, metadata_3, rest, enumerator;
            const matchValue_2 = ShapeModule_step(options, ShapeModule_anyValue, tokens_1);
            if (matchValue_2 != null) {
                switch (matchValue_2.Shape.tag) {
                    case 0: {
                        const rest_2 = matchValue_2.Rest;
                        addRangeInPlace(rest_2, operands);
                        break;
                    }
                    case 2: {
                        const option_1 = matchValue_2.Shape.fields[0];
                        const step = matchValue_2;
                        const token_4 = matchValue_2.Token;
                        const isLong = startsWith(token_4.Text, "--", 4);
                        const name_4 = arrayItem(0, split(token_4.Text, ["="], undefined, 0));
                        const matchValue_3 = option_1.Known;
                        let matchResult, metadata_6, known;
                        if (isEmpty(matchValue_3)) {
                            if ((isLong && (option_1.Inline != null)) && (name_4 === BuiltIn_optionName(BuiltInOption.Help))) {
                                matchResult = 1;
                            }
                            else {
                                matchResult = 2;
                                known = matchValue_3;
                            }
                        }
                        else if (isEmpty(tail(matchValue_3))) {
                            if ((isLong && (option_1.Inline != null)) && (head(matchValue_3).Placeholder == null)) {
                                matchResult = 0;
                                metadata_6 = head(matchValue_3);
                            }
                            else {
                                matchResult = 2;
                                known = matchValue_3;
                            }
                        }
                        else {
                            matchResult = 2;
                            known = matchValue_3;
                        }
                        switch (matchResult) {
                            case 0: {
                                fail(new CliErrorKind(/* UnexpectedValue */ 8, [name_4]), token_4);
                                blame(name_4);
                                tokens_1_mut = step.Rest;
                                continue loop;
                                break;
                            }
                            case 1: {
                                fail(new CliErrorKind(/* UnexpectedValue */ 8, [name_4]), token_4);
                                tokens_1_mut = step.Rest;
                                continue loop;
                                break;
                            }
                            case 2: {
                                let unknown;
                                const matchValue_4 = filter((y) => (shortHelp !== y), option_1.Unknown);
                                unknown = (isEmpty(matchValue_4) ? option_1.Unknown : matchValue_4);
                                const enumerator_1 = getEnumerator(unknown);
                                try {
                                    while (enumerator_1["System.Collections.IEnumerator.MoveNext"]()) {
                                        const unknownName = enumerator_1["System.Collections.Generic.IEnumerator`1.get_Current"]();
                                        const suggested = isLong ? closest(toList(delay(() => append(collect((metadata_4) => (!metadata_4.Hidden ? append(OptionMetadataModule_names(metadata_4), delay(() => (metadata_4.Negatable ? map(OptionMetadataModule_negation, OptionMetadataModule_names(metadata_4)) : empty()))) : empty()), options), delay(() => builtInOptions)))), unknownName) : undefined;
                                        fail(new CliErrorKind(/* UnknownOption */ 0, [unknownName, suggested]), token_4);
                                        const option_3 = suggested;
                                        if (option_3 != null) {
                                            blame((typeof option_3 === "string") ? option_3 : value_3(option_3));
                                        }
                                    }
                                }
                                finally {
                                    disposeSafe(enumerator_1);
                                }
                                const matchValue_5 = tryLast(unknown);
                                let matchResult_1, last_1;
                                if (matchValue_5 != null) {
                                    if ((last = ((typeof matchValue_5 === "string") ? matchValue_5 : value_3(matchValue_5)), (option_1.Inline == null) && endsWith(token_4.Text, substring(last, 1), 4))) {
                                        matchResult_1 = 0;
                                        last_1 = ((typeof matchValue_5 === "string") ? matchValue_5 : value_3(matchValue_5));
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
                                        const rest_1 = step.Rest;
                                        let matchResult_2, next_1;
                                        if (!isEmpty(rest_1)) {
                                            if ((next = head(rest_1), ((uncertain == null) && (next.Text !== "--")) && !isOption(next.Text))) {
                                                matchResult_2 = 0;
                                                next_1 = head(rest_1);
                                            }
                                            else {
                                                matchResult_2 = 1;
                                            }
                                        }
                                        else {
                                            matchResult_2 = 1;
                                        }
                                        switch (matchResult_2) {
                                            case 0: {
                                                uncertain = next_1;
                                                break;
                                            }
                                        }
                                        break;
                                    }
                                }
                                const enumerator_2 = getEnumerator(known);
                                try {
                                    while (enumerator_2["System.Collections.IEnumerator.MoveNext"]()) {
                                        let opt_1, opt_2, opt;
                                        const metadata_7 = enumerator_2["System.Collections.Generic.IEnumerator`1.get_Current"]();
                                        const matchValue_7 = option_1.Inline;
                                        const matchValue_8 = step.Value;
                                        if (metadata_7.Placeholder != null) {
                                            if (matchValue_7 == null) {
                                                if (metadata_7.ImplicitValue != null) {
                                                    add(metadata_7.Long, new Token((opt_1 = metadata_7.ImplicitValue, (opt_1 == null) ? throwOptionHasNoValue() : ((typeof opt_1 === "string") ? opt_1 : value_3(opt_1))), token_4.Source, token_4.OptionSource));
                                                }
                                                else if (matchValue_8 == null) {
                                                    fail(new CliErrorKind(/* MissingOptionValue */ 2, [isLong ? name_4 : ("-" + ((opt_2 = metadata_7.Short, (opt_2 == null) ? throwOptionHasNoValue() : ((opt_2 instanceof Some) ? opt_2.value : opt_2)))), (opt = metadata_7.Placeholder, (opt == null) ? throwOptionHasNoValue() : ((typeof opt === "string") ? opt : value_3(opt)))]), token_4);
                                                    if (isLong) {
                                                        blame(name_4);
                                                    }
                                                    else {
                                                        void (blamed.push(metadata_7.Long));
                                                    }
                                                }
                                                else {
                                                    const value = matchValue_8;
                                                    add(metadata_7.Long, new Token(value.Text, value.Source, token_4.Source));
                                                }
                                            }
                                            else {
                                                const text = (typeof matchValue_7 === "string") ? matchValue_7 : value_3(matchValue_7);
                                                add(metadata_7.Long, new Token(text, token_4.Source, token_4.OptionSource));
                                            }
                                        }
                                        else {
                                            add(metadata_7.Long, new Token((isLong && !OptionMetadataModule_hasName(name_4, metadata_7)) ? "false" : "true", token_4.Source, token_4.OptionSource));
                                        }
                                    }
                                }
                                finally {
                                    disposeSafe(enumerator_2);
                                }
                                const matchValue_10 = option_1.Rest;
                                if (matchValue_10 == null) {
                                    tokens_1_mut = step.Rest;
                                    continue loop;
                                }
                                else {
                                    tokens_1_mut = ((metadata_3 = matchValue_10, (rest = step.Rest, (metadata_3.RestName != null) ? (((enumerator = getEnumerator(rest), (() => {
                                        try {
                                            while (enumerator["System.Collections.IEnumerator.MoveNext"]()) {
                                                const token_3 = enumerator["System.Collections.Generic.IEnumerator`1.get_Current"]();
                                                add(metadata_3.Long, new Token(token_3.Text, token_3.Source, token_4.Source));
                                            }
                                        }
                                        finally {
                                            disposeSafe(enumerator);
                                        }
                                    })()), empty_1())) : rest)));
                                    continue loop;
                                }
                                break;
                            }
                        }
                        break;
                    }
                    default: {
                        const rest_3 = matchValue_2.Rest;
                        const token_5 = matchValue_2.Token;
                        void (operands.push(token_5));
                        if (stopAtFirstPositional) {
                            addRangeInPlace(rest_3, operands);
                        }
                        else {
                            tokens_1_mut = rest_3;
                            continue loop;
                        }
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
                        return empty_1();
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
                return empty_1();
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
                            const token_8 = enumerator_4["System.Collections.Generic.IEnumerator`1.get_Current"]();
                            if ((uncertain != null) ? ((value_1 = uncertain, exists((extra_1) => equals(extra_1.Source, token_8.Source), extras(arguments$, ofSeq(filter_1((operand) => !equals(operand.Source, value_1.Source), operands)))))) : true) {
                                fail(new CliErrorKind(/* UnexpectedArgument */ 7, [token_8.Text]), token_8);
                            }
                        }
                    }
                    finally {
                        disposeSafe(enumerator_4);
                    }
                }
                else {
                    const name_5 = (typeof restName === "string") ? restName : value_3(restName);
                    const enumerator_3 = getEnumerator(remaining_1);
                    try {
                        while (enumerator_3["System.Collections.IEnumerator.MoveNext"]()) {
                            add(name_5, enumerator_3["System.Collections.Generic.IEnumerator`1.get_Current"]());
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
            const metadata_9 = enumerator_6["System.Collections.Generic.IEnumerator`1.get_Current"]();
            const fallback = (name_6, read, source_2) => {
                let matchResult_3, name_8;
                if (name_6 != null) {
                    if (((typeof name_6 === "string") ? name_6 : value_3(name_6), !values.has(metadata_9.Long))) {
                        matchResult_3 = 0;
                        name_8 = ((typeof name_6 === "string") ? name_6 : value_3(name_6));
                    }
                    else {
                        matchResult_3 = 1;
                    }
                }
                else {
                    matchResult_3 = 1;
                }
                switch (matchResult_3) {
                    case 0: {
                        const matchValue_13 = read(name_8);
                        if (matchValue_13 == null) {
                        }
                        else {
                            add(metadata_9.Long, new Token((typeof matchValue_13 === "string") ? matchValue_13 : value_3(matchValue_13), source_2(name_8), source_2(name_8)));
                        }
                        break;
                    }
                    case 1: {
                        break;
                    }
                }
            };
            fallback(metadata_9.EnvironmentVariable, environment, (name_9) => (new Source(/* EnvironmentVariable */ 1, [name_9])));
            fallback(metadata_9.ConfigurationKey, configuration, (key_1) => (new Source(/* Configuration */ 2, [key_1])));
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
    return new Tokenized(parsed, ofSeq(errors), ofSeq(blamed), (uncertain != null) ? ((value_2 = uncertain, ofSeq(map_1((_arg) => _arg.Source, skipWhile((operand_1) => !equals(operand_1.Source, value_2.Source), operands))))) : empty_1());
}

