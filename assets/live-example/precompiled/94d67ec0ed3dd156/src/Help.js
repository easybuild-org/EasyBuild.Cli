
import { toStringOrEmpty, Record } from "fable-library-js/Types.js";
import { option_type, char_type, bool_type, list_type, record_type, lambda_type, string_type } from "fable-library-js/Reflection.js";
import { green, yellow, red, underline, bold } from "../fable_modules/Scriptorium.Ink.1.1.0/Ink.fs.js";
import { reduce, max as max_1, reverse, fold, ofArray, tryLast, ofArrayWithTail, cons, append as append_1, concat, length, tail, head, choose, collect, exists, map, singleton, empty, isEmpty, filter } from "fable-library-js/List.js";
import { Description_firstParagraph, Description_normalize } from "./Types.js";
import { trimStart, split, isNullOrEmpty, join } from "fable-library-js/String.js";
import { Item, ItemModule_options, OptionMetadata, ItemModule_arguments, ItemModule_rest, ArgumentMetadata, OptionMetadataModule_names, OptionMetadataModule_withoutDashes } from "./Advanced.js";
import { curry2, comparePrimitives, equals } from "fable-library-js/Util.js";
import { exists as exists_1, collect as collect_1, empty as empty_1, singleton as singleton_1, append, delay, toList } from "fable-library-js/Seq.js";
import { value as value_1 } from "fable-library-js/Option.js";
import { CompletionCommand_args, ShellModule_all, ShellModule_name, HelpDetail } from "./Definition.js";
import { isWhiteSpace } from "fable-library-js/Char.js";
import { CompletionInstall_steps, CompletionInstall_invocation } from "./Completion/Completion.js";
import { Resolve_defaultLeaf, Resolve_commandPath, Resolve_tokens, Resolve_resolve } from "./Resolve.js";
import { BuiltIn_rootCommands, BuiltIn_options } from "./BuiltIn.js";
import { Operators_InvalidArg } from "fable-library-js/FSharp.Core.js";
import { max, min } from "fable-library-js/Double.js";

/**
 * The functions that decorate parts of help and error output, for example with colors.
 */
export class TextStyle extends Record {
    constructor(Heading, Label, Error$, Warning, Pointer, Hint) {
        super();
        this.Heading = Heading;
        this.Label = Label;
        this.Error = Error$;
        this.Warning = Warning;
        this.Pointer = Pointer;
        this.Hint = Hint;
    }
}

export function TextStyle_$reflection() {
    return record_type("EasyBuild.Cli.TextStyle", [], TextStyle, () => [["Heading", lambda_type(string_type, string_type)], ["Label", lambda_type(string_type, string_type)], ["Error", lambda_type(string_type, string_type)], ["Warning", lambda_type(string_type, string_type)], ["Pointer", lambda_type(string_type, string_type)], ["Hint", lambda_type(string_type, string_type)]]);
}

export const TextStyleModule_plain = new TextStyle((x) => x, (x_1) => x_1, (x_2) => x_2, (x_3) => x_3, (x_4) => x_4, (x_5) => x_5);

export const TextStyleModule_colored = new TextStyle((arg) => bold(underline(arg)), bold, (arg_1) => bold(red(arg_1)), (arg_2) => bold(yellow(arg_2)), red, green);

/**
 * One line of a help section.
 */
export class HelpEntry extends Record {
    constructor(Label, Description) {
        super();
        this.Label = Label;
        this.Description = Description;
    }
}

export function HelpEntry_$reflection() {
    return record_type("EasyBuild.Cli.HelpEntry", [], HelpEntry, () => [["Label", string_type], ["Description", string_type]]);
}

/**
 * A section of a help page.
 */
export class HelpSection extends Record {
    constructor(Heading, Groups, Wrap) {
        super();
        this.Heading = Heading;
        this.Groups = Groups;
        this.Wrap = Wrap;
    }
}

