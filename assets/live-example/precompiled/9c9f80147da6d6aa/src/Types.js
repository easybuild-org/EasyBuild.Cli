
import { Record, Union } from "fable-library-js/Types.js";
import { class_type, bool_type, lambda_type, char_type, list_type, option_type, record_type, union_type, string_type, int32_type } from "fable-library-js/Reflection.js";
import { PathCompletion_$reflection, ValueHint_$reflection } from "./Value.js";
import { tryPick, choose, singleton, collect, contains, cons } from "fable-library-js/List.js";
import { stringHash } from "fable-library-js/Util.js";
import { join, concat, indexOf, replace, substring, startsWith } from "fable-library-js/String.js";
import { FSharpResult$2 } from "fable-library-js/Result.js";

/**
 * Where a raw value comes from.
 */
export class Source extends Union {
    constructor(tag, fields) {
        super();
        this.tag = tag;
        this.fields = fields;
    }
    cases() {
        return ["CommandLine", "EnvironmentVariable", "Configuration"];
    }
}

export function Source_$reflection() {
    return union_type("EasyBuild.Cli.Source", [], Source, () => [[["index", int32_type]], [["name", string_type]], [["key", string_type]]]);
}

/**
 * One raw value and its source.
 */
export class Token extends Record {
    constructor(Text$, Source, OptionSource) {
        super();
        this.Text = Text$;
        this.Source = Source;
        this.OptionSource = OptionSource;
    }
}

export function Token_$reflection() {
    return record_type("EasyBuild.Cli.Token", [], Token, () => [["Text", string_type], ["Source", Source_$reflection()], ["OptionSource", Source_$reflection()]]);
}

/**
 * The kinds of usage errors.
 */
export class CliErrorKind extends Union {
    constructor(tag, fields) {
        super();
        this.tag = tag;
        this.fields = fields;
    }
    cases() {
        return ["UnknownOption", "UnknownCommand", "MissingOptionValue", "InvalidValue", "MissingRequiredOption", "MissingRequiredArgument", "RepeatedOption", "UnexpectedArgument", "UnexpectedValue", "MissingCommand", "MissingAlternative", "ConflictingAlternatives", "Validation"];
    }
    static MissingCommand = new CliErrorKind(9, []);
}

export function CliErrorKind_$reflection() {
    return union_type("EasyBuild.Cli.CliErrorKind", [], CliErrorKind, () => [[["name", string_type], ["suggestion", option_type(string_type)]], [["name", string_type], ["suggestion", option_type(string_type)]], [["name", string_type], ["placeholder", string_type]], [["name", string_type], ["reason", string_type]], [["name", string_type], ["placeholder", string_type], ["environmentVariable", option_type(string_type)]], [["name", string_type]], [["name", string_type]], [["text", string_type]], [["name", string_type]], [], [["alternatives", list_type(string_type)]], [["first", string_type], ["second", string_type]], [["message", string_type]]]);
}

/**
 * A usage error.
 */
export class CliError extends Record {
    constructor(Kind, Source) {
        super();
        this.Kind = Kind;
        this.Source = Source;
    }
}

export function CliError_$reflection() {
    return record_type("EasyBuild.Cli.CliError", [], CliError, () => [["Kind", CliErrorKind_$reflection()], ["Source", option_type(Source_$reflection())]]);
}

/**
 * The definition of an option or a flag that help, completion and verification read.
 */
export class OptionMetadata extends Record {
    constructor(Long, Aliases, Short, Help, Placeholder, ImplicitValue, Choices, Hint, PathCompletion, Complete, Required, Repeatable, RestName, Negatable, EnvironmentVariable, ConfigurationKey, DefaultText, ValueNote, ValueMistakes) {
        super();
        this.Long = Long;
        this.Aliases = Aliases;
        this.Short = Short;
        this.Help = Help;
        this.Placeholder = Placeholder;
        this.ImplicitValue = ImplicitValue;
        this.Choices = Choices;
        this.Hint = Hint;
        this.PathCompletion = PathCompletion;
        this.Complete = Complete;
        this.Required = Required;
        this.Repeatable = Repeatable;
        this.RestName = RestName;
        this.Negatable = Negatable;
        this.EnvironmentVariable = EnvironmentVariable;
        this.ConfigurationKey = ConfigurationKey;
        this.DefaultText = DefaultText;
        this.ValueNote = ValueNote;
        this.ValueMistakes = ValueMistakes;
    }
}

