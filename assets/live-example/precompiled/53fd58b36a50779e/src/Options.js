
import { equals, physicalHash } from "fable-library-js/Util.js";
import { FSharpRef, Record } from "fable-library-js/Types.js";
import { ArgumentMetadata, Item, OptionMetadata, ArgumentMetadata_$reflection, OptionMetadata_$reflection } from "./Advanced.js";
import { Value_format, Value_withPlaceholder, ValueHint, Value$1_$reflection } from "./Value.js";
import { record_type } from "fable-library-js/Reflection.js";
import { reverse, takeWhile, length, map, partition, last, head, tail, isEmpty, singleton, append, empty } from "fable-library-js/List.js";
import { Parsing_isFromCommandLine, Parsing_isOff, Parsing_parseAll, Parsing_parseToken, Parsing_tokensOf, Args$1, Parsing_parseSingle } from "./Args.js";
import { CliErrorKind, CliErrorModule_create } from "./Types.js";
import { Result_Map, FSharpResult$2 } from "fable-library-js/Result.js";
import { some } from "fable-library-js/Option.js";
import { tryParse } from "fable-library-js/Int32.js";

/**
 * An option that takes a value, before a final function sets how many values it accepts.
 * 
 * Create it with <c>CliOption.create</c>. The final functions are <c>CliOption.required</c>, <c>CliOption.optional</c>, <c>CliOption.defaultTo</c>, <c>CliOption.many</c>, <c>CliOption.atLeastOne</c> and <c>CliOption.rest</c>.
 */
export class OptionDefinition$1 extends Record {
    constructor(Metadata, Value) {
        super();
        this.Metadata = Metadata;
        this.Value = Value;
    }
    Equals(other) {
        return this === other;
    }
    GetHashCode() {
        return physicalHash(this);
    }
}

export function OptionDefinition$1_$reflection(gen0) {
    return record_type("EasyBuild.Cli.OptionDefinition`1", [gen0], OptionDefinition$1, () => [["Metadata", OptionMetadata_$reflection()], ["Value", Value$1_$reflection(gen0)]]);
}

/**
 * An option without a value, before a final function sets its result.
 * 
 * Create it with <c>Flag.create</c>. The final functions are <c>Flag.bool</c>, <c>Flag.defaultTo</c>, <c>Flag.count</c> and <c>Flag.rest</c>.
 */
export class FlagDefinition extends Record {
    constructor(Metadata) {
        super();
        this.Metadata = Metadata;
    }
    Equals(other) {
        return this === other;
    }
    GetHashCode() {
        return physicalHash(this);
    }
}

export function FlagDefinition_$reflection() {
    return record_type("EasyBuild.Cli.FlagDefinition", [], FlagDefinition, () => [["Metadata", OptionMetadata_$reflection()]]);
}

/**
 * A positional argument, before a final function sets how many values it accepts.
 * 
 * Create it with <c>Argument.create</c>. The final functions are <c>Argument.required</c>, <c>Argument.optional</c>, <c>Argument.defaultTo</c>, <c>Argument.many</c> and <c>Argument.atLeastOne</c>.
 */
export class ArgumentDefinition$1 extends Record {
    constructor(Metadata, Value) {
        super();
        this.Metadata = Metadata;
        this.Value = Value;
    }
    Equals(other) {
        return this === other;
    }
    GetHashCode() {
        return physicalHash(this);
    }
}

export function ArgumentDefinition$1_$reflection(gen0) {
    return record_type("EasyBuild.Cli.ArgumentDefinition`1", [gen0], ArgumentDefinition$1, () => [["Metadata", ArgumentMetadata_$reflection()], ["Value", Value$1_$reflection(gen0)]]);
}

export function DefaultMetadata_option(long) {
    return new OptionMetadata(long, empty(), undefined, "", undefined, undefined, empty(), ValueHint.Any, undefined, undefined, false, false, undefined, false, undefined, undefined, undefined, undefined, undefined, empty(), false, undefined);
}

/**
 * Creates an option with its long name, for example <c>--port</c>, and the value that it takes.
 */
export function CliOption_create(long, value) {
    let bind$0040;
    return new OptionDefinition$1((bind$0040 = DefaultMetadata_option(long), new OptionMetadata(bind$0040.Long, bind$0040.Aliases, bind$0040.Short, bind$0040.Help, value.Placeholder, bind$0040.ImplicitValue, value.Choices, value.Hint, value.PathCompletion, value.Complete, bind$0040.Required, bind$0040.Repeatable, bind$0040.RestName, bind$0040.Negatable, bind$0040.EnvironmentVariable, bind$0040.ConfigurationKey, bind$0040.DefaultText, bind$0040.DefaultState, value.Note, value.Mistakes, bind$0040.Hidden, bind$0040.Deprecated)), value);
}

