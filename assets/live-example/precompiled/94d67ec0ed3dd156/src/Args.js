
import { defaultOf, physicalHash } from "fable-library-js/Util.js";
import { FSharpRef, Record } from "fable-library-js/Types.js";
import { Item, ItemModule_flatten, ItemModule_key, Token_$reflection, Item_$reflection } from "./Advanced.js";
import { record_type, lambda_type, union_type, class_type, string_type, list_type } from "fable-library-js/Reflection.js";
import { CliErrorKind, CliErrorModule_create, CliError_$reflection } from "./Types.js";
import { Result_Bind, Result_Map, Result_ToOption, Result_MapError, FSharpResult$2 } from "fable-library-js/Result.js";
import { tryGetValue } from "fable-library-js/MapUtil.js";
import { tryFind, append, cons, filter, head, tail, choose, isEmpty, collect, map, singleton, empty } from "fable-library-js/List.js";
import { some, defaultArg, value as value_1 } from "fable-library-js/Option.js";
import { join as join_1 } from "fable-library-js/String.js";

/**
 * The definition of a set of options and arguments that gives a value of type <c>'T</c>.
 * 
 * Help, completion and verification read the items without parsing.
 */
export class Args$1 extends Record {
    constructor(Items, Run) {
        super();
        this.Items = Items;
        this.Run = Run;
    }
    Equals(other) {
        return this === other;
    }
    GetHashCode() {
        return physicalHash(this);
    }
}

export function Args$1_$reflection(gen0) {
    return record_type("EasyBuild.Cli.Args`1", [gen0], Args$1, () => [["Items", list_type(Item_$reflection())], ["Run", lambda_type(class_type("System.Collections.Generic.IReadOnlyDictionary`2", [string_type, list_type(Token_$reflection())]), union_type("Microsoft.FSharp.Core.FSharpResult`2", [gen0, list_type(CliError_$reflection())], FSharpResult$2, () => [[["ResultValue", gen0]], [["ErrorValue", list_type(CliError_$reflection())]]]))]]);
}

export function Parsing_tokensOf(key, values) {
    let matchValue;
    const cell = new FSharpRef(defaultOf());
    matchValue = [tryGetValue(values, key, cell), cell.contents];
    if (matchValue[0]) {
        return matchValue[1];
    }
    else {
        return empty();
    }
}

export function Parsing_isFromCommandLine(token) {
    const matchValue = token.Source;
    switch (matchValue.tag) {
        case 1:
        case 2:
            return false;
        default:
            return true;
    }
}

export function Parsing_parseToken(value, key, token) {
    return Result_MapError((reason) => singleton(CliErrorModule_create(new CliErrorKind(/* InvalidValue */ 3, [key, reason]), token.Source)), (() => {
        try {
            return value.Parse(token.Text);
        }
        catch (error) {
            return new FSharpResult$2(/* Error */ 1, [`'${token.Text || ""}' is not valid: ${error.message || ""}`]);
        }
    })());
}

/**
 * Gives the errors of all the tokens, not only the first.
 */
export function Parsing_parseAll(value, key, tokens) {
    const results = map((token) => Parsing_parseToken(value, key, token), tokens);
    const errors_1 = collect((_arg) => {
        if (_arg.tag === 0) {
            return empty();
        }
        else {
            return _arg.fields[0];
        }
    }, results);
    if (isEmpty(errors_1)) {
        return new FSharpResult$2(/* Ok */ 0, [choose(Result_ToOption, results)]);
    }
    else {
        return new FSharpResult$2(/* Error */ 1, [errors_1]);
    }
}

export function Parsing_parseSingle(value, key, values, whenMissing) {
    const matchValue = Parsing_tokensOf(key, values);
    if (!isEmpty(matchValue)) {
        if (!isEmpty(tail(matchValue))) {
            return new FSharpResult$2(/* Error */ 1, [singleton(CliErrorModule_create(new CliErrorKind(/* RepeatedOption */ 6, [key]), head(tail(matchValue)).OptionSource))]);
        }
        else {
            return Parsing_parseToken(value, key, head(matchValue));
        }
    }
    else {
        return whenMissing();
    }
}