export function OptionMetadata_$reflection() {
    return record_type("EasyBuild.Cli.OptionMetadata", [], OptionMetadata, () => [["Long", string_type], ["Aliases", list_type(string_type)], ["Short", option_type(char_type)], ["Help", string_type], ["Placeholder", option_type(string_type)], ["ImplicitValue", option_type(string_type)], ["Choices", list_type(string_type)], ["Hint", ValueHint_$reflection()], ["PathCompletion", option_type(lambda_type(string_type, PathCompletion_$reflection()))], ["Complete", option_type(lambda_type(string_type, list_type(string_type)))], ["Required", bool_type], ["Repeatable", bool_type], ["RestName", option_type(string_type)], ["Negatable", bool_type], ["EnvironmentVariable", option_type(string_type)], ["ConfigurationKey", option_type(string_type)], ["DefaultText", option_type(string_type)], ["ValueNote", option_type(string_type)], ["ValueMistakes", list_type(string_type)]]);
}

export function OptionMetadataModule_hasShort(short, metadata) {
    const matchValue = metadata.Short;
    if (matchValue == null) {
        return false;
    }
    else {
        return matchValue === short;
    }
}

export function OptionMetadataModule_names(metadata) {
    return cons(metadata.Long, metadata.Aliases);
}

export function OptionMetadataModule_hasName(name, metadata) {
    return contains(name, OptionMetadataModule_names(metadata), {
        Equals: (x, y) => (x === y),
        GetHashCode: (x) => (stringHash(x) | 0),
    });
}

export function OptionMetadataModule_withoutDashes(name) {
    if (startsWith(name, "--", 4)) {
        return substring(name, 2);
    }
    else {
        return name;
    }
}

export function OptionMetadataModule_negation(name) {
    return "--no-" + OptionMetadataModule_withoutDashes(name);
}

/**
 * The definition of a positional argument that help, completion and verification read.
 */
export class ArgumentMetadata extends Record {
    constructor(Name, Help, Choices, Hint, PathCompletion, Complete, Required, Repeatable, ValueNote, ValueMistakes) {
        super();
        this.Name = Name;
        this.Help = Help;
        this.Choices = Choices;
        this.Hint = Hint;
        this.PathCompletion = PathCompletion;
        this.Complete = Complete;
        this.Required = Required;
        this.Repeatable = Repeatable;
        this.ValueNote = ValueNote;
        this.ValueMistakes = ValueMistakes;
    }
}

export function ArgumentMetadata_$reflection() {
    return record_type("EasyBuild.Cli.ArgumentMetadata", [], ArgumentMetadata, () => [["Name", string_type], ["Help", string_type], ["Choices", list_type(string_type)], ["Hint", ValueHint_$reflection()], ["PathCompletion", option_type(lambda_type(string_type, PathCompletion_$reflection()))], ["Complete", option_type(lambda_type(string_type, list_type(string_type)))], ["Required", bool_type], ["Repeatable", bool_type], ["ValueNote", option_type(string_type)], ["ValueMistakes", list_type(string_type)]]);
}

/**
 * One node of the definition of an <c>Args&lt;'T&gt;</c>.
 */
export class Item extends Union {
    constructor(tag, fields) {
        super();
        this.tag = tag;
        this.fields = fields;
    }
    cases() {
        return ["Option", "Argument", "Rest", "Exclusive", "AllOrNone", "Section"];
    }
}

export function Item_$reflection() {
    return union_type("EasyBuild.Cli.Item", [], Item, () => [[["Item", OptionMetadata_$reflection()]], [["Item", ArgumentMetadata_$reflection()]], [["name", string_type]], [["alternatives", list_type(list_type(Item_$reflection()))]], [["items", list_type(Item_$reflection())]], [["heading", string_type], ["items", list_type(Item_$reflection())]]]);
}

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
}

export function Args$1_$reflection(gen0) {
    return record_type("EasyBuild.Cli.Args`1", [gen0], Args$1, () => [["Items", list_type(Item_$reflection())], ["Run", lambda_type(class_type("System.Collections.Generic.IReadOnlyDictionary`2", [string_type, list_type(Token_$reflection())]), union_type("Microsoft.FSharp.Core.FSharpResult`2", [gen0, list_type(CliError_$reflection())], FSharpResult$2, () => [[["ResultValue", gen0]], [["ErrorValue", list_type(CliError_$reflection())]]]))]]);
}

export function Description_normalize(text) {
    return replace(text, "\r\n", "\n");
}