function CliOption_update(transform, definition) {
    return new OptionDefinition$1(transform(definition.Metadata), definition.Value);
}

/**
 * Adds a long name that the user can type instead of <c>--lang</c>, for example <c>--language</c>.
 */
export function CliOption_withAlias(alias, definition) {
    return CliOption_update((metadata) => (new OptionMetadata(metadata.Long, append(metadata.Aliases, singleton(alias)), metadata.Short, metadata.Help, metadata.Placeholder, metadata.ImplicitValue, metadata.Choices, metadata.Hint, metadata.PathCompletion, metadata.Complete, metadata.Required, metadata.Repeatable, metadata.RestName, metadata.Negatable, metadata.EnvironmentVariable, metadata.ConfigurationKey, metadata.DefaultText, metadata.DefaultState, metadata.ValueNote, metadata.ValueMistakes, metadata.Hidden, metadata.Deprecated)), definition);
}

/**
 * Sets the short name, for example <c>'p'</c> for <c>-p</c>.
 */
export function CliOption_withShort(short, definition) {
    return CliOption_update((metadata) => (new OptionMetadata(metadata.Long, metadata.Aliases, short, metadata.Help, metadata.Placeholder, metadata.ImplicitValue, metadata.Choices, metadata.Hint, metadata.PathCompletion, metadata.Complete, metadata.Required, metadata.Repeatable, metadata.RestName, metadata.Negatable, metadata.EnvironmentVariable, metadata.ConfigurationKey, metadata.DefaultText, metadata.DefaultState, metadata.ValueNote, metadata.ValueMistakes, metadata.Hidden, metadata.Deprecated)), definition);
}

/**
 * Sets the description in help. The first paragraph is the short description that <c>-h</c> shows.
 */
export function CliOption_withHelp(help, definition) {
    return CliOption_update((metadata) => (new OptionMetadata(metadata.Long, metadata.Aliases, metadata.Short, help, metadata.Placeholder, metadata.ImplicitValue, metadata.Choices, metadata.Hint, metadata.PathCompletion, metadata.Complete, metadata.Required, metadata.Repeatable, metadata.RestName, metadata.Negatable, metadata.EnvironmentVariable, metadata.ConfigurationKey, metadata.DefaultText, metadata.DefaultState, metadata.ValueNote, metadata.ValueMistakes, metadata.Hidden, metadata.Deprecated)), definition);
}

/**
 * Sets the name of the value in help and error messages, for example <c><PORT></c>.
 */
export function CliOption_withPlaceholder(placeholder, definition) {
    let bind$0040;
    return new OptionDefinition$1((bind$0040 = definition.Metadata, new OptionMetadata(bind$0040.Long, bind$0040.Aliases, bind$0040.Short, bind$0040.Help, placeholder, bind$0040.ImplicitValue, bind$0040.Choices, bind$0040.Hint, bind$0040.PathCompletion, bind$0040.Complete, bind$0040.Required, bind$0040.Repeatable, bind$0040.RestName, bind$0040.Negatable, bind$0040.EnvironmentVariable, bind$0040.ConfigurationKey, bind$0040.DefaultText, bind$0040.DefaultState, bind$0040.ValueNote, bind$0040.ValueMistakes, bind$0040.Hidden, bind$0040.Deprecated)), Value_withPlaceholder(placeholder, definition.Value));
}

/**
 * Removes the option from help and completion. The option continues to work.
 */
export function CliOption_hidden(definition) {
    return CliOption_update((metadata) => (new OptionMetadata(metadata.Long, metadata.Aliases, metadata.Short, metadata.Help, metadata.Placeholder, metadata.ImplicitValue, metadata.Choices, metadata.Hint, metadata.PathCompletion, metadata.Complete, metadata.Required, metadata.Repeatable, metadata.RestName, metadata.Negatable, metadata.EnvironmentVariable, metadata.ConfigurationKey, metadata.DefaultText, metadata.DefaultState, metadata.ValueNote, metadata.ValueMistakes, true, metadata.Deprecated)), definition);
}

/**
 * Shows a warning with <c>message</c> when the user passes the option. Help marks the option <c>[deprecated]</c>.
 */
export function CliOption_deprecated(message, definition) {
    return CliOption_update((metadata) => (new OptionMetadata(metadata.Long, metadata.Aliases, metadata.Short, metadata.Help, metadata.Placeholder, metadata.ImplicitValue, metadata.Choices, metadata.Hint, metadata.PathCompletion, metadata.Complete, metadata.Required, metadata.Repeatable, metadata.RestName, metadata.Negatable, metadata.EnvironmentVariable, metadata.ConfigurationKey, metadata.DefaultText, metadata.DefaultState, metadata.ValueNote, metadata.ValueMistakes, metadata.Hidden, message)), definition);
}

