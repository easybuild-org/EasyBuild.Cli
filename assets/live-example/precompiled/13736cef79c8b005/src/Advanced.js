
import { Union, Record } from "fable-library-js/Types.js";
import { union_type, bool_type, lambda_type, option_type, char_type, list_type, record_type, string_type } from "fable-library-js/Reflection.js";
import { Source_$reflection } from "./Types.js";
import { stringHash, equals, physicalHash } from "fable-library-js/Util.js";
import { CompletionCandidate_$reflection, PathCompletion_$reflection, ValueHint_$reflection } from "./Value.js";
import { tryPick, choose, singleton, collect, contains, cons, tryFind } from "fable-library-js/List.js";
import { substring, startsWith } from "fable-library-js/String.js";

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
    return record_type("EasyBuild.Cli.Advanced.Token", [], Token, () => [["Text", string_type], ["Source", Source_$reflection()], ["OptionSource", Source_$reflection()]]);
}

/**
 * The definition of an option or a flag that help, completion and verification read.
 */
export class OptionMetadata extends Record {
    constructor(Long, Aliases, Short, Help, Placeholder, ImplicitValue, Choices, Hint, PathCompletion, Complete, Required, Repeatable, RestName, Negatable, EnvironmentVariable, ConfigurationKey, DefaultText, DefaultState, ValueNote, ValueMistakes, Hidden, Deprecated) {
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
        this.DefaultState = DefaultState;
        this.ValueNote = ValueNote;
        this.ValueMistakes = ValueMistakes;
        this.Hidden = Hidden;
        this.Deprecated = Deprecated;
    }
    Equals(other) {
        return this === other;
    }
    GetHashCode() {
        return physicalHash(this);
    }
}

export function OptionMetadata_$reflection() {
    return record_type("EasyBuild.Cli.Advanced.OptionMetadata", [], OptionMetadata, () => [["Long", string_type], ["Aliases", list_type(string_type)], ["Short", option_type(char_type)], ["Help", string_type], ["Placeholder", option_type(string_type)], ["ImplicitValue", option_type(string_type)], ["Choices", list_type(string_type)], ["Hint", ValueHint_$reflection()], ["PathCompletion", option_type(lambda_type(string_type, PathCompletion_$reflection()))], ["Complete", option_type(lambda_type(string_type, list_type(CompletionCandidate_$reflection())))], ["Required", bool_type], ["Repeatable", bool_type], ["RestName", option_type(string_type)], ["Negatable", bool_type], ["EnvironmentVariable", option_type(string_type)], ["ConfigurationKey", option_type(string_type)], ["DefaultText", option_type(string_type)], ["DefaultState", option_type(bool_type)], ["ValueNote", option_type(string_type)], ["ValueMistakes", list_type(string_type)], ["Hidden", bool_type], ["Deprecated", option_type(string_type)]]);
}

export function OptionMetadataModule_hasShort(short, metadata) {
    return equals(metadata.Short, short);
}

export function OptionMetadataModule_tryFindShort(short, options) {
    return tryFind((metadata) => OptionMetadataModule_hasShort(short, metadata), options);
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
    constructor(Name, Help, Choices, Hint, PathCompletion, Complete, Required, Repeatable, DefaultText, ValueNote, ValueMistakes) {
        super();
        this.Name = Name;
        this.Help = Help;
        this.Choices = Choices;
        this.Hint = Hint;
        this.PathCompletion = PathCompletion;
        this.Complete = Complete;
        this.Required = Required;
        this.Repeatable = Repeatable;
        this.DefaultText = DefaultText;
        this.ValueNote = ValueNote;
        this.ValueMistakes = ValueMistakes;
    }
    Equals(other) {
        return this === other;
    }
    GetHashCode() {
        return physicalHash(this);
    }
}

export function ArgumentMetadata_$reflection() {
    return record_type("EasyBuild.Cli.Advanced.ArgumentMetadata", [], ArgumentMetadata, () => [["Name", string_type], ["Help", string_type], ["Choices", list_type(string_type)], ["Hint", ValueHint_$reflection()], ["PathCompletion", option_type(lambda_type(string_type, PathCompletion_$reflection()))], ["Complete", option_type(lambda_type(string_type, list_type(CompletionCandidate_$reflection())))], ["Required", bool_type], ["Repeatable", bool_type], ["DefaultText", option_type(string_type)], ["ValueNote", option_type(string_type)], ["ValueMistakes", list_type(string_type)]]);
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
    Equals(other) {
        return this === other;
    }
    GetHashCode() {
        return physicalHash(this);
    }
}

export function Item_$reflection() {
    return union_type("EasyBuild.Cli.Advanced.Item", [], Item, () => [[["Item", OptionMetadata_$reflection()]], [["Item", ArgumentMetadata_$reflection()]], [["name", string_type]], [["alternatives", list_type(list_type(Item_$reflection()))]], [["items", list_type(Item_$reflection())]], [["heading", string_type], ["items", list_type(Item_$reflection())]]]);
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