export function Description_firstParagraph(text) {
    const text_1 = Description_normalize(text);
    const matchValue = indexOf(text_1, "\n\n", 4) | 0;
    if (matchValue === -1) {
        return text_1;
    }
    else {
        return substring(text_1, 0, matchValue);
    }
}

/**
 * Creates a usage error.
 */
export function CliErrorModule_create(kind, source) {
    return new CliError(kind, source);
}

function CliErrorModule_describe(error) {
    const matchValue = error.Kind;
    switch (matchValue.tag) {
        case 1:
            if (matchValue.fields[1] == null) {
                return concat("unknown command \'", matchValue.fields[0], "\'");
            }
            else {
                return `unknown command '${matchValue.fields[0]}', did you mean '${matchValue.fields[1]}'?`;
            }
        case 2:
            return concat("option ", matchValue.fields[0], " needs a value ", matchValue.fields[1]);
        case 3:
            return concat(matchValue.fields[0], ": ", matchValue.fields[1]);
        case 4:
            if (matchValue.fields[2] != null) {
                const variable = matchValue.fields[2];
                return `missing required option ${matchValue.fields[0]} ${matchValue.fields[1]} (or set ${variable})`;
            }
            else {
                return concat("missing required option ", matchValue.fields[0], " ", matchValue.fields[1]);
            }
        case 5:
            return concat("missing required argument ", matchValue.fields[0]);
        case 6:
            return concat(matchValue.fields[0], " can only be given once");
        case 7:
            return concat("unexpected argument \'", matchValue.fields[0], "\'");
        case 8:
            return concat("option ", matchValue.fields[0], " does not take a value");
        case 9:
            return "expected a command";
        case 10:
            return concat("expected one of: ", join(", ", matchValue.fields[0]));
        case 11:
            return concat(matchValue.fields[0], " cannot be used with ", matchValue.fields[1]);
        case 12:
            return matchValue.fields[0];
        default:
            if (matchValue.fields[1] == null) {
                return concat("unknown option \'", matchValue.fields[0], "\'");
            }
            else {
                return `unknown option '${matchValue.fields[0]}', did you mean '${matchValue.fields[1]}'?`;
            }
    }
}

/**
 * Gives the English message of an error. A value from the environment or the configuration names its source.
 */
export function CliErrorModule_message(error) {
    const matchValue = error.Source;
    let matchResult, name, key;
    if (matchValue != null) {
        switch (matchValue.tag) {
            case 1: {
                matchResult = 0;
                name = matchValue.fields[0];
                break;
            }
            case 2: {
                matchResult = 1;
                key = matchValue.fields[0];
                break;
            }
            default:
                matchResult = 2;
        }
    }
    else {
        matchResult = 2;
    }
    switch (matchResult) {
        case 0:
            return concat(CliErrorModule_describe(error), " (from environment variable ", name, ")");
        case 1:
            return concat(CliErrorModule_describe(error), " (from configuration key ", key, ")");
        default:
            return CliErrorModule_describe(error);
    }
}

/**
 * Gives the options and arguments without the groups that contain them.
 */
export function ItemModule_flatten(items) {
    return collect((_arg) => {
        switch (_arg.tag) {
            case 3:
                return collect(ItemModule_flatten, _arg.fields[0]);
            case 4:
                return ItemModule_flatten(_arg.fields[0]);
            case 5:
                return ItemModule_flatten(_arg.fields[1]);
            default:
                return singleton(_arg);
        }
    }, items);
}

/**
 * Gives the name of an option or an argument. A group has no name.
 */
export function ItemModule_key(item) {
    switch (item.tag) {
        case 1:
            return item.fields[0].Name;
        case 2:
            return item.fields[0];
        case 3:
        case 4:
        case 5:
            return undefined;
        default:
            return item.fields[0].Long;
    }
}

/**
 * Gives all the options and flags.
 */
export function ItemModule_options(items) {
    return choose((_arg) => {
        if (_arg.tag === 0) {
            return _arg.fields[0];
        }
        else {
            return undefined;
        }
    }, ItemModule_flatten(items));
}

/**
 * Gives all the positional arguments.
 */
export function ItemModule_arguments(items) {
    return choose((_arg) => {
        if (_arg.tag === 1) {
            return _arg.fields[0];
        }
        else {
            return undefined;
        }
    }, ItemModule_flatten(items));
}

/**
 * Gives the name of the <c>Args.rest</c> item, if there is one.
 */
export function ItemModule_rest(items) {
    return tryPick((_arg) => {
        if (_arg.tag === 2) {
            return _arg.fields[0];
        }
        else {
            return undefined;
        }
    }, ItemModule_flatten(items));
}