/**
 * Lets the user write the option without a value, which then gives this value: <c>--pre-release</c> is the same as <c>--pre-release=beta</c>.
 * 
 * Another value only follows <c>=</c>, or the short name in the same word: <c>--pre-release=alpha</c>, <c>-palpha</c>. In <c>--pre-release alpha</c>, <c>alpha</c> is a positional value.
 * 
 * <c>Cli.verify</c> reports an implicit value that is not one of the keys of a <c>Value.choice</c>, or an implicit value on a <c>CliOption.rest</c> option.
 */
export function CliOption_withImplicitValue(value, definition) {
    return CliOption_update((metadata) => (new OptionMetadata(metadata.Long, metadata.Aliases, metadata.Short, metadata.Help, metadata.Placeholder, value, metadata.Choices, metadata.Hint, metadata.PathCompletion, metadata.Complete, metadata.Required, metadata.Repeatable, metadata.RestName, metadata.Negatable, metadata.EnvironmentVariable, metadata.ConfigurationKey, metadata.DefaultText, metadata.DefaultState, metadata.ValueNote, metadata.ValueMistakes, metadata.Hidden, metadata.Deprecated)), definition);
}

/**
 * Reads the value from this environment variable when the command line does not give it. Help shows the variable.
 */
export function CliOption_withEnvironmentVariable(name, definition) {
    return CliOption_update((metadata) => (new OptionMetadata(metadata.Long, metadata.Aliases, metadata.Short, metadata.Help, metadata.Placeholder, metadata.ImplicitValue, metadata.Choices, metadata.Hint, metadata.PathCompletion, metadata.Complete, metadata.Required, metadata.Repeatable, metadata.RestName, metadata.Negatable, name, metadata.ConfigurationKey, metadata.DefaultText, metadata.DefaultState, metadata.ValueNote, metadata.ValueMistakes, metadata.Hidden, metadata.Deprecated)), definition);
}

/**
 * Reads the value from this configuration key when the command line and the environment do not give it. See <c>Cli.withConfiguration</c>.
 */
export function CliOption_withConfigurationKey(key, definition) {
    return CliOption_update((metadata) => (new OptionMetadata(metadata.Long, metadata.Aliases, metadata.Short, metadata.Help, metadata.Placeholder, metadata.ImplicitValue, metadata.Choices, metadata.Hint, metadata.PathCompletion, metadata.Complete, metadata.Required, metadata.Repeatable, metadata.RestName, metadata.Negatable, metadata.EnvironmentVariable, key, metadata.DefaultText, metadata.DefaultState, metadata.ValueNote, metadata.ValueMistakes, metadata.Hidden, metadata.Deprecated)), definition);
}

/**
 * Accepts exactly one value. A missing value is a usage error.
 */
export function CliOption_required(definition) {
    let bind$0040;
    const long = definition.Metadata.Long;
    return new Args$1(singleton(new Item(/* Option */ 0, [(bind$0040 = definition.Metadata, new OptionMetadata(bind$0040.Long, bind$0040.Aliases, bind$0040.Short, bind$0040.Help, bind$0040.Placeholder, bind$0040.ImplicitValue, bind$0040.Choices, bind$0040.Hint, bind$0040.PathCompletion, bind$0040.Complete, true, bind$0040.Repeatable, bind$0040.RestName, bind$0040.Negatable, bind$0040.EnvironmentVariable, bind$0040.ConfigurationKey, bind$0040.DefaultText, bind$0040.DefaultState, bind$0040.ValueNote, bind$0040.ValueMistakes, bind$0040.Hidden, bind$0040.Deprecated))])), (values) => Parsing_parseSingle(definition.Value, long, values, () => (new FSharpResult$2(/* Error */ 1, [singleton(CliErrorModule_create(new CliErrorKind(/* MissingRequiredOption */ 4, [long, definition.Value.Placeholder, definition.Metadata.EnvironmentVariable, definition.Metadata.ConfigurationKey]), undefined))]))));
}

/**
 * Accepts zero or one value.
 */
export function CliOption_optional(definition) {
    const long = definition.Metadata.Long;
    return new Args$1(singleton(new Item(/* Option */ 0, [definition.Metadata])), (values) => {
        const matchValue = Parsing_tokensOf(long, values);
        return !isEmpty(matchValue) ? (!isEmpty(tail(matchValue)) ? (new FSharpResult$2(/* Error */ 1, [singleton(CliErrorModule_create(new CliErrorKind(/* RepeatedOption */ 6, [long]), head(tail(matchValue)).OptionSource))])) : Result_Map(some, Parsing_parseToken(definition.Value, long, head(matchValue)))) : (new FSharpResult$2(/* Ok */ 0, [undefined]));
    });
}

