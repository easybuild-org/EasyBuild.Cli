
import { FSharpRef, toStringOrEmpty, Record, Union } from "fable-library-js/Types.js";
import { list_type, option_type, lambda_type, record_type, string_type, union_type } from "fable-library-js/Reflection.js";
import { defaultOf, int32ToString, compare, stringHash, equals, disposeSafe, getEnumerator, physicalHash } from "fable-library-js/Util.js";
import { Result_Map, Result_Bind, FSharpResult$2 } from "fable-library-js/Result.js";
import { append, ofArray, cons, fold, reverse, head as head_2, tail, tryFind, length as length_2, choose, singleton, map, isEmpty, filter, empty } from "fable-library-js/List.js";
import { exists } from "fable-library-js/Seq.js";
import { isLetter, isDigit, isControl } from "fable-library-js/Char.js";
import { float64ToString, getCharAtIndex, split as split_1, substring, join, startsWith } from "fable-library-js/String.js";
import { isInfinity, tryParse as tryParse_4, max, min } from "fable-library-js/Double.js";
import { tryParse as tryParse_3, abs } from "fable-library-js/Int32.js";
import { distance } from "./Suggest.js";
import { EqualityComparer$1__Equals_5BDDA0, EqualityComparer$1_get_Default } from "fable-library-js/System.Collections.Generic.js";
import { List_countBy } from "fable-library-js/Seq2.js";
import { value as value_2 } from "fable-library-js/Option.js";
import { op_Subtraction, compare as compare_1, op_Multiply, op_Addition, toFloat64, op_Division, toInt64_unchecked } from "fable-library-js/BigInt.js";
import { fromMilliseconds, milliseconds, seconds, minutes, hours, days } from "fable-library-js/TimeSpan.js";
import { tryParse as tryParse_1 } from "fable-library-js/Long.js";
import { Uri } from "fable-library-js/Uri.js";
import { tryParse as tryParse_2 } from "fable-library-js/Guid.js";

/**
 * The kind of path that shell completion offers for a value.
 */
export class ValueHint extends Union {
    constructor(tag, fields) {
        super();
        this.tag = tag;
        this.fields = fields;
    }
    cases() {
        return ["Any", "File", "Directory"];
    }
    static Any = new ValueHint(0, []);
    static File = new ValueHint(1, []);
    static Directory = new ValueHint(2, []);
}

export function ValueHint_$reflection() {
    return union_type("EasyBuild.Cli.ValueHint", [], ValueHint, () => [[], [], []]);
}

/**
 * The path to complete in the text that the user typed.
 */
export class PathCompletion extends Record {
    constructor(Hint, Prefix) {
        super();
        this.Hint = Hint;
        this.Prefix = Prefix;
    }
}

export function PathCompletion_$reflection() {
    return record_type("EasyBuild.Cli.PathCompletion", [], PathCompletion, () => [["Hint", ValueHint_$reflection()], ["Prefix", string_type]]);
}

/**
 * A text that completion offers.
 */
export class CompletionCandidate extends Record {
    constructor(Label, Description) {
        super();
        this.Label = Label;
        this.Description = Description;
    }
}

export function CompletionCandidate_$reflection() {
    return record_type("EasyBuild.Cli.CompletionCandidate", [], CompletionCandidate, () => [["Label", string_type], ["Description", string_type]]);
}

/**
 * Converts one raw token from the command line to a value of type <c>'T</c>.
 * 
 * Help, completion and error messages read the other fields.
 */
export class Value$1 extends Record {
    constructor(Placeholder, Parse, Format, Choices, Hint, PathCompletion, Complete, Note, Mistakes) {
        super();
        this.Placeholder = Placeholder;
        this.Parse = Parse;
        this.Format = Format;
        this.Choices = Choices;
        this.Hint = Hint;
        this.PathCompletion = PathCompletion;
        this.Complete = Complete;
        this.Note = Note;
        this.Mistakes = Mistakes;
    }
    Equals(other) {
        return this === other;
    }
    GetHashCode() {
        return physicalHash(this);
    }
}

