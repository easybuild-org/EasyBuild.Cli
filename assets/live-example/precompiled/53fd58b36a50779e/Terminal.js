
import { comparePrimitives, stringHash, defaultOf, equals as equals_1, disposeSafe, getEnumerator } from "fable-library-js/Util.js";
import { tryHead, item, length as length_2, cons, head, tail, singleton, collect, append, empty, last as last_1, ofArray, isEmpty, ofSeq, indexed, filter, map } from "fable-library-js/List.js";
import { Help_page, Help_renderWith, TextStyle } from "./src/Help.js";
import { option_type, int32_type, list_type, record_type, class_type, getUnionCaseFields, getUnionFields, isUnion, getRecordElements, getRecordField, name as name_1, isRecord, getTupleElements, getTupleField, isTuple, bool_type, string_type, unit_type, equals, getGenerics, fullName, isGenericType } from "fable-library-js/Reflection.js";
import { split, substring, printf, toText, join, getCharAtIndex, startsWith } from "fable-library-js/String.js";
import { map2, equalsWith, map as map_1, mapIndexed, arrayItem } from "fable-library-js/Array.js";
import { FSharpRef, Record, toStringOrEmpty } from "fable-library-js/Types.js";
import { someNull, defaultArg, value as value_5 } from "fable-library-js/Option.js";
import { parse, verify } from "./src/Cli.js";
import { ofList, FSharpMap__TryFind } from "fable-library-js/Map.js";
import { Report_create, Report_renderWith } from "./src/Report.js";
import { Completion_complete, Completion_render, Completion_script } from "./src/Completion/Completion.js";
import { CliProblemModule_message } from "./src/Definition.js";
import { List_distinct } from "fable-library-js/Seq2.js";
import { Html_mount, Html_pre_Z714D7FBE, Html_elem, Html_input_Z714D7FBE, Html_label_Z714D7FBE, Html_button_Z714D7FBE, Html_get_none, Html_div_Z714D7FBE, Html_text_Z721C83C5, Html_span_Z714D7FBE } from "./fable_modules/Fable.Ripple.Dom.1.0.0-beta.12/Html.fs.js";
import { attr_onMount_7CBEC989, attr_ref_7CBEC989, attr_spellcheck_Z1FBCCD16, attr_custom_Z384F8060, attr_aria_Z384F8060, attr_id_Z721C83C5, attr_className_Z721C83C5 } from "./fable_modules/Fable.Ripple.Dom.1.0.0-beta.12/Attributes.fs.js";
import { max } from "fable-library-js/Double.js";
import { map as map_2, empty as empty_1, append as append_1, singleton as singleton_1, collect as collect_1, delay, toList, zip, takeWhile, length as length_1 } from "fable-library-js/Seq.js";
import { Signal_map2, Var_create } from "./fable_modules/Fable.Ripple.1.0.0-beta.9/Api.fs.js";
import { Var$1__get_Value, Var$1__set_Value_2B595 } from "./fable_modules/Fable.Ripple.1.0.0-beta.9/Types.fs.js";
import { on_keyDown_Z3CE1335, on_input_41EFD311, on_click_2527B487 } from "./fable_modules/Fable.Ripple.Dom.1.0.0-beta.12/Events.fs.js";
import { Base_bindProperty } from "./fable_modules/Fable.Ripple.Dom.1.0.0-beta.12/Base.fs.js";
import { Html_switchWith_69E4E667 } from "./fable_modules/Fable.Ripple.Dom.1.0.0-beta.12/Html.fs.js";

function splitWords(line) {
    const words = [];
    let current = "";
    let quote = undefined;
    const enumerator = getEnumerator(line.split(""));
    try {
        while (enumerator["System.Collections.IEnumerator.MoveNext"]()) {
            const character = enumerator["System.Collections.Generic.IEnumerator`1.get_Current"]();
            if (quote == null) {
                if ((character === "\"") ? true : (character === "\'")) {
                    quote = character;
                }
                else if (character === " ") {
                    void (words.push(current));
                    current = "";
                }
                else {
                    current = (current + character);
                }
            }
            else if (quote === character) {
                const opening_1 = quote;
                quote = undefined;
            }
            else {
                current = (current + character);
            }
        }
    }
    finally {
        disposeSafe(enumerator);
    }
    void (words.push(current));
    const last = (words.length - 1) | 0;
    return map((tuple) => tuple[1], filter((tupledArg) => {
        if (tupledArg[1] !== "") {
            return true;
        }
        else {
            return tupledArg[0] === last;
        }
    }, indexed(ofSeq(words))));
}