/**
 * Accepts zero or one value, and gives <c>defaultValue</c> when there is none. Help shows the default.
 */
export function CliOption_defaultTo(defaultValue, definition) {
    let bind$0040;
    return new Args$1(singleton(new Item(/* Option */ 0, [(bind$0040 = definition.Metadata, new OptionMetadata(bind$0040.Long, bind$0040.Aliases, bind$0040.Short, bind$0040.Help, bind$0040.Placeholder, bind$0040.ImplicitValue, bind$0040.Choices, bind$0040.Hint, bind$0040.PathCompletion, bind$0040.Complete, bind$0040.Required, bind$0040.Repeatable, bind$0040.RestName, bind$0040.Negatable, bind$0040.EnvironmentVariable, bind$0040.ConfigurationKey, Value_format(definition.Value, defaultValue), bind$0040.DefaultState, bind$0040.ValueNote, bind$0040.ValueMistakes, bind$0040.Hidden, bind$0040.Deprecated))])), (values) => Parsing_parseSingle(definition.Value, definition.Metadata.Long, values, () => (new FSharpResult$2(/* Ok */ 0, [defaultValue]))));
}

/**
 * Accepts the option zero or more times, and gives all the values in order.
 */
export function CliOption_many(definition) {
    let bind$0040;
    const long = definition.Metadata.Long;
    return new Args$1(singleton(new Item(/* Option */ 0, [(bind$0040 = definition.Metadata, new OptionMetadata(bind$0040.Long, bind$0040.Aliases, bind$0040.Short, bind$0040.Help, bind$0040.Placeholder, bind$0040.ImplicitValue, bind$0040.Choices, bind$0040.Hint, bind$0040.PathCompletion, bind$0040.Complete, bind$0040.Required, true, bind$0040.RestName, bind$0040.Negatable, bind$0040.EnvironmentVariable, bind$0040.ConfigurationKey, bind$0040.DefaultText, bind$0040.DefaultState, bind$0040.ValueNote, bind$0040.ValueMistakes, bind$0040.Hidden, bind$0040.Deprecated))])), (values) => Parsing_parseAll(definition.Value, long, Parsing_tokensOf(long, values)));
}

/**
 * Accepts the option one or more times, and gives all the values in order. A missing value is a usage error.
 */
export function CliOption_atLeastOne(definition) {
    let bind$0040;
    const long = definition.Metadata.Long;
    return new Args$1(singleton(new Item(/* Option */ 0, [(bind$0040 = definition.Metadata, new OptionMetadata(bind$0040.Long, bind$0040.Aliases, bind$0040.Short, bind$0040.Help, bind$0040.Placeholder, bind$0040.ImplicitValue, bind$0040.Choices, bind$0040.Hint, bind$0040.PathCompletion, bind$0040.Complete, true, true, bind$0040.RestName, bind$0040.Negatable, bind$0040.EnvironmentVariable, bind$0040.ConfigurationKey, bind$0040.DefaultText, bind$0040.DefaultState, bind$0040.ValueNote, bind$0040.ValueMistakes, bind$0040.Hidden, bind$0040.Deprecated))])), (values) => {
        const matchValue = Parsing_tokensOf(long, values);
        return isEmpty(matchValue) ? (new FSharpResult$2(/* Error */ 1, [singleton(CliErrorModule_create(new CliErrorKind(/* MissingRequiredOption */ 4, [long, definition.Value.Placeholder, definition.Metadata.EnvironmentVariable, definition.Metadata.ConfigurationKey]), undefined))])) : Parsing_parseAll(definition.Value, long, matchValue);
    });
}

/**
 * Takes all the tokens after the option, also the tokens that start with <c>-</c>.
 * 
 * The list is empty when the option is not on the command line. The option needs a minimum of one token.
 */
export function CliOption_rest(definition) {
    let bind$0040;
    const long = definition.Metadata.Long;
    return new Args$1(singleton(new Item(/* Option */ 0, [(bind$0040 = definition.Metadata, new OptionMetadata(bind$0040.Long, bind$0040.Aliases, bind$0040.Short, bind$0040.Help, bind$0040.Placeholder, bind$0040.ImplicitValue, bind$0040.Choices, bind$0040.Hint, bind$0040.PathCompletion, bind$0040.Complete, bind$0040.Required, bind$0040.Repeatable, definition.Metadata.Placeholder, bind$0040.Negatable, bind$0040.EnvironmentVariable, bind$0040.ConfigurationKey, bind$0040.DefaultText, bind$0040.DefaultState, bind$0040.ValueNote, bind$0040.ValueMistakes, bind$0040.Hidden, bind$0040.Deprecated))])), (values) => Parsing_parseAll(definition.Value, long, Parsing_tokensOf(long, values)));
}