export function Value$1_$reflection(gen0) {
    return record_type("EasyBuild.Cli.Value`1", [gen0], Value$1, () => [["Placeholder", string_type], ["Parse", lambda_type(string_type, union_type("Microsoft.FSharp.Core.FSharpResult`2", [gen0, string_type], FSharpResult$2, () => [[["ResultValue", gen0]], [["ErrorValue", string_type]]]))], ["Format", option_type(lambda_type(gen0, string_type))], ["Choices", list_type(string_type)], ["Hint", ValueHint_$reflection()], ["PathCompletion", option_type(lambda_type(string_type, PathCompletion_$reflection()))], ["Complete", option_type(lambda_type(string_type, list_type(CompletionCandidate_$reflection())))], ["Note", option_type(string_type)], ["Mistakes", list_type(string_type)]]);
}

export class ValueCompletion extends Union {
    constructor(tag, fields) {
        super();
        this.tag = tag;
        this.fields = fields;
    }
    cases() {
        return ["Candidates", "Path"];
    }
}

export function ValueCompletion_$reflection() {
    return union_type("EasyBuild.Cli.ValueCompletion", [], ValueCompletion, () => [[["Item", list_type(CompletionCandidate_$reflection())]], [["Item", PathCompletion_$reflection()]]]);
}

function ValueCompletionModule_suggestions(complete, typed) {
    try {
        return filter((suggestion) => !exists(isControl, suggestion.Label.split("")), complete(typed));
    }
    catch (matchValue) {
        return empty();
    }
}

function ValueCompletionModule_startingWith(typed, candidates) {
    return filter((candidate) => startsWith(candidate.Label, typed, 4), candidates);
}

export function ValueCompletionModule_path(hint, pathCompletion, typed) {
    if (pathCompletion == null) {
        return new PathCompletion(hint, "");
    }
    else {
        return pathCompletion(typed);
    }
}

export function ValueCompletionModule_complete(choices, complete, hint, pathCompletion, typed) {
    if (isEmpty(choices)) {
        if (complete == null) {
            return new ValueCompletion(/* Path */ 1, [ValueCompletionModule_path(hint, pathCompletion, typed)]);
        }
        else {
            const matchValue_1 = ValueCompletionModule_startingWith(typed, ValueCompletionModule_suggestions(complete, typed));
            if (isEmpty(matchValue_1)) {
                return new ValueCompletion(/* Path */ 1, [ValueCompletionModule_path(hint, pathCompletion, typed)]);
            }
            else {
                return new ValueCompletion(/* Candidates */ 0, [matchValue_1]);
            }
        }
    }
    else {
        return new ValueCompletion(/* Candidates */ 0, [ValueCompletionModule_startingWith(typed, map((choice) => (new CompletionCandidate(choice, "")), choices))]);
    }
}

export function ValueCompletionModule_withPathPrefix(head, path) {
    return new PathCompletion(path.Hint, head + path.Prefix);
}

export function ValueCompletionModule_prefixed(head, completion) {
    if (completion.tag === 1) {
        return new ValueCompletion(/* Path */ 1, [ValueCompletionModule_withPathPrefix(head, completion.fields[0])]);
    }
    else {
        return new ValueCompletion(/* Candidates */ 0, [map((candidate) => (new CompletionCandidate(head + candidate.Label, candidate.Description)), completion.fields[0])]);
    }
}

export function ValueCompletionModule_candidates(completion) {
    if (completion.tag === 1) {
        return empty();
    }
    else {
        return completion.fields[0];
    }
}

/**
 * Creates a value from a placeholder and a parse function.
 * 
 * The parse function returns <c>Error message</c> for text that it does not accept.
 * Start the message with the raw text in quotes, for example <c>'abc' is not a port</c>.
 */
export function Value_create(placeholder, parse) {
    return new Value$1(placeholder, parse, undefined, empty(), ValueHint.Any, undefined, undefined, undefined, empty());
}

/**
 * Sets the function that writes a value as text. Help uses it to show a default value.
 */