const classStart = "\u0001";

const textStart = "\u0002";

const textEnd = "\u0003";

function mark(cssClass, text) {
    return `${classStart}${cssClass || ""}${textStart}${text || ""}${textEnd}`;
}

const style = new TextStyle((text) => mark("heading", text), (text_1) => mark("label", text_1), (text_2) => mark("error", text_2), (text_3) => mark("warning", text_3), (text_4) => mark("pointer", text_4), (text_5) => mark("hint", text_5));

function format(valueType, value) {
    let valueType_2;
    const generic = (name) => {
        if (isGenericType(valueType)) {
            return startsWith(fullName(valueType), `Microsoft.FSharp.${name || ""}\`1`, 4);
        }
        else {
            return false;
        }
    };
    const argument = () => arrayItem(0, getGenerics(valueType));
    const nested = (valueType_1, value_1) => {
        const text = format(valueType_1, value_1);
        if ((text.indexOf(" ") >= 0) && !("([{\"".indexOf(text[0] ?? getCharAtIndex(text, 0)) >= 0)) {
            return ("(" + text) + ")";
        }
        else {
            return text;
        }
    };
    if (equals(valueType, unit_type)) {
        return "()";
    }
    else if (equals(valueType, string_type)) {
        return ("\"" + toStringOrEmpty(value)) + "\"";
    }
    else if (equals(valueType, bool_type)) {
        if (value) {
            return "true";
        }
        else {
            return "false";
        }
    }
    else if (generic("Core.FSharpOption")) {
        const matchValue = value;
        if (matchValue == null) {
            return "None";
        }
        else {
            const value_2 = value_5(matchValue);
            return "Some " + nested(argument(), value_2);
        }
    }
    else if (generic("Collections.FSharpList")) {
        const items = map((valueType_2 = argument(), (value_3) => format(valueType_2, value_3)), value);
        if (isEmpty(items)) {
            return "[]";
        }
        else {
            return ("[ " + join("; ", items)) + " ]";
        }
    }
    else if (isTuple(valueType)) {
        const arg = join(", ", mapIndexed((index, itemType) => format(itemType, getTupleField(value, index)), getTupleElements(valueType)));
        return toText(printf("(%s)"))(arg);
    }
    else if (isRecord(valueType)) {
        const arg_1 = join("\n", map_1((field) => (`  ${name_1(field) || ""} = ${format(field[1], getRecordField(value, field)) || ""}`), getRecordElements(valueType)));
        return toText(printf("{\n%s\n}"))(arg_1);
    }
    else if (isUnion(valueType)) {
        const patternInput = getUnionFields(value, valueType);
        const fields = patternInput[1];
        const case$ = patternInput[0];
        const types = map_1((_arg) => _arg[1], getUnionCaseFields(case$));
        if (!equalsWith(equals_1, fields, defaultOf()) && (fields.length === 0)) {
            return name_1(case$);
        }
        else if (!equalsWith(equals_1, fields, defaultOf()) && (fields.length === 1)) {
            const field_1 = fields[0] ?? arrayItem(0, fields);
            return (name_1(case$) + " ") + nested(types[0] ?? arrayItem(0, types), field_1);
        }
        else {
            return ((name_1(case$) + "(") + join(", ", map2(format, types, fields))) + ")";
        }
    }
    else {
        return toStringOrEmpty(value);
    }
}

/**
 * The types that the CLI gives.
 */
export class ResultTypes extends Record {
    constructor(Globals, Command) {
        super();
        this.Globals = Globals;
        this.Command = Command;
    }
}

export function ResultTypes_$reflection() {
    return record_type("Terminal.ResultTypes", [], ResultTypes, () => [["Globals", class_type("System.Type")], ["Command", class_type("System.Type")]]);
}