/**
 * Creates a flag with its long name, for example <c>--verbose</c>.
 */
export function Flag_create(long) {
    return new FlagDefinition(DefaultMetadata_option(long));
}

function Flag_update(transform, definition) {
    return new FlagDefinition(transform(definition.Metadata));
}

/**
 * Adds a long name that the user can type instead of <c>--color</c>, for example <c>--colour</c>.
 */
export function Flag_withAlias(alias, definition) {
    return Flag_update((metadata) => (new OptionMetadata(metadata.Long, append(metadata.Aliases, singleton(alias)), metadata.Short, metadata.Help, metadata.Placeholder, metadata.ImplicitValue, metadata.Choices, metadata.Hint, metadata.PathCompletion, metadata.Complete, metadata.Required, metadata.Repeatable, metadata.RestName, metadata.Negatable, metadata.EnvironmentVariable, metadata.ConfigurationKey, metadata.DefaultText, metadata.DefaultState, metadata.ValueNote, metadata.ValueMistakes, metadata.Hidden, metadata.Deprecated)), definition);
}

/**
 * Sets the short name, for example <c>'v'</c> for <c>-v</c>.
 */
export function Flag_withShort(short, definition) {
    return Flag_update((metadata) => (new OptionMetadata(metadata.Long, metadata.Aliases, short, metadata.Help, metadata.Placeholder, metadata.ImplicitValue, metadata.Choices, metadata.Hint, metadata.PathCompletion, metadata.Complete, metadata.Required, metadata.Repeatable, metadata.RestName, metadata.Negatable, metadata.EnvironmentVariable, metadata.ConfigurationKey, metadata.DefaultText, metadata.DefaultState, metadata.ValueNote, metadata.ValueMistakes, metadata.Hidden, metadata.Deprecated)), definition);
}

/**
 * Sets the description in help. The first paragraph is the short description that <c>-h</c> shows.
 */
export function Flag_withHelp(help, definition) {
    return Flag_update((metadata) => (new OptionMetadata(metadata.Long, metadata.Aliases, metadata.Short, help, metadata.Placeholder, metadata.ImplicitValue, metadata.Choices, metadata.Hint, metadata.PathCompletion, metadata.Complete, metadata.Required, metadata.Repeatable, metadata.RestName, metadata.Negatable, metadata.EnvironmentVariable, metadata.ConfigurationKey, metadata.DefaultText, metadata.DefaultState, metadata.ValueNote, metadata.ValueMistakes, metadata.Hidden, metadata.Deprecated)), definition);
}

/**
 * Removes the flag from help and completion. The flag continues to work.
 */
export function Flag_hidden(definition) {
    return Flag_update((metadata) => (new OptionMetadata(metadata.Long, metadata.Aliases, metadata.Short, metadata.Help, metadata.Placeholder, metadata.ImplicitValue, metadata.Choices, metadata.Hint, metadata.PathCompletion, metadata.Complete, metadata.Required, metadata.Repeatable, metadata.RestName, metadata.Negatable, metadata.EnvironmentVariable, metadata.ConfigurationKey, metadata.DefaultText, metadata.DefaultState, metadata.ValueNote, metadata.ValueMistakes, true, metadata.Deprecated)), definition);
}

/**
 * Shows a warning with <c>message</c> when the user passes the flag. Help marks the flag <c>[deprecated]</c>.
 */
export function Flag_deprecated(message, definition) {
    return Flag_update((metadata) => (new OptionMetadata(metadata.Long, metadata.Aliases, metadata.Short, metadata.Help, metadata.Placeholder, metadata.ImplicitValue, metadata.Choices, metadata.Hint, metadata.PathCompletion, metadata.Complete, metadata.Required, metadata.Repeatable, metadata.RestName, metadata.Negatable, metadata.EnvironmentVariable, metadata.ConfigurationKey, metadata.DefaultText, metadata.DefaultState, metadata.ValueNote, metadata.ValueMistakes, metadata.Hidden, message)), definition);
}

/**
 * Also accepts the name with <c>--no-</c> before it. This form sets the flag to false.
 */