export function Value_withFormat(format, value) {
    return new Value$1(value.Placeholder, value.Parse, format, value.Choices, value.Hint, value.PathCompletion, value.Complete, value.Note, value.Mistakes);
}

/**
 * Sets the name of the value in help.
 */
export function Value_withPlaceholder(placeholder, value) {
    return new Value$1(placeholder, value.Parse, value.Format, value.Choices, value.Hint, value.PathCompletion, value.Complete, value.Note, value.Mistakes);
}

/**
 * Sets the kind of path that completion offers.
 */
export function Value_withHint(hint, value) {
    let option_1, pathCompletion;
    return new Value$1(value.Placeholder, value.Parse, value.Format, value.Choices, hint, (option_1 = value.PathCompletion, (option_1 != null) ? ((pathCompletion = option_1, (typed) => (new PathCompletion(hint, pathCompletion(typed).Prefix)))) : undefined), value.Complete, value.Note, value.Mistakes);
}

/**
 * Sets a text that help shows in brackets after the description of the option or argument.
 */
export function Value_withNote(note, value) {
    return new Value$1(value.Placeholder, value.Parse, value.Format, value.Choices, value.Hint, value.PathCompletion, value.Complete, note, value.Mistakes);
}

/**
 * Sets a function that gives completion candidates, with their descriptions, for the text that the user typed.
 * 
 * Completion does not use the function when the value has choices. bash shows no descriptions.
 */
export function Value_withCompletionCandidates(complete, value) {
    return new Value$1(value.Placeholder, value.Parse, value.Format, value.Choices, value.Hint, value.PathCompletion, complete, value.Note, value.Mistakes);
}

/**
 * Sets a function that gives completion candidates for the text that the user typed.
 * 
 * Completion does not use the function when the value has choices. To show a description next to each candidate, use <c>Value.withCompletionCandidates</c>.
 */
export function Value_withCompletion(complete, value) {
    return Value_withCompletionCandidates((arg) => map((label) => (new CompletionCandidate(label, "")), complete(arg)), value);
}

/**
 * Transforms the parsed value with a function that can fail. An <c>Error</c> contains the message that the user sees.
 * 
 * The result has no format function. Use <c>Value.withFormat</c> to set it again.
 */
export function Value_tryMap(mapping, value) {
    return new Value$1(value.Placeholder, (arg) => Result_Bind(mapping, value.Parse(arg)), undefined, value.Choices, value.Hint, value.PathCompletion, value.Complete, value.Note, value.Mistakes);
}

/**
 * Transforms the parsed value.
 * 
 * The result has no format function. Use <c>Value.withFormat</c> to set it again.
 */
export function Value_map(mapping, value) {
    return Value_tryMap((arg) => (new FSharpResult$2(/* Ok */ 0, [mapping(arg)])), value);
}

/**
 * Adds a check after the parse function. An <c>Error</c> contains the message that the user sees.
 */
export function Value_validate(check, value) {
    return new Value$1(value.Placeholder, (arg) => Result_Bind(check, value.Parse(arg)), value.Format, value.Choices, value.Hint, value.PathCompletion, value.Complete, value.Note, value.Mistakes);
}

/**
 * Writes a value as text with the format function of <c>value</c>. Without one, it uses <c>string</c>.
 */
export function Value_format(value, item) {
    const matchValue = value.Format;
    if (matchValue == null) {
        return toStringOrEmpty(item);
    }
    else {
        return matchValue(item);
    }
}

/**
 * Accepts one key of a list and gives the value of that key.
 * 
 * Option help shows up to four keys in the placeholder, and shows more keys as possible values. Argument help shows them as possible values. Completion offers them.
 * 
 * <c>Cli.verify</c> reports an empty list or duplicate keys.
 */