export function HelpSection_$reflection() {
    return record_type("EasyBuild.Cli.HelpSection", [], HelpSection, () => [["Heading", string_type], ["Groups", list_type(list_type(HelpEntry_$reflection()))], ["Wrap", bool_type]]);
}

/**
 * The content of a help page. <c>Help.render</c> writes it as text.
 */
export class HelpPage extends Record {
    constructor(Description, Usage, Sections, Examples) {
        super();
        this.Description = Description;
        this.Usage = Usage;
        this.Sections = Sections;
        this.Examples = Examples;
    }
}

export function HelpPage_$reflection() {
    return record_type("EasyBuild.Cli.HelpPage", [], HelpPage, () => [["Description", string_type], ["Usage", string_type], ["Sections", list_type(HelpSection_$reflection())], ["Examples", list_type(string_type)]]);
}

function Help_entry(label, description) {
    return new HelpEntry(label, description);
}

function Help_groupedSection(heading, groups) {
    const matchValue = filter((arg) => !isEmpty(arg), groups);
    if (isEmpty(matchValue)) {
        return empty();
    }
    else {
        return singleton(new HelpSection(heading, matchValue, true));
    }
}

function Help_section(heading, entries) {
    return Help_groupedSection(heading, singleton(entries));
}

function Help_describe(detail, text) {
    if (detail.tag === 1) {
        return Description_normalize(text);
    }
    else {
        return Description_firstParagraph(text);
    }
}

class Help_OptionLine extends Record {
    constructor(Short, Label, Description) {
        super();
        this.Short = Short;
        this.Label = Label;
        this.Description = Description;
    }
}

function Help_OptionLine_$reflection() {
    return record_type("EasyBuild.Cli.Help.OptionLine", [], Help_OptionLine, () => [["Short", option_type(char_type)], ["Label", string_type], ["Description", string_type]]);
}

function Help_builtIn(short, label, description) {
    return new Help_OptionLine(short, label, description);
}

function Help_optionLine(detail, metadata) {
    let matchValue_3, matchValue_4, name_2, placeholder_2, placeholder_3, placeholder_1;
    const long = join(", ", map((name) => {
        if (metadata.Negatable) {
            return "--[no-]" + OptionMetadataModule_withoutDashes(name);
        }
        else {
            return name;
        }
    }, OptionMetadataModule_names(metadata)));
    const showChoices = !isEmpty(metadata.Choices) && !equals(metadata.Placeholder, ("<" + join("|", metadata.Choices)) + ">");
    const details = toList(delay(() => append((metadata.Deprecated != null) ? singleton_1("[deprecated]") : empty_1(), delay(() => {
        const help = Help_describe(detail, metadata.Help);
        return append(!isNullOrEmpty(help) ? singleton_1(help) : empty_1(), delay(() => append(metadata.Required ? singleton_1("[required]") : empty_1(), delay(() => append(showChoices ? singleton_1(("[possible values: " + join(", ", metadata.Choices)) + "]") : empty_1(), delay(() => {
            let matchValue;
            return append((matchValue = metadata.ValueNote, (matchValue == null) ? (empty_1()) : singleton_1(`[${((typeof matchValue === "string") ? matchValue : value_1(matchValue)) || ""}]`)), delay(() => {
                let matchValue_1, text_2;
                return equals(detail, HelpDetail.Long) ? append((matchValue_1 = metadata.DefaultText, (matchValue_1 != null) ? ((((typeof matchValue_1 === "string") ? matchValue_1 : value_1(matchValue_1)) !== "") ? ((text_2 = ((typeof matchValue_1 === "string") ? matchValue_1 : value_1(matchValue_1)), singleton_1(`[default: ${text_2 || ""}]`))) : (empty_1())) : (empty_1())), delay(() => {
                    const matchValue_2 = metadata.EnvironmentVariable;
                    if (matchValue_2 == null) {
                        return empty_1();
                    }
                    else {
                        return singleton_1(`[env: ${((typeof matchValue_2 === "string") ? matchValue_2 : value_1(matchValue_2)) || ""}]`);
                    }
                })) : empty_1();
            }));
        }))))));
    }))));
    return new Help_OptionLine(metadata.Short, (matchValue_3 = metadata.Placeholder, (matchValue_4 = metadata.RestName, (matchValue_3 == null) ? ((matchValue_4 == null) ? long : ((name_2 = ((typeof matchValue_4 === "string") ? matchValue_4 : value_1(matchValue_4)), `${long || ""} [${name_2 || ""}...]`))) : ((matchValue_4 == null) ? ((((typeof matchValue_3 === "string") ? matchValue_3 : value_1(matchValue_3), metadata.ImplicitValue != null)) ? ((placeholder_2 = ((typeof matchValue_3 === "string") ? matchValue_3 : value_1(matchValue_3)), `${long || ""}[=${placeholder_2 || ""}]`)) : ((placeholder_3 = ((typeof matchValue_3 === "string") ? matchValue_3 : value_1(matchValue_3)), (long + " ") + placeholder_3))) : ((placeholder_1 = ((typeof matchValue_3 === "string") ? matchValue_3 : value_1(matchValue_3)), `${long || ""} ${placeholder_1 || ""}...`))))), join(" ", details));
}