export function Flag_withNegation(definition) {
    return Flag_update((metadata) => (new OptionMetadata(metadata.Long, metadata.Aliases, metadata.Short, metadata.Help, metadata.Placeholder, metadata.ImplicitValue, metadata.Choices, metadata.Hint, metadata.PathCompletion, metadata.Complete, metadata.Required, metadata.Repeatable, metadata.RestName, true, metadata.EnvironmentVariable, metadata.ConfigurationKey, metadata.DefaultText, metadata.DefaultState, metadata.ValueNote, metadata.ValueMistakes, metadata.Hidden, metadata.Deprecated)), definition);
}

/**
 * Reads the state from this environment variable when the command line does not give it.
 * 
 * <c>true</c>, <c>1</c>, <c>yes</c> and <c>on</c> set the flag. <c>false</c>, <c>0</c>, <c>no</c>, <c>off</c> and an empty text clear it.
 */
export function Flag_withEnvironmentVariable(name, definition) {
    return Flag_update((metadata) => (new OptionMetadata(metadata.Long, metadata.Aliases, metadata.Short, metadata.Help, metadata.Placeholder, metadata.ImplicitValue, metadata.Choices, metadata.Hint, metadata.PathCompletion, metadata.Complete, metadata.Required, metadata.Repeatable, metadata.RestName, metadata.Negatable, name, metadata.ConfigurationKey, metadata.DefaultText, metadata.DefaultState, metadata.ValueNote, metadata.ValueMistakes, metadata.Hidden, metadata.Deprecated)), definition);
}

/**
 * Reads the state from this configuration key when the command line and the environment do not give it.
 */
export function Flag_withConfigurationKey(key, definition) {
    return Flag_update((metadata) => (new OptionMetadata(metadata.Long, metadata.Aliases, metadata.Short, metadata.Help, metadata.Placeholder, metadata.ImplicitValue, metadata.Choices, metadata.Hint, metadata.PathCompletion, metadata.Complete, metadata.Required, metadata.Repeatable, metadata.RestName, metadata.Negatable, metadata.EnvironmentVariable, key, metadata.DefaultText, metadata.DefaultState, metadata.ValueNote, metadata.ValueMistakes, metadata.Hidden, metadata.Deprecated)), definition);
}

function Flag_state(long, defaultState, values) {
    const matchValue = Parsing_tokensOf(long, values);
    if (isEmpty(matchValue)) {
        return new FSharpResult$2(/* Ok */ 0, [defaultState]);
    }
    else {
        const token = last(matchValue);
        const matchValue_1 = token.Text.toLowerCase();
        let matchResult;
        switch (matchValue_1) {
            case "true":
            case "1":
            case "yes":
            case "on": {
                matchResult = 0;
                break;
            }
            default:
                if (Parsing_isOff(matchValue_1)) {
                    matchResult = 1;
                }
                else {
                    matchResult = 2;
                }
        }
        switch (matchResult) {
            case 0:
                return new FSharpResult$2(/* Ok */ 0, [true]);
            case 1:
                return new FSharpResult$2(/* Ok */ 0, [false]);
            default:
                return new FSharpResult$2(/* Error */ 1, [singleton(CliErrorModule_create(new CliErrorKind(/* InvalidValue */ 3, [long, `'${token.Text || ""}' is not a boolean (true, false, 1, 0, yes, no, on, off)`]), token.Source))]);
        }
    }
}

/**
 * Gives <c>defaultState</c> when the flag is not set. Use it with <c>Flag.withNegation</c> for a flag that is on by default.
 */
export function Flag_defaultTo(defaultState, definition) {
    let bind$0040;
    return new Args$1(singleton(new Item(/* Option */ 0, [(bind$0040 = definition.Metadata, new OptionMetadata(bind$0040.Long, bind$0040.Aliases, bind$0040.Short, bind$0040.Help, bind$0040.Placeholder, bind$0040.ImplicitValue, bind$0040.Choices, bind$0040.Hint, bind$0040.PathCompletion, bind$0040.Complete, bind$0040.Required, bind$0040.Repeatable, bind$0040.RestName, bind$0040.Negatable, bind$0040.EnvironmentVariable, bind$0040.ConfigurationKey, defaultState ? "on" : "off", defaultState, bind$0040.ValueNote, bind$0040.ValueMistakes, bind$0040.Hidden, bind$0040.Deprecated))])), (values) => Flag_state(definition.Metadata.Long, defaultState, values));
}

/**
 * Gives the state of the flag: from the command line, the environment variable or the configuration key. The state is false when no source sets it.
 */
export function Flag_bool(definition) {
    return new Args$1(singleton(new Item(/* Option */ 0, [definition.Metadata])), (values) => Flag_state(definition.Metadata.Long, false, values));
}