export function Value_choice(items) {
    const keys = map((tuple) => tuple[0], items);
    const keyList = join(", ", keys);
    const closestUnique = (pairs, input) => {
        let best = undefined;
        let bestDistance = (min(2, max(1, ~~(input.length / 2))) + 1) | 0;
        let ambiguous = false;
        const enumerator = getEnumerator(pairs);
        try {
            while (enumerator["System.Collections.IEnumerator.MoveNext"]()) {
                const forLoopVar = enumerator["System.Collections.Generic.IEnumerator`1.get_Current"]();
                const original = forLoopVar[1];
                const comparable = forLoopVar[0];
                if (abs((comparable.length - input.length) | 0, 32) <= bestDistance) {
                    const candidateDistance = distance(input, comparable) | 0;
                    if (candidateDistance < bestDistance) {
                        best = original;
                        bestDistance = (candidateDistance | 0);
                        ambiguous = false;
                    }
                    else if (((candidateDistance === bestDistance) && (best != null)) && !equals(best, original)) {
                        ambiguous = true;
                    }
                }
            }
        }
        finally {
            disposeSafe(enumerator);
        }
        if (ambiguous) {
            return undefined;
        }
        else {
            return best;
        }
    };
    const comparer = EqualityComparer$1_get_Default();
    const mistakes = isEmpty(items) ? singleton("the choice list is empty") : choose((tupledArg_2) => {
        if (tupledArg_2[1] > 1) {
            return `choice '${tupledArg_2[0] || ""}' is defined more than once`;
        }
        else {
            return undefined;
        }
    }, List_countBy((x) => x, keys, {
        Equals: (x_1, y) => (x_1 === y),
        GetHashCode: (x_1) => (stringHash(x_1) | 0),
    }));
    const bind$0040 = Value_create((isEmpty(keys) ? true : (length_2(keys) > 4)) ? "<VALUE>" : (("<" + join("|", keys)) + ">"), (raw_1) => {
        const matchValue_1 = tryFind((tupledArg) => (tupledArg[0] === raw_1), items);
        if (matchValue_1 == null) {
            let matchValue_2;
            const raw = raw_1;
            if (raw === "") {
                matchValue_2 = undefined;
            }
            else {
                const lower = raw.toLowerCase();
                const matchValue = filter((key) => (key.toLowerCase() === lower), keys);
                if (isEmpty(matchValue)) {
                    const option_1 = closestUnique(map((key_2) => [key_2, key_2], keys), raw);
                    matchValue_2 = ((option_1 != null) ? option_1 : closestUnique(map((key_3) => [key_3.toLowerCase(), key_3], keys), lower));
                }
                else {
                    matchValue_2 = (isEmpty(tail(matchValue)) ? head_2(matchValue) : undefined);
                }
            }
            if (matchValue_2 == null) {
                return new FSharpResult$2(/* Error */ 1, [`'${raw_1 || ""}' is not one of: ${keyList || ""}`]);
            }
            else {
                return new FSharpResult$2(/* Error */ 1, [`'${raw_1 || ""}' is not one of: ${keyList || ""}; did you mean '${((typeof matchValue_2 === "string") ? matchValue_2 : value_2(matchValue_2)) || ""}'?`]);
            }
        }
        else {
            return new FSharpResult$2(/* Ok */ 0, [matchValue_1[1]]);
        }
    });
    return new Value$1(bind$0040.Placeholder, bind$0040.Parse, (item_1) => {
        const matchValue_3 = tryFind((tupledArg_1) => EqualityComparer$1__Equals_5BDDA0(comparer, tupledArg_1[1], item_1), items);
        if (matchValue_3 == null) {
            return toStringOrEmpty(item_1);
        }
        else {
            return matchValue_3[0];
        }
    }, keys, bind$0040.Hint, bind$0040.PathCompletion, bind$0040.Complete, bind$0040.Note, mistakes);
}

function Value_completionOf(value, typed) {
    return ValueCompletionModule_complete(value.Choices, value.Complete, value.Hint, value.PathCompletion, typed);
}

function Value_pathOf(value, typed) {
    return ValueCompletionModule_path(value.Hint, value.PathCompletion, typed);
}

function Value_hasCandidates(value) {
    if (!isEmpty(value.Choices)) {
        return true;
    }
    else {
        return value.Complete != null;
    }
}