export function Parsing_isOff(text) {
    const matchValue = text.toLowerCase();
    switch (matchValue) {
        case "false":
        case "0":
        case "no":
        case "off":
        case "":
            return true;
        default:
            return false;
    }
}

/**
 * The tokens that select a group, with the name of their option or argument. A flag that the environment or the configuration turns off does not.
 */
export function Parsing_selectingKeys(items, values) {
    return collect((item) => {
        let tokens;
        const matchValue = ItemModule_key(item);
        if (matchValue == null) {
            tokens = empty();
        }
        else {
            const key = (typeof matchValue === "string") ? matchValue : value_1(matchValue);
            tokens = map((token) => [key, token], Parsing_tokensOf(key, values));
        }
        let matchResult, metadata_1;
        if (item.tag === 0) {
            if (item.fields[0].Placeholder == null) {
                matchResult = 0;
                metadata_1 = item.fields[0];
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
                return filter((tupledArg) => {
                    const token_1 = tupledArg[1];
                    if (Parsing_isFromCommandLine(token_1)) {
                        return true;
                    }
                    else {
                        return !Parsing_isOff(token_1.Text);
                    }
                }, tokens);
            default:
                return tokens;
        }
    }, ItemModule_flatten(items));
}

export function Parsing_describe(items) {
    const join = (separator, names) => join_1(separator, filter((name) => (name !== ""), names));
    return join(" + ", map((_arg) => {
        let matchResult, children;
        switch (_arg.tag) {
            case 3: {
                matchResult = 0;
                break;
            }
            case 4: {
                matchResult = 1;
                children = _arg.fields[0];
                break;
            }
            case 5: {
                matchResult = 1;
                children = _arg.fields[1];
                break;
            }
            default:
                matchResult = 2;
        }
        switch (matchResult) {
            case 0:
                return join(" or ", map(Parsing_describe, _arg.fields[0]));
            case 1:
                return Parsing_describe(children);
            default:
                return defaultArg(ItemModule_key(_arg), "");
        }
    }, items));
}

function Parsing_withoutHidden(items) {
    return choose((_arg) => {
        let matchResult, metadata_1, alternatives, children, children_1, heading, item;
        switch (_arg.tag) {
            case 0: {
                if (_arg.fields[0].Hidden) {
                    matchResult = 0;
                    metadata_1 = _arg.fields[0];
                }
                else {
                    matchResult = 4;
                    item = _arg;
                }
                break;
            }
            case 3: {
                matchResult = 1;
                alternatives = _arg.fields[0];
                break;
            }
            case 4: {
                matchResult = 2;
                children = _arg.fields[0];
                break;
            }
            case 5: {
                matchResult = 3;
                children_1 = _arg.fields[1];
                heading = _arg.fields[0];
                break;
            }
            default: {
                matchResult = 4;
                item = _arg;
            }
        }
        switch (matchResult) {
            case 0:
                return undefined;
            case 1:
                return new Item(/* Exclusive */ 3, [map(Parsing_withoutHidden, alternatives)]);
            case 2:
                return new Item(/* AllOrNone */ 4, [Parsing_withoutHidden(children)]);
            case 3:
                return new Item(/* Section */ 5, [heading, Parsing_withoutHidden(children_1)]);
            default:
                return item;
        }
    }, items);
}

function Parsing_requiredOnly(items) {
    return choose((_arg) => {
        let matchResult, metadata_2, metadata_3, children, heading, item;
        switch (_arg.tag) {
            case 4:
            case 2: {
                matchResult = 2;
                break;
            }
            case 0: {
                if (!_arg.fields[0].Required) {
                    matchResult = 0;
                    metadata_2 = _arg.fields[0];
                }
                else {
                    matchResult = 4;
                    item = _arg;
                }
                break;
            }
            case 1: {
                if (!_arg.fields[0].Required) {
                    matchResult = 1;
                    metadata_3 = _arg.fields[0];
                }
                else {
                    matchResult = 4;
                    item = _arg;
                }
                break;
            }
            case 5: {
                matchResult = 3;
                children = _arg.fields[1];
                heading = _arg.fields[0];
                break;
            }
            default: {
                matchResult = 4;
                item = _arg;
            }
        }
        switch (matchResult) {
            case 0:
                return undefined;
            case 1:
                return undefined;
            case 2:
                return undefined;
            case 3:
                return new Item(/* Section */ 5, [heading, Parsing_requiredOnly(children)]);
            default:
                return item;
        }
    }, items);
}

/**
 * The names in <c>MissingAlternative</c>: the required options and arguments of each alternative, or all of them when it has none.
 * Without the hidden options, unless all the alternatives are hidden.
 */
export function Parsing_alternativeNames(alternatives) {
    const names = (alternatives_1) => filter((name) => (name !== ""), map(Parsing_describe, alternatives_1));
    const alternatives_2 = map((alternative) => {
        const matchValue = Parsing_requiredOnly(alternative);
        if (Parsing_describe(matchValue) !== "") {
            return matchValue;
        }
        else {
            return alternative;
        }
    }, alternatives);
    const matchValue_1 = names(map(Parsing_withoutHidden, alternatives_2));
    if (isEmpty(matchValue_1)) {
        return names(alternatives_2);
    }
    else {
        return matchValue_1;
    }
}

/**
 * The alternatives of each <c>Args.oneOf</c>.
 */
export function Parsing_exclusiveGroups(items) {
    return collect((_arg) => {
        let matchResult, children;
        switch (_arg.tag) {
            case 0:
            case 1:
            case 2: {
                matchResult = 2;
                break;
            }
            case 4: {
                matchResult = 1;
                children = _arg.fields[0];
                break;
            }
            case 5: {
                matchResult = 1;
                children = _arg.fields[1];
                break;
            }
            default:
                matchResult = 0;
        }
        switch (matchResult) {
            case 0: {
                const alternatives = _arg.fields[0];
                return cons(alternatives, collect(Parsing_exclusiveGroups, alternatives));
            }
            case 1:
                return Parsing_exclusiveGroups(children);
            default:
                return empty();
        }
    }, items);
}

/**
 * Gives <c>value</c> and reads no option or argument. Use it to start a pipeline of <c>Args.append</c>.
 */
export function Args_succeed(value) {
    return new Args$1(empty(), (_arg) => (new FSharpResult$2(/* Ok */ 0, [value])));
}

/**
 * Transforms the result.
 */
export function Args_map(mapping, args) {
    return new Args$1(args.Items, (arg) => Result_Map(mapping, args.Run(arg)));
}

/**
 * Combines two definitions. When both fail, the result contains the errors of both.
 */
export function Args_map2(mapping, first, second) {
    return new Args$1(append(first.Items, second.Items), (values) => {
        const matchValue = first.Run(values);
        const matchValue_1 = second.Run(values);
        let matchResult, firstValue, secondValue, firstErrors, secondErrors, errors;
        const copyOfStruct = matchValue;
        if (copyOfStruct.tag === 1) {
            const copyOfStruct_1 = matchValue_1;
            if (copyOfStruct_1.tag === 0) {
                matchResult = 2;
                errors = copyOfStruct.fields[0];
            }
            else {
                matchResult = 1;
                firstErrors = copyOfStruct.fields[0];
                secondErrors = copyOfStruct_1.fields[0];
            }
        }
        else {
            const copyOfStruct_2 = matchValue_1;
            if (copyOfStruct_2.tag === 1) {
                matchResult = 2;
                errors = copyOfStruct_2.fields[0];
            }
            else {
                matchResult = 0;
                firstValue = copyOfStruct.fields[0];
                secondValue = copyOfStruct_2.fields[0];
            }
        }
        switch (matchResult) {
            case 0:
                return new FSharpResult$2(/* Ok */ 0, [mapping(firstValue, secondValue)]);
            case 1:
                return new FSharpResult$2(/* Error */ 1, [append(firstErrors, secondErrors)]);
            default:
                return new FSharpResult$2(/* Error */ 1, [errors]);
        }
    });
}

/**
 * Applies the function in <c>accumulated</c> to the value of <c>next</c>.
 * 
 * The function receives the values in the order of the <c>append</c> calls.
 */
export function Args_append(next, accumulated) {
    return Args_map2((mapping, value) => mapping(value), accumulated, next);
}

/**
 * Transforms the complete result with a function that can fail. An <c>Error</c> contains the message that the user sees.
 * 
 * The parser reports the error with the other usage errors.
 */
export function Args_tryMap(mapping, args) {
    return new Args$1(args.Items, (values) => Result_Bind((value) => Result_MapError((message) => singleton(CliErrorModule_create(new CliErrorKind(/* Validation */ 12, [message]), undefined)), mapping(value)), args.Run(values)));
}

/**
 * Adds a check on the complete result. An <c>Error</c> contains the message that the user sees.
 * 
 * The parser reports the error with the other usage errors.
 */
export function Args_validate(check, args) {
    return Args_tryMap(check, args);
}

/**
 * Accepts exactly one of the alternatives.
 * 
 * The alternative is the one with options or arguments on the command line.
 * When there is none, it is the one with a value from an environment variable or the configuration. Defaults do not select an alternative.
 */
export function Args_oneOf(alternatives) {
    return new Args$1(singleton(new Item(/* Exclusive */ 3, [map((_arg) => _arg.Items, alternatives)])), (values) => {
        const selecting = (accept) => choose((alternative) => {
            let tupledArg;
            const option_1 = tryFind((arg) => accept(arg[1]), Parsing_selectingKeys(alternative.Items, values));
            if (option_1 != null) {
                return (tupledArg = option_1, [alternative, tupledArg[0], tupledArg[1]]);
            }
            else {
                return undefined;
            }
        }, alternatives);
        let used_1;
        const matchValue = selecting(Parsing_isFromCommandLine);
        used_1 = (isEmpty(matchValue) ? selecting((_arg_1) => true) : matchValue);
        return isEmpty(used_1) ? (new FSharpResult$2(/* Error */ 1, [singleton(CliErrorModule_create(new CliErrorKind(/* MissingAlternative */ 10, [Parsing_alternativeNames(map((_arg_2) => _arg_2.Items, alternatives))]), undefined))])) : (!isEmpty(tail(used_1)) ? (new FSharpResult$2(/* Error */ 1, [singleton(CliErrorModule_create(new CliErrorKind(/* ConflictingAlternatives */ 11, [head(used_1)[1], head(tail(used_1))[1]]), head(tail(used_1))[2].OptionSource))])) : head(used_1)[0].Run(values));
    });
}

/**
 * Accepts all the group or none of it.
 * 
 * The result is <c>None</c> when no option or argument of the group has a value. Defaults do not count.
 */
export function Args_optional(group) {
    return new Args$1(singleton(new Item(/* AllOrNone */ 4, [group.Items])), (values) => (isEmpty(Parsing_selectingKeys(group.Items, values)) ? (new FSharpResult$2(/* Ok */ 0, [undefined])) : Result_Map(some, group.Run(values))));
}

/**
 * Shows the options of the group in a help section with this heading.
 */
export function Args_withHeading(heading, args) {
    return new Args$1(singleton(new Item(/* Section */ 5, [heading, args.Items])), args.Run);
}

/**
 * Collects the positional values that no argument takes. The tokens after <c>--</c> are positional values.
 */
export function Args_rest(name) {
    return new Args$1(singleton(new Item(/* Rest */ 2, [name])), (values) => (new FSharpResult$2(/* Ok */ 0, [map((_arg) => _arg.Text, Parsing_tokensOf(name, values))])));
}