function evaluate(types, environment, cli, line, width) {
    const arguments$ = filter((word) => (word !== ""), splitWords(line));
    const matchValue = verify(cli);
    if (isEmpty(matchValue)) {
        const matchValue_1 = parse((key) => FSharpMap__TryFind(environment, key), arguments$, cli);
        if (matchValue_1.tag === 1) {
            return Report_renderWith(style, Report_create(cli, arguments$, matchValue_1.fields[0]));
        }
        else {
            switch (matchValue_1.fields[0].tag) {
                case 1:
                    return Help_renderWith(style, width, Help_page(cli, matchValue_1.fields[0].fields[1], matchValue_1.fields[0].fields[0]));
                case 2:
                    return matchValue_1.fields[0].fields[0];
                case 3:
                    return Completion_script(matchValue_1.fields[0].fields[0], matchValue_1.fields[0].fields[1]);
                case 4:
                    return Completion_render(Completion_complete(cli, matchValue_1.fields[0].fields[0]));
                default: {
                    const parsed = style.Hint("Parsed ") + format(types.Command, matchValue_1.fields[0].fields[1]);
                    if (equals(types.Globals, unit_type)) {
                        return parsed;
                    }
                    else {
                        return ((parsed + "\n") + style.Hint("Global options ")) + format(types.Globals, matchValue_1.fields[0].fields[0]);
                    }
                }
            }
        }
    }
    else {
        return join("\n", map((problem) => ((style.Error("error:") + " ") + CliProblemModule_message(cli.Name, problem)), matchValue));
    }
}

const files = ofArray(["App.fsproj", "README.md", "docs/index.md", "docs/guide/install.md", "src/Main.fs", "src/Server.fs", "tests/Tests.fs", "tests/Tests.fsproj"]);

function completePath(onlyDirectories, typed) {
    const parent = substring(typed, 0, (typed.lastIndexOf("/") + 1) | 0);
    return filter((path) => {
        if (startsWith(path, typed, 4)) {
            if (!onlyDirectories) {
                return true;
            }
            else {
                return path.endsWith("/");
            }
        }
        else {
            return false;
        }
    }, List_distinct(map((file_1) => {
        const matchValue = file_1.indexOf("/", parent.length) | 0;
        if (matchValue === -1) {
            return file_1;
        }
        else {
            return substring(file_1, 0, (matchValue + 1) | 0);
        }
    }, filter((file) => startsWith(file, parent, 4), files)), {
        Equals: (x, y) => (x === y),
        GetHashCode: (x) => (stringHash(x) | 0),
    }));
}

function complete(cli, line) {
    const words = splitWords(line);
    const result = Completion_complete(cli, words);
    const paths = (onlyDirectories) => {
        const word = last_1(words);
        if (startsWith(word, result.PathPrefix, 4)) {
            return map((path) => (result.PathPrefix + path), completePath(onlyDirectories, substring(word, result.PathPrefix.length)));
        }
        else {
            return empty();
        }
    };
    const labels = map((_arg) => _arg.Label, result.Candidates);
    const matchValue = result.Directive;
    switch (matchValue.tag) {
        case 3:
            return append(labels, paths(true));
        case 2:
        case 0:
            return append(labels, paths(false));
        default:
            return labels;
    }
}

function markedText(text) {
    return collect((part) => {
        const matchValue = split(part, [textStart, textEnd]);
        if (!equalsWith((x, y) => (x === y), matchValue, defaultOf()) && (matchValue.length === 3)) {
            const text_1 = matchValue[1] ?? arrayItem(1, matchValue);
            const cssClass = matchValue[0] ?? arrayItem(0, matchValue);
            const after = matchValue[2] ?? arrayItem(2, matchValue);
            return ofArray([Html_span_Z714D7FBE(ofArray([attr_className_Z721C83C5(cssClass), Html_text_Z721C83C5(text_1)])), Html_text_Z721C83C5(after)]);
        }
        else {
            return singleton(Html_text_Z721C83C5(part));
        }
    }, ofArray(split(text, [classStart], undefined, 0)));
}

function columns(element) {
    const probe = document.createElement("span");
    probe.textContent = (Array(100 + 1).join("0"));
    element.appendChild(probe);
    const characterWidth = probe.getBoundingClientRect().width / 100;
    element.removeChild(probe);
    return max(40, (~~(element.clientWidth / characterWidth) - 1) | 0) | 0;
}

function commonPrefix(words_mut) {
    commonPrefix:
    while (true) {
        const words = words_mut;
        if (!isEmpty(words)) {
            if (!isEmpty(tail(words))) {
                words_mut = cons(substring(head(words), 0, length_1(takeWhile((tupledArg) => (tupledArg[0] === tupledArg[1]), zip(head(words).split(""), head(tail(words)).split(""))))), tail(tail(words)));
                continue commonPrefix;
            }
            else {
                return head(words);
            }
        }
        else {
            return "";
        }
        break;
    }
}