function Value_noteWithChoices(value) {
    const hiddenChoices = (isEmpty(value.Choices) ? true : (value.Placeholder === (("<" + join("|", value.Choices)) + ">"))) ? undefined : ("possible values: " + join(", ", value.Choices));
    const matchValue = value.Note;
    if (matchValue == null) {
        return hiddenChoices;
    }
    else if (hiddenChoices == null) {
        const note_1 = (typeof matchValue === "string") ? matchValue : value_2(matchValue);
        return note_1;
    }
    else {
        const choices = (typeof hiddenChoices === "string") ? hiddenChoices : value_2(hiddenChoices);
        const note = (typeof matchValue === "string") ? matchValue : value_2(matchValue);
        return (note + ", ") + choices;
    }
}

/**
 * Splits one token at <c>separator</c> and parses each part with <c>item</c>.
 * 
 * An empty token gives an empty list. Completion completes the part after the last separator.
 * Help shows the note of <c>item</c> as <c>each: note</c>, with the possible values that its placeholder leaves out.
 */
export function Value_list(separator, item) {
    let option_1;
    const separatorText = Array(1 + 1).join(separator);
    const split = (typed) => {
        const matchValue = typed.lastIndexOf(separator) | 0;
        if (matchValue === -1) {
            return ["", typed];
        }
        else {
            const index = matchValue | 0;
            return [substring(typed, 0, (index + 1) | 0), substring(typed, (index + 1) | 0)];
        }
    };
    return new Value$1((item.Placeholder + separatorText) + "...", (raw) => {
        if (raw === "") {
            return new FSharpResult$2(/* Ok */ 0, [empty()]);
        }
        else {
            return Result_Map(reverse, fold((state, part) => {
                if (state.tag === 0) {
                    return Result_Map((parsed) => cons(parsed, state.fields[0]), item.Parse(part));
                }
                else {
                    return state;
                }
            }, new FSharpResult$2(/* Ok */ 0, [empty()]), ofArray(split_1(raw, [separator], undefined, 0))));
        }
    }, (items_1) => join(separatorText, map((item_1) => Value_format(item, item_1), items_1)), empty(), item.Hint, (typed_2) => {
        const patternInput_1 = split(typed_2);
        return ValueCompletionModule_withPathPrefix(patternInput_1[0], Value_pathOf(item, patternInput_1[1]));
    }, Value_hasCandidates(item) ? ((typed_1) => {
        const patternInput = split(typed_1);
        return ValueCompletionModule_candidates(ValueCompletionModule_prefixed(patternInput[0], Value_completionOf(item, patternInput[1])));
    }) : undefined, (option_1 = Value_noteWithChoices(item), (option_1 != null) ? ("each: " + ((typeof option_1 === "string") ? option_1 : value_2(option_1))) : undefined), item.Mistakes);
}

/**
 * Splits one token at the first <c>separator</c> and parses the two parts.
 * 
 * The placeholder joins the placeholders of the two parts, for example <c><KEY>=<INTEGER></c>.
 * A key of <c>Value.string</c> shows <c><KEY></c>.
 * Completion completes the key, then the value after the separator. Help shows the notes of the two parts, with the possible values that their placeholders leave out.
 */