function Help_optionGroups(groups) {
    const anyShort = exists((list) => exists((_arg) => (_arg.Short != null), list), groups);
    return map((list_2) => map((line) => {
        const matchValue = line.Short;
        if (matchValue == null) {
            if (anyShort) {
                return Help_entry("    " + line.Label, line.Description);
            }
            else {
                return Help_entry(line.Label, line.Description);
            }
        }
        else {
            return Help_entry((("-" + matchValue) + ", ") + line.Label, line.Description);
        }
    }, list_2), groups);
}

function Help_visible(options) {
    return filter((metadata) => !metadata.Hidden, options);
}

function Help_optionGroupSection(detail, heading, groups) {
    return Help_groupedSection(heading, Help_optionGroups(map((arg) => map((metadata) => Help_optionLine(detail, metadata), Help_visible(arg)), groups)));
}

function Help_optionSection(detail, heading, options) {
    return Help_optionGroupSection(detail, heading, singleton(options));
}

function Help_alwaysPresent(items) {
    return collect((_arg) => {
        switch (_arg.tag) {
            case 5:
                return Help_alwaysPresent(_arg.fields[1]);
            case 3:
            case 4:
            case 1:
            case 2:
                return empty();
            default:
                return singleton(_arg.fields[0]);
        }
    }, items);
}

function Help_usageArguments(items) {
    const inGroup = (children) => map((argument) => (new ArgumentMetadata(argument.Name, argument.Help, argument.Choices, argument.Hint, argument.PathCompletion, argument.Complete, false, argument.Repeatable, argument.DefaultText, argument.ValueNote, argument.ValueMistakes)), Help_usageArguments(children));
    return collect((_arg) => {
        switch (_arg.tag) {
            case 5:
                return Help_usageArguments(_arg.fields[1]);
            case 4:
                return inGroup(_arg.fields[0]);
            case 3:
                return collect(inGroup, _arg.fields[0]);
            case 0:
            case 2:
                return empty();
            default:
                return singleton(_arg.fields[0]);
        }
    }, items);
}

