
import { Union, Record } from "fable-library-js/Types.js";
import { OptionMetadataModule_tryFindShort, OptionMetadataModule_hasName, Token_$reflection, OptionMetadata_$reflection } from "./Advanced.js";
import { union_type, record_type, option_type, string_type, list_type } from "fable-library-js/Reflection.js";
import { getCharAtIndex, startsWith, substring } from "fable-library-js/String.js";
import { tail, head, isEmpty, cons, reverse, append, empty, singleton, ofArray, tryFind } from "fable-library-js/List.js";
import { orElse, toArray } from "fable-library-js/Option.js";
import { isSurrogatePair } from "fable-library-js/Char.js";

/**
 * What a token that starts with <c>-</c> contains.
 */
export class OptionToken extends Record {
    constructor(Known, Unknown, Inline, TakesNext, Rest) {
        super();
        this.Known = Known;
        this.Unknown = Unknown;
        this.Inline = Inline;
        this.TakesNext = TakesNext;
        this.Rest = Rest;
    }
}

export function OptionToken_$reflection() {
    return record_type("EasyBuild.Cli.OptionToken", [], OptionToken, () => [["Known", list_type(OptionMetadata_$reflection())], ["Unknown", list_type(string_type)], ["Inline", option_type(string_type)], ["TakesNext", option_type(OptionMetadata_$reflection())], ["Rest", option_type(OptionMetadata_$reflection())]]);
}

export class Shape extends Union {
    constructor(tag, fields) {
        super();
        this.tag = tag;
        this.fields = fields;
    }
    cases() {
        return ["DoubleDash", "Positional", "Option"];
    }
    static DoubleDash = new Shape(0, []);
    static Positional = new Shape(1, []);
}

export function Shape_$reflection() {
    return union_type("EasyBuild.Cli.Shape", [], Shape, () => [[], [], [["Item", OptionToken_$reflection()]]]);
}

/**
 * A token, and the next one when it is the value of an option in the token.
 */
export class Step extends Record {
    constructor(Token, Shape, Value, Rest) {
        super();
        this.Token = Token;
        this.Shape = Shape;
        this.Value = Value;
        this.Rest = Rest;
    }
}

export function Step_$reflection() {
    return record_type("EasyBuild.Cli.Step", [], Step, () => [["Token", Token_$reflection()], ["Shape", Shape_$reflection()], ["Value", option_type(Token_$reflection())], ["Rest", list_type(Token_$reflection())]]);
}

function ShapeModule_takesNextToken(metadata) {
    if (metadata.Placeholder != null) {
        return metadata.ImplicitValue == null;
    }
    else {
        return false;
    }
}

function ShapeModule_long(options, text) {
    let option_3, metadata_2, option_5;
    let patternInput;
    const matchValue = text.indexOf("=") | 0;
    if (matchValue === -1) {
        patternInput = [text, undefined];
    }
    else {
        const index = matchValue | 0;
        patternInput = [substring(text, 0, index), substring(text, (index + 1) | 0)];
    }
    const name = patternInput[0];
    const inlineValue = patternInput[1];
    const named = tryFind((metadata) => OptionMetadataModule_hasName(name, metadata), options);
    const negated = startsWith(name, "--no-", 4) ? tryFind((metadata_1) => {
        if (metadata_1.Negatable) {
            return OptionMetadataModule_hasName("--" + substring(name, 5), metadata_1);
        }
        else {
            return false;
        }
    }, options) : undefined;
    return new OptionToken(ofArray(toArray(orElse(named, negated))), ((named == null) && (negated == null)) ? singleton(name) : empty(), inlineValue, (option_3 = named, (option_3 != null) ? (((metadata_2 = option_3, (inlineValue == null) && ShapeModule_takesNextToken(metadata_2))) ? option_3 : undefined) : undefined), (option_5 = named, (option_5 != null) ? ((option_5.RestName != null) ? option_5 : undefined) : undefined));
}

function ShapeModule_shorts(options, text) {
    const walk = (index_mut, known_mut, unknown_mut) => {
        walk:
        while (true) {
            const index = index_mut, known = known_mut, unknown = unknown_mut;
            const token = (valueOption) => {
                let option_1, metadata, option_3;
                return new OptionToken(append(reverse(known), ofArray(toArray(valueOption))), reverse(unknown), (((index + 1) | 0) < text.length) ? substring(text, (index + 1) | 0) : undefined, (option_1 = valueOption, (option_1 != null) ? (((metadata = option_1, (index === ((text.length - 1) | 0)) && ShapeModule_takesNextToken(metadata))) ? option_1 : undefined) : undefined), orElse((option_3 = valueOption, (option_3 != null) ? ((option_3.RestName != null) ? option_3 : undefined) : undefined), tryFind((_arg_1) => (_arg_1.RestName != null), known)));
            };
            if (index >= text.length) {
                return token(undefined);
            }
            else {
                const matchValue = OptionMetadataModule_tryFindShort(text[index] ?? getCharAtIndex(text, index), options);
                if (matchValue == null) {
                    const width = (isSurrogatePair(text, index) ? 2 : 1) | 0;
                    index_mut = ((index + width) | 0);
                    known_mut = known;
                    unknown_mut = cons("-" + substring(text, index, width), unknown);
                    continue walk;
                }
                else if (matchValue.Placeholder == null) {
                    const metadata_2 = matchValue;
                    index_mut = ((index + 1) | 0);
                    known_mut = cons(metadata_2, known);
                    unknown_mut = unknown;
                    continue walk;
                }
                else {
                    const metadata_3 = matchValue;
                    return token(metadata_3);
                }
            }
            break;
        }
    };
    return walk(1, empty(), empty());
}

export function ShapeModule_classify(options, text) {
    if (text === "--") {
        return Shape.DoubleDash;
    }
    else if (startsWith(text, "--", 4)) {
        return new Shape(/* Option */ 2, [ShapeModule_long(options, text)]);
    }
    else if (startsWith(text, "-", 4) && (text.length > 1)) {
        return new Shape(/* Option */ 2, [ShapeModule_shorts(options, text)]);
    }
    else {
        return Shape.Positional;
    }
}

export function ShapeModule_step(options, accepts, tokens) {
    if (!isEmpty(tokens)) {
        const token = head(tokens);
        const rest = tail(tokens);
        const shape = ShapeModule_classify(options, token.Text);
        let matchResult, afterValue_1, metadata_1, value_1;
        if (shape.tag === 2) {
            if (shape.fields[0].TakesNext != null) {
                if (!isEmpty(rest)) {
                    if (accepts(shape.fields[0].TakesNext, head(rest))) {
                        matchResult = 0;
                        afterValue_1 = tail(rest);
                        metadata_1 = shape.fields[0].TakesNext;
                        value_1 = head(rest);
                    }
                    else {
                        matchResult = 1;
                    }
                }
                else {
                    matchResult = 1;
                }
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
                return new Step(token, shape, value_1, afterValue_1);
            default:
                return new Step(token, shape, undefined, rest);
        }
    }
    else {
        return undefined;
    }
}

export function ShapeModule_anyValue(_arg, _arg_1) {
    return true;
}