function finishWord(line) {
    if (line.endsWith("/")) {
        return line;
    }
    else {
        return line + " ";
    }
}

function completeLine(line, candidates) {
    const start = (line.lastIndexOf(" ") + 1) | 0;
    const prefix = commonPrefix(candidates);
    if (prefix.length < ((line.length - start) | 0)) {
        return line;
    }
    else if (length_2(candidates) === 1) {
        return finishWord(substring(line, 0, start) + prefix);
    }
    else {
        return substring(line, 0, start) + prefix;
    }
}

class Suggestions extends Record {
    constructor(Line, Words, Selected) {
        super();
        this.Line = Line;
        this.Words = Words;
        this.Selected = Selected;
    }
}

function Suggestions_$reflection() {
    return record_type("Terminal.Suggestions", [], Suggestions, () => [["Line", string_type], ["Words", list_type(string_type)], ["Selected", option_type(int32_type)]]);
}

function select(step, suggestions) {
    let matchValue;
    const count = length_2(suggestions.Words) | 0;
    return new Suggestions(suggestions.Line, suggestions.Words, (matchValue = suggestions.Selected, (matchValue == null) ? ((step > 0) ? 0 : ((count - 1) | 0)) : ((((matchValue + step) + count) | 0) % count)));
}

function selectedLine(suggestions) {
    const matchValue = suggestions.Selected;
    if (matchValue == null) {
        return suggestions.Line;
    }
    else {
        const index = matchValue | 0;
        return substring(suggestions.Line, 0, (suggestions.Line.lastIndexOf(" ") + 1) | 0) + item(index, suggestions.Words);
    }
}

function suggestionList(suggestions) {
    if (suggestions != null) {
        const suggestions_1 = suggestions;
        return Html_div_Z714D7FBE(toList(delay(() => collect_1((matchValue) => singleton_1(Html_span_Z714D7FBE(toList(delay(() => append_1(equals_1(suggestions_1.Selected, matchValue[0]) ? singleton_1(attr_className_Z721C83C5("selected")) : empty_1(), delay(() => singleton_1(Html_text_Z721C83C5(matchValue[1])))))))), indexed(suggestions_1.Words)))));
    }
    else {
        return Html_get_none();
    }
}

const keyHelp = ofArray([["Tab", "complete, next"], ["Shift+Tab", "previous"], ["Enter", "accept, run"], ["Escape", "cancel"]]);