function Help_usageOf(items) {
    return toList(delay(() => append(collect_1((metadata) => {
        let placeholder_1, placeholder_2;
        if (!metadata.Hidden) {
            const matchValue_1 = metadata.Placeholder;
            if (metadata.Required) {
                return (matchValue_1 == null) ? singleton_1(metadata.Long) : ((((typeof matchValue_1 === "string") ? matchValue_1 : value_1(matchValue_1), metadata.ImplicitValue != null)) ? ((placeholder_1 = ((typeof matchValue_1 === "string") ? matchValue_1 : value_1(matchValue_1)), singleton_1(`${metadata.Long || ""}[=${placeholder_1 || ""}]`))) : ((placeholder_2 = ((typeof matchValue_1 === "string") ? matchValue_1 : value_1(matchValue_1)), singleton_1((metadata.Long + " ") + placeholder_2))));
            }
            else {
                return empty_1();
            }
        }
        else {
            return empty_1();
        }
    }, Help_alwaysPresent(items)), delay(() => append(collect_1((argument) => {
        const matchValue_4 = argument.Repeatable;
        return argument.Required ? (matchValue_4 ? singleton_1(argument.Name + "...") : singleton_1(argument.Name)) : (matchValue_4 ? singleton_1(`[${argument.Name || ""}...]`) : singleton_1(`[${argument.Name || ""}]`));
    }, Help_usageArguments(items)), delay(() => {
        const matchValue_6 = ItemModule_rest(items);
        if (matchValue_6 == null) {
            return empty_1();
        }
        else {
            return singleton_1(`[${((typeof matchValue_6 === "string") ? matchValue_6 : value_1(matchValue_6)) || ""}...]`);
        }
    }))))));
}