export function Value_keyValue(separator, key, value) {
    let option_1, option_3;
    const separatorText = Array(1 + 1).join(separator);
    const keyPlaceholder = (key.Placeholder === "<VALUE>") ? "<KEY>" : key.Placeholder;
    const split = (typed) => {
        const matchValue_4 = typed.indexOf(separator) | 0;
        if (matchValue_4 === -1) {
            return undefined;
        }
        else {
            const index_2 = matchValue_4 | 0;
            return [substring(typed, 0, (index_2 + 1) | 0), substring(typed, (index_2 + 1) | 0)];
        }
    };
    const note_2 = choose((x) => x, ofArray([(option_1 = Value_noteWithChoices(key), (option_1 != null) ? (`${keyPlaceholder || ""}: ${((typeof option_1 === "string") ? option_1 : value_2(option_1)) || ""}`) : undefined), (option_3 = Value_noteWithChoices(value), (option_3 != null) ? (`${value.Placeholder || ""}: ${((typeof option_3 === "string") ? option_3 : value_2(option_3)) || ""}`) : undefined)]));
    const bind$0040 = Value_create((keyPlaceholder + separatorText) + value.Placeholder, (raw) => {
        const matchValue = raw.indexOf(separator) | 0;
        if (matchValue > 0) {
            const index_1 = matchValue | 0;
            const matchValue_1 = key.Parse(substring(raw, 0, index_1));
            const matchValue_2 = value.Parse(substring(raw, (index_1 + 1) | 0));
            let matchResult, parsedKey, parsedValue, reason;
            const copyOfStruct = matchValue_1;
            if (copyOfStruct.tag === 1) {
                matchResult = 1;
                reason = copyOfStruct.fields[0];
            }
            else {
                const copyOfStruct_1 = matchValue_2;
                if (copyOfStruct_1.tag === 1) {
                    matchResult = 1;
                    reason = copyOfStruct_1.fields[0];
                }
                else {
                    matchResult = 0;
                    parsedKey = copyOfStruct.fields[0];
                    parsedValue = copyOfStruct_1.fields[0];
                }
            }
            switch (matchResult) {
                case 0:
                    return new FSharpResult$2(/* Ok */ 0, [[parsedKey, parsedValue]]);
                default:
                    return new FSharpResult$2(/* Error */ 1, [reason]);
            }
        }
        else {
            return new FSharpResult$2(/* Error */ 1, [`'${raw || ""}' is not in the form KEY${separatorText || ""}VALUE`]);
        }
    });
    return new Value$1(bind$0040.Placeholder, bind$0040.Parse, (tupledArg) => ((Value_format(key, tupledArg[0]) + separatorText) + Value_format(value, tupledArg[1])), bind$0040.Choices, value.Hint, (typed_1) => {
        const matchValue_5 = split(typed_1);
        return (matchValue_5 != null) ? ValueCompletionModule_withPathPrefix(matchValue_5[0], Value_pathOf(value, matchValue_5[1])) : Value_pathOf(key, typed_1);
    }, (Value_hasCandidates(key) ? true : Value_hasCandidates(value)) ? ((typed_2) => {
        const matchValue_6 = split(typed_2);
        return (matchValue_6 != null) ? ValueCompletionModule_candidates(ValueCompletionModule_prefixed(matchValue_6[0], Value_completionOf(value, matchValue_6[1]))) : map((candidate) => (new CompletionCandidate(candidate.Label + separatorText, candidate.Description)), ValueCompletionModule_candidates(Value_completionOf(key, typed_2)));
    }) : undefined, isEmpty(note_2) ? undefined : join(", ", note_2), append(key.Mistakes, value.Mistakes));
}

/**
 * Rejects values that are smaller than <c>minimum</c> or larger than <c>maximum</c>. Help shows the range after the note of <c>value</c>.
 * 
 * <c>Cli.verify</c> reports a <c>minimum</c> that is larger than <c>maximum</c>.
 */
export function Value_between(minimum, maximum, value) {
    let matchValue;
    const range = `between ${Value_format(value, minimum) || ""} and ${Value_format(value, maximum) || ""}`;
    return new Value$1(value.Placeholder, (raw) => Result_Bind((parsed) => {
        if ((compare(parsed, minimum) < 0) ? true : (compare(parsed, maximum) > 0)) {
            return new FSharpResult$2(/* Error */ 1, [`'${raw || ""}' is not ${range || ""}`]);
        }
        else {
            return new FSharpResult$2(/* Ok */ 0, [parsed]);
        }
    }, value.Parse(raw)), value.Format, value.Choices, value.Hint, value.PathCompletion, value.Complete, (matchValue = value.Note, (matchValue == null) ? range : (`${((typeof matchValue === "string") ? matchValue : value_2(matchValue)) || ""}, ${range || ""}`)), (compare(minimum, maximum) > 0) ? append(value.Mistakes, singleton(`the minimum ${Value_format(value, minimum) || ""} is larger than the maximum ${Value_format(value, maximum) || ""}`)) : value.Mistakes);
}