function view(types, environment, examples, cli, unitVar) {
    const firstLine = defaultArg(tryHead(examples), "");
    const line = Var_create(firstLine);
    const executedLine = Var_create(firstLine);
    const suggestions = Var_create(undefined);
    const width = Var_create(80);
    const output = Signal_map2((line_1, width_1) => evaluate(types, environment, cli, line_1, width_1), executedLine, width);
    const input = new FSharpRef(undefined);
    const write = (text) => {
        Var$1__set_Value_2B595(line, text);
        Var$1__set_Value_2B595(suggestions, undefined);
    };
    const execute = (text_1) => {
        write(text_1);
        Var$1__set_Value_2B595(executedLine, text_1);
    };
    return Html_div_Z714D7FBE(ofArray([Html_div_Z714D7FBE(toList(delay(() => append_1(singleton_1(attr_id_Z721C83C5("examples")), delay(() => map_2((example) => Html_button_Z714D7FBE(ofArray([on_click_2527B487((_arg) => {
        execute(example);
        const option_2 = input.contents;
        if (option_2 != null) {
            const element = (option_2 === someNull) ? null : option_2;
            element.focus();
        }
    }), Html_text_Z721C83C5((example === "") ? cli.Name : example)])), examples)))))), Html_label_Z714D7FBE(ofArray([attr_id_Z721C83C5("prompt"), Html_span_Z714D7FBE(ofArray([attr_id_Z721C83C5("name"), Html_text_Z721C83C5("$ " + cli.Name)])), Html_input_Z714D7FBE(ofArray([attr_id_Z721C83C5("line"), attr_aria_Z384F8060("label", "Command line"), attr_aria_Z384F8060("describedby", "keys"), attr_custom_Z384F8060("autocomplete", "off"), attr_custom_Z384F8060("autocapitalize", "off"), attr_spellcheck_Z1FBCCD16(false), attr_ref_7CBEC989((element_1) => {
        input.contents = element_1;
    }), Base_bindProperty("value", () => (line.Value || "")), on_input_41EFD311((text_2) => {
        write(text_2);
    }), on_keyDown_Z3CE1335((event_1) => {
        const matchValue_1 = event_1.key;
        const matchValue_2 = Var$1__get_Value(suggestions);
        let matchResult, current_1, current_2;
        switch (matchValue_1) {
            case "Tab": {
                if (matchValue_2 == null) {
                    if (!event_1.shiftKey && (Var$1__get_Value(line) !== "")) {
                        matchResult = 1;
                    }
                    else {
                        matchResult = 5;
                    }
                }
                else {
                    matchResult = 0;
                    current_1 = matchValue_2;
                }
                break;
            }
            case "Enter": {
                if (matchValue_2 != null) {
                    if (matchValue_2.Selected != null) {
                        matchResult = 2;
                    }
                    else {
                        matchResult = 3;
                    }
                }
                else {
                    matchResult = 3;
                }
                break;
            }
            case "Escape": {
                if (matchValue_2 != null) {
                    matchResult = 4;
                    current_2 = matchValue_2;
                }
                else {
                    matchResult = 5;
                }
                break;
            }
            default:
                matchResult = 5;
        }
        switch (matchResult) {
            case 0: {
                event_1.preventDefault();
                const next = select(event_1.shiftKey ? -1 : 1, current_1);
                Var$1__set_Value_2B595(line, selectedLine(next));
                Var$1__set_Value_2B595(suggestions, next);
                break;
            }
            case 1: {
                const matchValue = complete(cli, Var$1__get_Value(line));
                if (isEmpty(matchValue)) {
                }
                else {
                    const words = matchValue;
                    event_1.preventDefault();
                    write(completeLine(Var$1__get_Value(line), words));
                    if (length_2(words) > 1) {
                        Var$1__set_Value_2B595(suggestions, new Suggestions(Var$1__get_Value(line), words, undefined));
                    }
                }
                break;
            }
            case 2: {
                write(finishWord(Var$1__get_Value(line)));
                break;
            }
            case 3: {
                execute(Var$1__get_Value(line));
                break;
            }
            case 4: {
                write(current_2.Line);
                break;
            }
            case 5: {
                break;
            }
        }
    })]))])), Html_div_Z714D7FBE(toList(delay(() => append_1(singleton_1(attr_id_Z721C83C5("keys")), delay(() => collect_1((matchValue_4) => singleton_1(Html_span_Z714D7FBE(ofArray([Html_elem("kbd", singleton(Html_text_Z721C83C5(matchValue_4[0]))), Html_text_Z721C83C5(" " + matchValue_4[1])]))), keyHelp)))))), Html_div_Z714D7FBE(ofArray([attr_id_Z721C83C5("candidates"), Html_switchWith_69E4E667(suggestions, suggestionList)])), Html_pre_Z714D7FBE(ofArray([attr_id_Z721C83C5("output"), attr_aria_Z384F8060("live", "polite"), attr_onMount_7CBEC989((element_2) => {
        const measure = () => {
            Var$1__set_Value_2B595(width, columns(element_2));
        };
        measure();
        window.addEventListener("resize", (_arg_1) => {
            measure();
        });
    }), Html_switchWith_69E4E667(output, (text_3) => Html_span_Z714D7FBE(markedText(text_3)))]))]));
}

function followTheme() {
    const page = window.parent.document.documentElement;
    const copy = () => {
        const option_1 = page.getAttribute("data-theme");
        if (option_1 != null) {
            const theme = (typeof option_1 === "string") ? option_1 : value_5(option_1);
            document.documentElement.setAttribute("data-theme", theme);
        }
    };
    copy();
    const options_1 = {
        attributes: true,
    };
    (new MutationObserver((_arg, _arg_1) => {
        copy();
    })).observe(page, options_1);
}

/**
 * The inline functions call it with the types.
 */
export function mount(types, environment, examples, cli) {
    let environment_1;
    followTheme();
    Html_mount("terminal", (environment_1 = ofList(environment, {
        Compare: (x, y) => (comparePrimitives(x, y) | 0),
    }), () => view(types, environment_1, examples, cli, undefined)));
}