function Help_argumentSection(detail, items) {
    return Help_section("Arguments", map((argument) => Help_entry(argument.Name, join(" ", toList(delay(() => {
        const help = Help_describe(detail, argument.Help);
        return append(!isNullOrEmpty(help) ? singleton_1(help) : empty_1(), delay(() => {
            let matchValue;
            return append((matchValue = argument.Choices, isEmpty(matchValue) ? (empty_1()) : singleton_1(("[possible values: " + join(", ", matchValue)) + "]")), delay(() => {
                let matchValue_1;
                return append((matchValue_1 = argument.ValueNote, (matchValue_1 == null) ? (empty_1()) : singleton_1(`[${((typeof matchValue_1 === "string") ? matchValue_1 : value_1(matchValue_1)) || ""}]`)), delay(() => {
                    if (equals(detail, HelpDetail.Long)) {
                        const matchValue_2 = argument.DefaultText;
                        let matchResult, text_2;
                        if (matchValue_2 != null) {
                            if (((typeof matchValue_2 === "string") ? matchValue_2 : value_1(matchValue_2)) !== "") {
                                matchResult = 0;
                                text_2 = ((typeof matchValue_2 === "string") ? matchValue_2 : value_1(matchValue_2));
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
                                return singleton_1(`[default: ${text_2 || ""}]`);
                            default: {
                                return empty_1();
                            }
                        }
                    }
                    else {
                        return empty_1();
                    }
                }));
            }));
        }));
    })))), ItemModule_arguments(items)));
}

function Help_directOptions(items) {
    return choose((_arg) => {
        let matchResult, metadata_1;
        if (_arg.tag === 0) {
            if (!_arg.fields[0].Hidden) {
                matchResult = 0;
                metadata_1 = _arg.fields[0];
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
                return metadata_1;
            default:
                return undefined;
        }
    }, items);
}

function Help_inGroup(options) {
    return map((metadata) => (new OptionMetadata(metadata.Long, metadata.Aliases, metadata.Short, metadata.Help, metadata.Placeholder, metadata.ImplicitValue, metadata.Choices, metadata.Hint, metadata.PathCompletion, metadata.Complete, false, metadata.Repeatable, metadata.RestName, metadata.Negatable, metadata.EnvironmentVariable, metadata.ConfigurationKey, metadata.DefaultText, metadata.DefaultState, metadata.ValueNote, metadata.ValueMistakes, metadata.Hidden, metadata.Deprecated)), options);
}

function Help_alternativeOptions(alternatives) {
    return collect((_arg) => {
        let matchResult, nested, alternative;
        if (!isEmpty(_arg)) {
            switch (head(_arg).tag) {
                case 3: {
                    if (isEmpty(tail(_arg))) {
                        matchResult = 0;
                        nested = head(_arg).fields[0];
                    }
                    else {
                        matchResult = 1;
                        alternative = _arg;
                    }
                    break;
                }
                case 5: {
                    if (!isEmpty(head(_arg).fields[1])) {
                        if (head(head(_arg).fields[1]).tag === 3) {
                            if (isEmpty(tail(head(_arg).fields[1]))) {
                                if (isEmpty(tail(_arg))) {
                                    matchResult = 0;
                                    nested = head(head(_arg).fields[1]).fields[0];
                                }
                                else {
                                    matchResult = 1;
                                    alternative = _arg;
                                }
                            }
                            else {
                                matchResult = 1;
                                alternative = _arg;
                            }
                        }
                        else {
                            matchResult = 1;
                            alternative = _arg;
                        }
                    }
                    else {
                        matchResult = 1;
                        alternative = _arg;
                    }
                    break;
                }
                default: {
                    matchResult = 1;
                    alternative = _arg;
                }
            }
        }
        else {
            matchResult = 1;
            alternative = _arg;
        }
        switch (matchResult) {
            case 0:
                return Help_alternativeOptions(nested);
            default:
                return singleton(ItemModule_options(alternative));
        }
    }, alternatives);
}

function Help_alternativeGroups(alternatives) {
    const groups = Help_alternativeOptions(alternatives);
    if (exists((options) => (length(Help_visible(options)) > 1), groups)) {
        return groups;
    }
    else {
        return singleton(concat(groups));
    }
}

function Help_groupSections(detail, heading, items) {
    const group = (suffix, groups) => Help_optionGroupSection(detail, `${heading || ""} (${toStringOrEmpty(suffix)})`, map(Help_inGroup, groups));
    return collect((_arg) => {
        let matchResult, alternatives, alternatives_1, children, heading_1, children_1, children_2, heading_2;
        switch (_arg.tag) {
            case 0:
            case 1:
            case 2: {
                matchResult = 5;
                break;
            }
            case 4: {
                if (!isEmpty(_arg.fields[0])) {
                    switch (head(_arg.fields[0]).tag) {
                        case 3: {
                            if (isEmpty(tail(_arg.fields[0]))) {
                                matchResult = 1;
                                alternatives_1 = head(_arg.fields[0]).fields[0];
                            }
                            else {
                                matchResult = 3;
                                children_1 = _arg.fields[0];
                            }
                            break;
                        }
                        case 5: {
                            if (isEmpty(tail(_arg.fields[0]))) {
                                matchResult = 2;
                                children = head(_arg.fields[0]).fields[1];
                                heading_1 = head(_arg.fields[0]).fields[0];
                            }
                            else {
                                matchResult = 3;
                                children_1 = _arg.fields[0];
                            }
                            break;
                        }
                        default: {
                            matchResult = 3;
                            children_1 = _arg.fields[0];
                        }
                    }
                }
                else {
                    matchResult = 3;
                    children_1 = _arg.fields[0];
                }
                break;
            }
            case 5: {
                matchResult = 4;
                children_2 = _arg.fields[1];
                heading_2 = _arg.fields[0];
                break;
            }
            default: {
                matchResult = 0;
                alternatives = _arg.fields[0];
            }
        }
        switch (matchResult) {
            case 0:
                return group("one of", Help_alternativeGroups(alternatives));
            case 1:
                return group("at most one of", Help_alternativeGroups(alternatives_1));
            case 2:
                return Help_groupSections(detail, heading_1, singleton(new Item(/* AllOrNone */ 4, [children])));
            case 3:
                return group("all or none", singleton(ItemModule_options(children_1)));
            case 4:
                return append_1(Help_optionSection(detail, heading_2, Help_directOptions(children_2)), Help_groupSections(detail, heading_2, children_2));
            default:
                return empty();
        }
    }, items);
}

const Help_helpLine = Help_builtIn("h", "--help", "Show help");

const Help_completionDescription = "Print the shell completion script";

function Help_commandDescription(command) {
    const description = (command.Deprecated == null) ? Description_firstParagraph(command.Description) : ("[deprecated] " + Description_firstParagraph(command.Description)).trimEnd();
    if (command.IsDefault) {
        return (description + " [default]").trimStart();
    }
    else {
        return description;
    }
}

function Help_pageDescription(detail, description, deprecated) {
    const description_1 = Help_describe(detail, description);
    if (deprecated == null) {
        return description_1;
    }
    else if (((typeof deprecated === "string") ? deprecated : value_1(deprecated), isNullOrEmpty(description_1))) {
        const message_1 = (typeof deprecated === "string") ? deprecated : value_1(deprecated);
        return `Deprecated: ${message_1 || ""}`;
    }
    else {
        const message_2 = (typeof deprecated === "string") ? deprecated : value_1(deprecated);
        return `${description_1 || ""}

Deprecated: ${message_2 || ""}`;
    }
}

function Help_installSection(detail, commandName) {
    if (detail.tag === 1) {
        if (exists_1(isWhiteSpace, commandName.split(""))) {
            return empty();
        }
        else {
            return map((installSection) => (new HelpSection(installSection.Heading, installSection.Groups, false)), Help_section("Install", toList(delay(() => collect_1((shell) => {
                const invocation = CompletionInstall_invocation(commandName, shell, commandName);
                return singleton_1(Help_entry(ShellModule_name(shell), join("\n", CompletionInstall_steps(shell, invocation, commandName))));
            }, ShellModule_all)))));
        }
    }
    else {
        return empty();
    }
}

/**
 * Makes the help page of the command at <c>path</c>.
 * 
 * The function reads the definition of the CLI. It does not parse a command line.
 */
export function Help_page(cli, detail, path) {
    const resolution = Resolve_resolve(ItemModule_options(cli.Globals.Items), false, false, false, cli.Root, Resolve_tokens(path));
    const usagePrefix = join(" ", cons(cli.Name, Resolve_commandPath(resolution)));
    const globalSection = append_1(Help_optionSection(detail, "Global options", Help_directOptions(cli.Globals.Items)), Help_groupSections(detail, "Global options", cli.Globals.Items));
    const usageWith = (items, others) => join(" ", append_1(ofArrayWithTail([usagePrefix, "[OPTIONS]"], Help_usageOf(append_1(cli.Globals.Items, items))), others));
    const ownOptions = (items_1, builtIns) => Help_groupedSection("Options", Help_optionGroups(singleton(append_1(map((metadata) => Help_optionLine(detail, metadata), Help_directOptions(items_1)), builtIns))));
    const builtIns_1 = map((_arg) => {
        if (_arg.tag === 1) {
            return Help_builtIn(undefined, "--version", "Show the version");
        }
        else {
            return Help_helpLine;
        }
    }, BuiltIn_options(cli.Version != null, resolution.NamesCommand));
    const leafPage = (description, deprecated, examples, items_2) => (new HelpPage(Help_pageDescription(detail, description, deprecated), usageWith(items_2, empty()), append_1(Help_argumentSection(detail, items_2), append_1(ownOptions(items_2, builtIns_1), append_1(Help_groupSections(detail, "Options", items_2), globalSection))), (detail.tag === 1) ? examples : empty()));
    const groupPage = (description_1, deprecated_1, examples_1, commands, isRoot) => {
        const commandEntries = toList(delay(() => append(collect_1((command) => (!command.Hidden ? singleton_1(Help_entry(join(", ", cons(command.Name, command.Aliases)), Help_commandDescription(command))) : empty_1()), commands), delay(() => (isRoot ? collect_1((command_1) => ((command_1.tag === 1) ? singleton_1(Help_entry("completion", Help_completionDescription)) : singleton_1(Help_entry("help", "Show the help of a command"))), BuiltIn_rootCommands(cli.HelpCommand)) : empty_1())))));
        const commandUsage = usageWith(empty(), singleton("<COMMAND>"));
        let patternInput;
        const matchValue_1 = Resolve_defaultLeaf(commands);
        if (matchValue_1 == null) {
            patternInput = [commandUsage, empty(), empty()];
        }
        else {
            const command_2 = matchValue_1[0];
            const args = matchValue_1[1];
            patternInput = [(usageWith(args.Items, empty()) + "\n") + commandUsage, args.Items, command_2.Examples];
        }
        const defaultItems = patternInput[1];
        return new HelpPage(Help_pageDescription(detail, description_1, deprecated_1), patternInput[0], append_1(Help_section("Commands", commandEntries), append_1(Help_argumentSection(detail, defaultItems), append_1(ownOptions(defaultItems, builtIns_1), append_1(Help_groupSections(detail, "Options", defaultItems), globalSection)))), (detail.tag === 1) ? append_1(examples_1, patternInput[2]) : empty());
    };
    const matchValue_2 = resolution.Target;
    const matchValue_3 = resolution.Rest;
    let matchResult, commands_1, args_1, command_4, args_2;
    switch (matchValue_2.tag) {
        case 2: {
            if (isEmpty(matchValue_3)) {
                matchResult = 0;
            }
            else {
                matchResult = 4;
            }
            break;
        }
        case 1: {
            if (matchValue_2.fields[1].tag === 0) {
                if (isEmpty(matchValue_3)) {
                    matchResult = 1;
                    commands_1 = matchValue_2.fields[0];
                }
                else {
                    matchResult = 4;
                }
            }
            else {
                matchResult = 4;
            }
            break;
        }
        case 0: {
            if (matchValue_2.fields[0] == null) {
                if (isEmpty(matchValue_3)) {
                    matchResult = 3;
                    args_2 = matchValue_2.fields[1];
                }
                else {
                    matchResult = 4;
                }
            }
            else if (isEmpty(matchValue_3)) {
                matchResult = 2;
                args_1 = matchValue_2.fields[1];
                command_4 = matchValue_2.fields[0];
            }
            else {
                matchResult = 4;
            }
            break;
        }
        default:
            matchResult = 4;
    }
    switch (matchResult) {
        case 0:
            return new HelpPage(Help_completionDescription, join(" ", ofArrayWithTail([usagePrefix, "[OPTIONS]"], Help_usageOf(CompletionCommand_args.Items))), append_1(Help_argumentSection(detail, CompletionCommand_args.Items), append_1(ownOptions(CompletionCommand_args.Items, singleton(Help_helpLine)), Help_installSection(detail, cli.Name))), empty());
        case 1: {
            const matchValue_5 = tryLast(resolution.Commands);
            if (matchValue_5 == null) {
                return groupPage(cli.Description, undefined, empty(), commands_1, true);
            }
            else {
                const command_3 = matchValue_5;
                return groupPage(command_3.Description, command_3.Deprecated, command_3.Examples, commands_1, false);
            }
        }
        case 2:
            return leafPage(command_4.Description, command_4.Deprecated, command_4.Examples, args_1.Items);
        case 3:
            return leafPage(cli.Description, undefined, empty(), args_2.Items);
        default:
            throw Operators_InvalidArg("path", `No help page for '${join(" ", path)}'`);
    }
}

const Help_minimumDescriptionWidth = 24;

const Help_stackedIndent = 8;

export function Help_wrap(width, text) {
    return collect((line) => {
        const words = ofArray(split(line, [" "], undefined, 1));
        if (!isEmpty(words)) {
            if (line.length <= width) {
                return singleton(line);
            }
            else {
                const indent = Array(min((line.length - trimStart(line, " ").length) | 0, max(0, (width - 1) | 0)) + 1).join(" ");
                const patternInput = fold((tupledArg, word) => {
                    const lines = tupledArg[0];
                    const current = tupledArg[1];
                    if ((((current.length + 1) + word.length) | 0) > width) {
                        return [cons(current, lines), indent + word];
                    }
                    else {
                        return [lines, (current + " ") + word];
                    }
                }, [empty(), indent + head(words)], tail(words));
                return reverse(cons(patternInput[1], patternInput[0]));
            }
        }
        else {
            return singleton("");
        }
    }, ofArray(split(text, ["\n"], undefined, 0)));
}

/**
 * Writes a help page as text with a style.
 * 
 * When <c>width</c> has a value, descriptions wrap to that number of columns.
 */
export function Help_renderWith(style, width, page) {
    let usage;
    const indent = "Usage: ".length | 0;
    const lines_2 = (width == null) ? ofArray(split(page.Usage, ["\n"], undefined, 0)) : Help_wrap(max(1, (width - indent) | 0), page.Usage);
    usage = ((style.Heading("Usage:") + " ") + join("\n" + (Array(indent + 1).join(" ")), lines_2));
    return join("\n\n", toList(delay(() => {
        let text;
        return append(!isNullOrEmpty(page.Description) ? singleton_1((text = page.Description, (width == null) ? text : join("\n", Help_wrap(width, text)))) : empty_1(), delay(() => append(singleton_1(usage), delay(() => append(map((helpSection) => {
            let width_2;
            const labelWidth = max_1(map((item) => (item.Label.length | 0), concat(helpSection.Groups)), {
                Compare: (x, y) => (comparePrimitives(x, y) | 0),
            }) | 0;
            const descriptionColumn = ((2 + labelWidth) + 2) | 0;
            const stacked = (width != null) && ((helpSection.Wrap) && ((width_2 = (width | 0), ((width_2 - descriptionColumn) | 0) < Help_minimumDescriptionWidth)));
            const indented = (column, line) => {
                if (line === "") {
                    return "";
                }
                else {
                    return (Array(column + 1).join(" ")) + line;
                }
            };
            return join("\n", cons(style.Heading(helpSection.Heading + ":"), reduce((first_1, second) => append_1(first_1, cons("", second)), map((list_4) => collect((item_1) => {
                let width_5, width_6;
                const label = "  " + style.Label(item_1.Label);
                const descriptionLines = (width != null) ? ((stacked) ? ((width_5 = (width | 0), Help_wrap(max(1, (width_5 - Help_stackedIndent) | 0), item_1.Description))) : ((helpSection.Wrap) ? ((width_6 = (width | 0), Help_wrap((width_6 - descriptionColumn) | 0, item_1.Description))) : ofArray(split(item_1.Description, ["\n"], undefined, 0)))) : ofArray(split(item_1.Description, ["\n"], undefined, 0));
                if (isNullOrEmpty(item_1.Description)) {
                    return singleton(label);
                }
                else if (!isEmpty(descriptionLines)) {
                    if (stacked) {
                        return cons(label, map(curry2(indented)(Help_stackedIndent), descriptionLines));
                    }
                    else {
                        return cons((label + (Array((((labelWidth - item_1.Label.length) + 2) | 0) + 1).join(" "))) + head(descriptionLines), map(curry2(indented)(descriptionColumn), tail(descriptionLines)));
                    }
                }
                else {
                    return singleton(label);
                }
            }, list_4), helpSection.Groups))));
        }, filter((helpSection_1) => exists((arg) => !isEmpty(arg), helpSection_1.Groups), page.Sections)), delay(() => {
            const matchValue = page.Examples;
            if (isEmpty(matchValue)) {
                return empty_1();
            }
            else {
                return singleton_1(join("\n", cons(style.Heading("Examples:"), map((example) => ("  " + example), matchValue))));
            }
        }))))));
    })));
}

/**
 * Writes a help page as plain text, without wrapping.
 */
export function Help_render(page) {
    return Help_renderWith(TextStyleModule_plain, undefined, page);
}