export const Value_duration = (() => {
    const maximum = toInt64_unchecked(op_Division(9223372036854775807n, 10000n));
    return Value_withFormat((span) => {
        const parts = map((tupledArg_1) => (int32ToString(tupledArg_1[0]) + tupledArg_1[1]), filter((tupledArg) => (tupledArg[0] > 0), ofArray([[days(span), "d"], [hours(span), "h"], [minutes(span), "m"], [seconds(span), "s"], [milliseconds(span), "ms"]])));
        if (isEmpty(parts)) {
            return "0s";
        }
        else {
            return join("", parts);
        }
    }, Value_create("<DURATION>", (raw) => {
        const invalid = new FSharpResult$2(/* Error */ 1, [`'${raw || ""}' is not a duration, such as 30s, 5m or 1h30m`]);
        const loop = (index_mut, total_mut) => {
            loop:
            while (true) {
                const index = index_mut, total = total_mut;
                let length;
                if (index === raw.length) {
                    return new FSharpResult$2(/* Ok */ 0, [fromMilliseconds(toFloat64(total))]);
                }
                else {
                    let numberEnd = index;
                    while ((numberEnd < raw.length) && isDigit(raw[numberEnd] ?? getCharAtIndex(raw, numberEnd))) {
                        numberEnd = ((numberEnd + 1) | 0);
                    }
                    let unitEnd = numberEnd;
                    while ((unitEnd < raw.length) && isLetter(raw[unitEnd] ?? getCharAtIndex(raw, unitEnd))) {
                        unitEnd = ((unitEnd + 1) | 0);
                    }
                    let matchValue;
                    const cell = new FSharpRef(0n);
                    matchValue = [tryParse_1(substring(raw, index, (numberEnd - index) | 0), 7, false, 64, cell), cell.contents];
                    let matchValue_1;
                    const unit = substring(raw, numberEnd, (unitEnd - numberEnd) | 0);
                    matchValue_1 = ((unit === "ms") ? (1n) : ((unit === "s") ? (1000n) : ((unit === "m") ? (60000n) : ((unit === "h") ? (3600000n) : ((unit === "d") ? (86400000n) : undefined)))));
                    let matchResult, amount_1, length_1;
                    if (matchValue[0]) {
                        if (matchValue_1 != null) {
                            if ((length = matchValue_1, (numberEnd > index) && (compare_1(matchValue[1], toInt64_unchecked(op_Division(toInt64_unchecked(op_Subtraction(maximum, total)), length))) <= 0))) {
                                matchResult = 0;
                                amount_1 = matchValue[1];
                                length_1 = matchValue_1;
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
                        case 0: {
                            index_mut = unitEnd;
                            total_mut = toInt64_unchecked(op_Addition(total, toInt64_unchecked(op_Multiply(amount_1, length_1))));
                            continue loop;
                        }
                        default:
                            return invalid;
                    }
                }
                break;
            }
        };
        if (raw === "") {
            return invalid;
        }
        else {
            return loop(0, 0n);
        }
    }));
})();

export const Value_uri = Value_withFormat((uri_2) => uri_2.originalString, Value_create("<URI>", (raw) => {
    const isRootedPath = raw.startsWith("/") ? true : raw.startsWith("\\");
    let matchValue;
    const cell = new FSharpRef(defaultOf());
    matchValue = [Uri.tryCreate(raw, 1, cell), cell.contents];
    let matchResult;
    if (matchValue[0]) {
        if (!isRootedPath) {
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
            return new FSharpResult$2(/* Ok */ 0, [matchValue[1]]);
        default:
            return new FSharpResult$2(/* Error */ 1, [`'${raw || ""}' is not an absolute URI`]);
    }
}));

export const Value_guid = Value_withFormat((guid_1) => guid_1, Value_create("<GUID>", (raw) => {
    let matchValue;
    const cell = new FSharpRef("00000000-0000-0000-0000-000000000000");
    matchValue = [tryParse_2(raw, cell), cell.contents];
    if (matchValue[0]) {
        return new FSharpResult$2(/* Ok */ 0, [matchValue[1]]);
    }
    else {
        return new FSharpResult$2(/* Error */ 1, [`'${raw || ""}' is not a GUID`]);
    }
}));

export const Value_string = Value_withFormat((x) => x, Value_create("<VALUE>", (ResultValue) => (new FSharpResult$2(/* Ok */ 0, [ResultValue]))));

export const Value_file = Value_withHint(ValueHint.File, Value_withFormat((x) => x, Value_create("<FILE>", (ResultValue) => (new FSharpResult$2(/* Ok */ 0, [ResultValue])))));

export const Value_directory = Value_withHint(ValueHint.Directory, Value_withFormat((x) => x, Value_create("<DIRECTORY>", (ResultValue) => (new FSharpResult$2(/* Ok */ 0, [ResultValue])))));

export const Value_int = Value_withFormat(String, Value_create("<INTEGER>", (raw) => {
    let matchValue;
    const cell = new FSharpRef(0);
    matchValue = [tryParse_3(raw, 7, false, 32, cell), cell.contents];
    if (matchValue[0]) {
        return new FSharpResult$2(/* Ok */ 0, [matchValue[1]]);
    }
    else {
        return new FSharpResult$2(/* Error */ 1, [`'${raw || ""}' is not an integer`]);
    }
}));

export const Value_int64 = Value_withFormat(String, Value_create("<INTEGER>", (raw) => {
    let matchValue;
    const cell = new FSharpRef(0n);
    matchValue = [tryParse_1(raw, 7, false, 64, cell), cell.contents];
    if (matchValue[0]) {
        return new FSharpResult$2(/* Ok */ 0, [matchValue[1]]);
    }
    else {
        return new FSharpResult$2(/* Error */ 1, [`'${raw || ""}' is not an integer`]);
    }
}));

export const Value_float = Value_withFormat(float64ToString, Value_create("<NUMBER>", (raw_2) => {
    let matchValue;
    const raw = raw_2;
    const digits = (index) => {
        let last = index;
        while ((last < raw.length) && isDigit(raw[last] ?? getCharAtIndex(raw, last))) {
            last = ((last + 1) | 0);
        }
        return last | 0;
    };
    const sign = (index_1) => {
        if ((index_1 < raw.length) && (((raw[index_1] ?? getCharAtIndex(raw, index_1)) === "-") ? true : ((raw[index_1] ?? getCharAtIndex(raw, index_1)) === "+"))) {
            return (index_1 + 1) | 0;
        }
        else {
            return index_1 | 0;
        }
    };
    const integerStart = sign(0) | 0;
    const integerEnd = digits(integerStart) | 0;
    const fractionEnd = (((integerEnd < raw.length) && ((raw[integerEnd] ?? getCharAtIndex(raw, integerEnd)) === ".")) ? digits((integerEnd + 1) | 0) : integerEnd) | 0;
    const hasDigits = (integerEnd > integerStart) ? true : (fractionEnd > ((integerEnd + 1) | 0));
    let exponentEnd_1;
    if ((fractionEnd < raw.length) && (((raw[fractionEnd] ?? getCharAtIndex(raw, fractionEnd)) === "e") ? true : ((raw[fractionEnd] ?? getCharAtIndex(raw, fractionEnd)) === "E"))) {
        const exponentStart = sign((fractionEnd + 1) | 0) | 0;
        const exponentEnd = digits(exponentStart) | 0;
        exponentEnd_1 = ((exponentEnd > exponentStart) ? exponentEnd : -1);
    }
    else {
        exponentEnd_1 = fractionEnd;
    }
    matchValue = (hasDigits && (exponentEnd_1 === raw.length));
    let matchValue_1;
    const cell = new FSharpRef(0);
    matchValue_1 = [tryParse_4(raw_2, 231, cell), cell.contents];
    let matchResult;
    if (matchValue) {
        if (matchValue_1[0]) {
            if (!isInfinity(matchValue_1[1])) {
                matchResult = 0;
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
            return new FSharpResult$2(/* Ok */ 0, [matchValue_1[1]]);
        default:
            return new FSharpResult$2(/* Error */ 1, [`'${raw_2 || ""}' is not a number`]);
    }
}));