/**
 * Takes all the tokens after the flag, also the tokens that start with <c>-</c>.
 * 
 * The result is <c>None</c> when no source sets the flag. The list is empty when the flag is the last token.
 */
export function Flag_rest(name, definition) {
    let bind$0040;
    const long = definition.Metadata.Long;
    return new Args$1(singleton(new Item(/* Option */ 0, [(bind$0040 = definition.Metadata, new OptionMetadata(bind$0040.Long, bind$0040.Aliases, bind$0040.Short, bind$0040.Help, bind$0040.Placeholder, bind$0040.ImplicitValue, bind$0040.Choices, bind$0040.Hint, bind$0040.PathCompletion, bind$0040.Complete, bind$0040.Required, bind$0040.Repeatable, name, bind$0040.Negatable, bind$0040.EnvironmentVariable, bind$0040.ConfigurationKey, bind$0040.DefaultText, bind$0040.DefaultState, bind$0040.ValueNote, bind$0040.ValueMistakes, bind$0040.Hidden, bind$0040.Deprecated))])), (values) => {
        const matchValue = Parsing_tokensOf(long, values);
        let matchResult, token_1, tokens_1;
        if (!isEmpty(matchValue)) {
            if (Parsing_isFromCommandLine(head(matchValue))) {
                matchResult = 0;
                token_1 = head(matchValue);
                tokens_1 = matchValue;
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
                const patternInput = partition((token_2) => equals(token_2.Source, token_2.OptionSource), tokens_1);
                return (last(patternInput[0]).Text === "true") ? (new FSharpResult$2(/* Ok */ 0, [map((_arg) => _arg.Text, patternInput[1])])) : (new FSharpResult$2(/* Ok */ 0, [undefined]));
            }
            default:
                return Result_Map((isSet) => {
                    if (isSet) {
                        return empty();
                    }
                    else {
                        return undefined;
                    }
                }, Flag_state(long, false, values));
        }
    });
}

/**
 * Gives the number of times that the flag is on the command line. <c>-vvv</c> gives 3.
 */
export function Flag_count(definition) {
    let bind$0040;
    const long = definition.Metadata.Long;
    return new Args$1(singleton(new Item(/* Option */ 0, [(bind$0040 = definition.Metadata, new OptionMetadata(bind$0040.Long, bind$0040.Aliases, bind$0040.Short, bind$0040.Help, bind$0040.Placeholder, bind$0040.ImplicitValue, bind$0040.Choices, bind$0040.Hint, bind$0040.PathCompletion, bind$0040.Complete, bind$0040.Required, true, bind$0040.RestName, bind$0040.Negatable, bind$0040.EnvironmentVariable, bind$0040.ConfigurationKey, bind$0040.DefaultText, bind$0040.DefaultState, bind$0040.ValueNote, bind$0040.ValueMistakes, bind$0040.Hidden, bind$0040.Deprecated))])), (values) => {
        const matchValue = Parsing_tokensOf(long, values);
        let matchResult, token_1, tokens;
        if (!isEmpty(matchValue)) {
            if (isEmpty(tail(matchValue))) {
                if (!Parsing_isFromCommandLine(head(matchValue))) {
                    matchResult = 0;
                    token_1 = head(matchValue);
                }
                else {
                    matchResult = 1;
                    tokens = matchValue;
                }
            }
            else {
                matchResult = 1;
                tokens = matchValue;
            }
        }
        else {
            matchResult = 1;
            tokens = matchValue;
        }
        switch (matchResult) {
            case 0: {
                let matchValue_1;
                const cell = new FSharpRef(0);
                matchValue_1 = [tryParse(token_1.Text, 7, false, 32, cell), cell.contents];
                let matchResult_1;
                if (matchValue_1[0]) {
                    if (matchValue_1[1] >= 0) {
                        matchResult_1 = 0;
                    }
                    else {
                        matchResult_1 = 1;
                    }
                }
                else {
                    matchResult_1 = 1;
                }
                switch (matchResult_1) {
                    case 0:
                        return new FSharpResult$2(/* Ok */ 0, [matchValue_1[1]]);
                    default:
                        return new FSharpResult$2(/* Error */ 1, [singleton(CliErrorModule_create(new CliErrorKind(/* InvalidValue */ 3, [long, `'${token_1.Text || ""}' is not a count, a whole number from 0`]), token_1.Source))]);
                }
            }
            default:
                return new FSharpResult$2(/* Ok */ 0, [length(takeWhile((token_2) => (token_2.Text !== "false"), reverse(tokens)))]);
        }
    });
}

/**
 * Creates a positional argument with its name in help, for example <c><PROJECT></c>, and the value that it takes.
 */
export function Argument_create(name, value) {
    return new ArgumentDefinition$1(new ArgumentMetadata(name, "", value.Choices, value.Hint, value.PathCompletion, value.Complete, false, false, undefined, value.Note, value.Mistakes), value);
}

/**
 * Sets the description in help.
 */
export function Argument_withHelp(help, definition) {
    let bind$0040;
    return new ArgumentDefinition$1((bind$0040 = definition.Metadata, new ArgumentMetadata(bind$0040.Name, help, bind$0040.Choices, bind$0040.Hint, bind$0040.PathCompletion, bind$0040.Complete, bind$0040.Required, bind$0040.Repeatable, bind$0040.DefaultText, bind$0040.ValueNote, bind$0040.ValueMistakes)), definition.Value);
}

/**
 * Accepts exactly one value. A missing value is a usage error.
 */
export function Argument_required(definition) {
    let bind$0040;
    const name = definition.Metadata.Name;
    return new Args$1(singleton(new Item(/* Argument */ 1, [(bind$0040 = definition.Metadata, new ArgumentMetadata(bind$0040.Name, bind$0040.Help, bind$0040.Choices, bind$0040.Hint, bind$0040.PathCompletion, bind$0040.Complete, true, bind$0040.Repeatable, bind$0040.DefaultText, bind$0040.ValueNote, bind$0040.ValueMistakes))])), (values) => Parsing_parseSingle(definition.Value, name, values, () => (new FSharpResult$2(/* Error */ 1, [singleton(CliErrorModule_create(new CliErrorKind(/* MissingRequiredArgument */ 5, [name]), undefined))]))));
}

/**
 * Accepts zero or one value.
 */
export function Argument_optional(definition) {
    const name = definition.Metadata.Name;
    return new Args$1(singleton(new Item(/* Argument */ 1, [definition.Metadata])), (values) => {
        const matchValue = Parsing_tokensOf(name, values);
        let matchResult, token;
        if (!isEmpty(matchValue)) {
            if (isEmpty(tail(matchValue))) {
                matchResult = 0;
                token = head(matchValue);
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
                return Result_Map(some, Parsing_parseToken(definition.Value, name, token));
            default:
                return new FSharpResult$2(/* Ok */ 0, [undefined]);
        }
    });
}

/**
 * Accepts zero or one value, and gives <c>defaultValue</c> when there is none. Help shows the default.
 */
export function Argument_defaultTo(defaultValue, definition) {
    let bind$0040;
    return new Args$1(singleton(new Item(/* Argument */ 1, [(bind$0040 = definition.Metadata, new ArgumentMetadata(bind$0040.Name, bind$0040.Help, bind$0040.Choices, bind$0040.Hint, bind$0040.PathCompletion, bind$0040.Complete, bind$0040.Required, bind$0040.Repeatable, Value_format(definition.Value, defaultValue), bind$0040.ValueNote, bind$0040.ValueMistakes))])), (values) => Parsing_parseSingle(definition.Value, definition.Metadata.Name, values, () => (new FSharpResult$2(/* Ok */ 0, [defaultValue]))));
}

/**
 * Takes all the remaining positional values. It must be the last argument.
 */
export function Argument_many(definition) {
    let bind$0040;
    const name = definition.Metadata.Name;
    return new Args$1(singleton(new Item(/* Argument */ 1, [(bind$0040 = definition.Metadata, new ArgumentMetadata(bind$0040.Name, bind$0040.Help, bind$0040.Choices, bind$0040.Hint, bind$0040.PathCompletion, bind$0040.Complete, bind$0040.Required, true, bind$0040.DefaultText, bind$0040.ValueNote, bind$0040.ValueMistakes))])), (values) => Parsing_parseAll(definition.Value, name, Parsing_tokensOf(name, values)));
}

/**
 * Takes all the remaining positional values, with at least one. It must be the last argument.
 */
export function Argument_atLeastOne(definition) {
    let bind$0040;
    const name = definition.Metadata.Name;
    return new Args$1(singleton(new Item(/* Argument */ 1, [(bind$0040 = definition.Metadata, new ArgumentMetadata(bind$0040.Name, bind$0040.Help, bind$0040.Choices, bind$0040.Hint, bind$0040.PathCompletion, bind$0040.Complete, true, true, bind$0040.DefaultText, bind$0040.ValueNote, bind$0040.ValueMistakes))])), (values) => {
        const matchValue = Parsing_tokensOf(name, values);
        return isEmpty(matchValue) ? (new FSharpResult$2(/* Error */ 1, [singleton(CliErrorModule_create(new CliErrorKind(/* MissingRequiredArgument */ 5, [name]), undefined))])) : Parsing_parseAll(definition.Value, name, matchValue);
    });
}

